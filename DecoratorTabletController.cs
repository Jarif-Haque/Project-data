using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using TMPro;

namespace HoarderHero.Core
{
    /// <summary>
    /// Handheld interactive tablet controller for Task 2.5 (Furnishing & Decoration Systems).
    /// Allows browsing a catalog of furniture, projecting a real-time hologram ghost mesh
    /// onto valid floor surfaces (green/red feedback), and purchasing items with in-game cash.
    /// Works entirely on the Default layer with compile-safe XRI 3.0 events.
    ///
    /// VR Controller Navigation (added):
    ///   - While the tablet is held, face buttons cycle the catalog:
    ///       LEFT  hand:  Y = Next item,  X = Previous item
    ///       RIGHT hand:  B = Next item,  A = Previous item
    ///   - Index trigger still places the item (activated event).
    ///   - Keyboard fallback (Editor): Arrow keys browse, R rotates, Space places.
    /// </summary>
    public class DecoratorTabletController : BaseInteractableItem
    {
        [Header("Catalog Database")]
        [Tooltip("Assign the FurnitureCatalogSO database asset containing all furniture items")]
        [SerializeField] private FurnitureCatalogSO catalogDatabase;

        [Header("Raycast & Hologram Projection")]
        [Tooltip("Transform origin where the placement ray shoots from (defaults to tablet transform if unassigned)")]
        [SerializeField] private Transform rayOrigin;
        [SerializeField] private float maxRayDistance = 6f;
        [SerializeField] private float ghostRotationSpeed = 90f;

        [Header("Hologram Feedback Materials")]
        [Tooltip("Material applied to the ghost mesh when placement is valid (Green/Transparent)")]
        [SerializeField] private Material validHologramMaterial;
        [Tooltip("Material applied to the ghost mesh when placement is invalid (Red/Transparent)")]
        [SerializeField] private Material invalidHologramMaterial;

        [Header("Tablet UI References (TextMeshPro)")]
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text itemPriceText;
        [SerializeField] private TMP_Text itemCategoryText;
        [SerializeField] private TMP_Text catalogProgressText;
        [SerializeField] private TMP_Text placementStatusText;

        [Header("Audio Feedback")]
        [SerializeField] private AudioClip browseSound;
        [SerializeField] private AudioClip purchaseSuccessSound;
        [SerializeField] private AudioClip purchaseFailedSound;

        [Header("Particle Fallbacks")]
        [SerializeField] private ParticleSystem customSpawnFX;

        [Header("VR Controller Navigation")]
        [Tooltip("When ON, holding the tablet lets you use Y/X (left) or B/A (right) to cycle items")]
        [SerializeField] private bool enableVRButtons = true;

        private int currentIndex = 0;
        private GameObject activeGhostMesh;
        private List<Renderer> ghostRenderers = new List<Renderer>();
        private float currentGhostRotationY = 0f;
        private bool isPlacementValid = false;
        private Vector3 lastValidPosition;
        private Quaternion lastValidRotation;

        private AudioSource tabletAudio;

        // --- VR controller navigation state (polled directly from both controllers) ---
        private bool prevLeftPrimary = false;   // X button
        private bool prevLeftSecondary = false; // Y button
        private bool prevRightPrimary = false;  // A button
        private bool prevRightSecondary = false;// B button

        protected override void Awake()
        {
            base.Awake();

            tabletAudio = GetComponent<AudioSource>();
            if (tabletAudio == null)
            {
                tabletAudio = gameObject.AddComponent<AudioSource>();
                tabletAudio.playOnAwake = false;
            }

            if (rayOrigin == null)
            {
                rayOrigin = transform;
            }

            // Create fallback procedural hologram materials if none assigned in Editor
            CreateFallbackMaterialsIfNeeded();

            // Subscribe to XRI 3.0 trigger activation (Index Trigger press while holding tablet)
            activated.AddListener(OnTabletActivated);

            // Reset controller navigation edge-detection when grabbed / released
            selectEntered.AddListener(OnSelectEnteredHandler);
            selectExited.AddListener(OnSelectExitedHandler);
        }

        private void Start()
        {
            UpdateUI();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            activated.RemoveListener(OnTabletActivated);
            selectEntered.RemoveListener(OnSelectEnteredHandler);
            selectExited.RemoveListener(OnSelectExitedHandler);
            if (activeGhostMesh != null)
            {
                Destroy(activeGhostMesh);
            }
        }

        // Resets edge detection so a button already held during grab doesn't fire instantly
        private void OnSelectEnteredHandler(SelectEnterEventArgs args)
        {
            prevLeftPrimary = prevLeftSecondary = false;
            prevRightPrimary = prevRightSecondary = false;
        }

        private void OnSelectExitedHandler(SelectExitEventArgs args)
        {
            prevLeftPrimary = prevLeftSecondary = false;
            prevRightPrimary = prevRightSecondary = false;
        }

        private void Update()
        {
            // Only project hologram + read controller when the tablet is actively held
            if (isSelected && catalogDatabase != null && catalogDatabase.availableItems.Count > 0)
            {
                HandleEditorInput();
                UpdateHologramProjection();
                UpdateVRControllerNavigation();
            }
            else if (!isSelected && activeGhostMesh != null)
            {
                // Hide ghost mesh when tablet is dropped or holstered
                activeGhostMesh.SetActive(false);
            }
        }

        private void HandleEditorInput()
        {
            // Keyboard fallback controls for easy previewing in Unity Editor without VR headset
            if (Input.GetKeyDown(KeyCode.RightArrow)) NextItem();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) PreviousItem();
            if (Input.GetKey(KeyCode.R)) currentGhostRotationY += Time.deltaTime * ghostRotationSpeed;
            if (Input.GetKeyDown(KeyCode.Space)) AttemptPlaceItem();
        }

        /// <summary>
        /// Reads the controllers' face buttons to cycle items. Because Y/X only exist on the
        /// left controller and B/A only on the right, we poll BOTH controllers directly via the
        /// UnityEngine.XR InputDevices API (no XRI interactor API needed -> version-safe).
        ///   LEFT  hand:  Y = Next item,  X = Previous item
        ///   RIGHT hand:  B = Next item,  A = Previous item
        /// Only active while the tablet is held (isSelected).
        /// </summary>
        private void UpdateVRControllerNavigation()
        {
            if (!enableVRButtons) return;
            if (!isSelected) return;

            // ---- LEFT HAND: Y (secondary) = Next, X (primary) = Previous ----
            InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (leftHand.isValid)
            {
                leftHand.IsPressed(InputHelpers.Button.PrimaryButton, out bool xNow);   // X
                leftHand.IsPressed(InputHelpers.Button.SecondaryButton, out bool yNow); // Y

                bool xDown = xNow && !prevLeftPrimary;
                bool yDown = yNow && !prevLeftSecondary;

                prevLeftPrimary = xNow;
                prevLeftSecondary = yNow;

                if (yDown) NextItem();
                else if (xDown) PreviousItem();
            }
            else
            {
                prevLeftPrimary = false;
                prevLeftSecondary = false;
            }

            // ---- RIGHT HAND: B (secondary) = Next, A (primary) = Previous ----
            InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (rightHand.isValid)
            {
                rightHand.IsPressed(InputHelpers.Button.PrimaryButton, out bool aNow);   // A
                rightHand.IsPressed(InputHelpers.Button.SecondaryButton, out bool bNow); // B

                bool aDown = aNow && !prevRightPrimary;
                bool bDown = bNow && !prevRightSecondary;

                prevRightPrimary = aNow;
                prevRightSecondary = bNow;

                if (bDown) NextItem();
                else if (aDown) PreviousItem();
            }
            else
            {
                prevRightPrimary = false;
                prevRightSecondary = false;
            }
        }

        /// <summary>
        /// Core projection loop shooting raycasts on the Default layer while preventing self-collision.
        /// </summary>
        private void UpdateHologramProjection()
        {
            FurnitureItem currentItem = catalogDatabase.GetItemAt(currentIndex);
            if (currentItem == null) return;

            // Ensure the ghost mesh exists for the current item
            if (activeGhostMesh == null)
            {
                SpawnGhostMeshForCurrentItem(currentItem);
            }

            activeGhostMesh.SetActive(true);

            // Shoot RaycastAll on all layers (including Default) and filter out self-hits
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin.position, rayOrigin.forward, maxRayDistance);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            RaycastHit validSurfaceHit = new RaycastHit();
            bool foundSurface = false;

            foreach (var hit in hits)
            {
                // Ignore hitting the tablet itself or the ghost mesh
                if (hit.collider.transform.IsChildOf(transform) ||
                    (activeGhostMesh != null && hit.collider.transform.IsChildOf(activeGhostMesh.transform)))
                {
                    continue;
                }

                // Check if surface is relatively flat ground (upward normal)
                if (hit.normal.y > 0.6f)
                {
                    validSurfaceHit = hit;
                    foundSurface = true;
                    break;
                }
            }

            if (foundSurface)
            {
                // Position and rotate ghost mesh
                Vector3 targetPos = validSurfaceHit.point;
                Quaternion targetRot = Quaternion.Euler(0f, currentGhostRotationY, 0f);

                activeGhostMesh.transform.position = targetPos;
                activeGhostMesh.transform.rotation = targetRot;

                // Validate placement: check economy and physical obstacles
                EvaluatePlacementValidity(currentItem, targetPos, targetRot, validSurfaceHit.collider);
            }
            else
            {
                // No valid floor hit; hide ghost mesh or turn invalid
                isPlacementValid = false;
                UpdateGhostMaterialColor(false);
                if (placementStatusText != null) placementStatusText.text = "Aim at Floor Surface";
            }
        }

        private void EvaluatePlacementValidity(FurnitureItem item, Vector3 pos, Quaternion rot, Collider floorCollider)
        {
            bool hasEnoughCash = true;
            if (VRMenuTablet.Instance != null)
            {
                hasEnoughCash = VRMenuTablet.Instance.CurrentCash >= item.price;
            }

            // Check for physical obstacles inside the furniture bounding box
            Collider[] overlaps = Physics.OverlapBox(pos + item.centerOffset, item.boundsExtents, rot, -1, QueryTriggerInteraction.Ignore);
            bool hitObstacle = false;

            foreach (var col in overlaps)
            {
                if (col == floorCollider) continue;
                if (col.transform.IsChildOf(transform)) continue;
                if (activeGhostMesh != null && col.transform.IsChildOf(activeGhostMesh.transform)) continue;

                // Found an obstacle!
                hitObstacle = true;
                break;
            }

            isPlacementValid = hasEnoughCash && !hitObstacle;

            if (isPlacementValid)
            {
                lastValidPosition = pos;
                lastValidRotation = rot;
                UpdateGhostMaterialColor(true);
                if (placementStatusText != null) placementStatusText.text = "<color=#2ECC71>READY TO PLACE (Press Trigger)</color>";
            }
            else
            {
                UpdateGhostMaterialColor(false);
                if (!hasEnoughCash)
                {
                    if (placementStatusText != null) placementStatusText.text = "<color=#E74C3C>INSUFFICIENT FUNDS</color>";
                }
                else if (hitObstacle)
                {
                    if (placementStatusText != null) placementStatusText.text = "<color=#E74C3C>OBSTACLE IN THE WAY</color>";
                }
            }
        }

        private void SpawnGhostMeshForCurrentItem(FurnitureItem item)
        {
            if (activeGhostMesh != null)
            {
                Destroy(activeGhostMesh);
                ghostRenderers.Clear();
            }

            GameObject template = item.customGhostPrefab != null ? item.customGhostPrefab : item.solidPrefab;
            if (template == null) return;

            activeGhostMesh = Instantiate(template);
            activeGhostMesh.name = $"GHOST_{item.itemID}";

            // Strip all physics and scripts from the ghost mesh so it doesn't collide or trigger logic
            foreach (var rb in activeGhostMesh.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            foreach (var col in activeGhostMesh.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var script in activeGhostMesh.GetComponentsInChildren<MonoBehaviour>()) Destroy(script);

            ghostRenderers.Clear();
            ghostRenderers.AddRange(activeGhostMesh.GetComponentsInChildren<Renderer>());
            UpdateGhostMaterialColor(isPlacementValid);
        }

        private void UpdateGhostMaterialColor(bool valid)
        {
            Material targetMat = valid ? validHologramMaterial : invalidHologramMaterial;
            if (targetMat == null) return;

            foreach (var ren in ghostRenderers)
            {
                if (ren != null)
                {
                    Material[] mats = new Material[ren.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = targetMat;
                    ren.sharedMaterials = mats;
                }
            }
        }

        private void CreateFallbackMaterialsIfNeeded()
        {
            if (validHologramMaterial == null)
            {
                validHologramMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
                validHologramMaterial.color = new Color(0.1f, 0.95f, 0.2f, 0.45f);
            }
            if (invalidHologramMaterial == null)
            {
                invalidHologramMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
                invalidHologramMaterial.color = new Color(0.95f, 0.15f, 0.1f, 0.45f);
            }
        }

        // =========================================================================
        // PUBLIC INTERACTION API (Linked to XRI Trigger & Canvas UI Buttons)
        // =========================================================================

        private void OnTabletActivated(ActivateEventArgs args)
        {
            AttemptPlaceItem();
        }

        /// <summary>
        /// Call this to purchase and spawn the currently projected item if placement is valid.
        /// </summary>
        public void AttemptPlaceItem()
        {
            if (!isPlacementValid || activeGhostMesh == null || !activeGhostMesh.activeSelf)
            {
                if (tabletAudio != null && purchaseFailedSound != null)
                {
                    tabletAudio.PlayOneShot(purchaseFailedSound);
                }
                SendHapticRumble(0.3f, 0.1f);
                return;
            }

            FurnitureItem currentItem = catalogDatabase.GetItemAt(currentIndex);
            if (currentItem == null || currentItem.solidPrefab == null) return;

            // 1. Deduct Cash (route through ProgressionManager so the purchase is PERSISTED to
            //    the save file; it updates the tablet display + saves). Fall back to the tablet.
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCash(-currentItem.price);
            }
            else if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(-currentItem.price);
            }

            // 2. Instantiate Solid Physics Prefab
            GameObject newFurniture = Instantiate(currentItem.solidPrefab, lastValidPosition, lastValidRotation);
            newFurniture.name = $"{currentItem.displayName}_Spawned";

            // 3. Audio & Haptic Feedback
            if (tabletAudio != null && purchaseSuccessSound != null)
            {
                tabletAudio.PlayOneShot(purchaseSuccessSound);
            }
            SendHapticRumble(0.7f, 0.25f);

            // 4. Particle FX (Fallback procedural sparkle burst if custom FX unassigned)
            SpawnSuccessParticles(lastValidPosition);

            // 5. Re-evaluate placement right after spawning (so next item detects the newly spawned couch!)
            UpdateHologramProjection();
            UpdateUI();
        }

        public void NextItem()
        {
            if (catalogDatabase == null || catalogDatabase.availableItems.Count == 0) return;
            currentIndex = (currentIndex + 1) % catalogDatabase.availableItems.Count;
            SwitchItem();
        }

        public void PreviousItem()
        {
            if (catalogDatabase == null || catalogDatabase.availableItems.Count == 0) return;
            currentIndex--;
            if (currentIndex < 0) currentIndex = catalogDatabase.availableItems.Count - 1;
            SwitchItem();
        }

        public void RotateGhostClockwise()
        {
            currentGhostRotationY += 45f;
        }

        public void RotateGhostCounterClockwise()
        {
            currentGhostRotationY -= 45f;
        }

        private void SwitchItem()
        {
            if (tabletAudio != null && browseSound != null)
            {
                tabletAudio.PlayOneShot(browseSound);
            }
            SendHapticRumble(0.2f, 0.05f);

            if (activeGhostMesh != null)
            {
                Destroy(activeGhostMesh);
                activeGhostMesh = null;
            }
            UpdateUI();
        }

        private void UpdateUI()
        {
            if (catalogDatabase == null) return;
            FurnitureItem item = catalogDatabase.GetItemAt(currentIndex);
            if (item == null) return;

            if (itemNameText != null) itemNameText.text = item.displayName;
            if (itemPriceText != null) itemPriceText.text = $"${item.price:F2}";
            if (itemCategoryText != null) itemCategoryText.text = item.category;
            if (catalogProgressText != null) catalogProgressText.text = $"{currentIndex + 1} / {catalogDatabase.availableItems.Count}";
        }

        private void SpawnSuccessParticles(Vector3 pos)
        {
            if (customSpawnFX != null)
            {
                Instantiate(customSpawnFX, pos + Vector3.up * 0.5f, Quaternion.identity);
                return;
            }

            // Code-generated procedural sparkles fallback
            GameObject fxObj = new GameObject("FX_FurnitureSpawn");
            fxObj.transform.position = pos + Vector3.up * 0.5f;
            ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = 0.8f;
            main.startSpeed = 2.5f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.2f, 1f, 0.4f, 1f);

            var emission = ps.emission;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 30) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            Destroy(fxObj, 2f);
        }
    }
}
