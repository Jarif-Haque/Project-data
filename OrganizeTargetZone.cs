using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HoarderHero.Core
{
    /// <summary>
    /// Organization target zone (shelf / table slot).
    ///
    /// GHOST ON GRAB (reliable, event-driven):
    ///   - Instead of polling, this subscribes to each matching item's ACTUAL grab events
    ///     (selectEntered / selectExited). The instant you grab the item, the ghost shows;
    ///     the instant you let go, the ghost hides. No frame-polling, no missed frames.
    ///   - It also still shows the ghost when the item is simply near the shelf (trigger),
    ///     as a backup, so it behaves like the original version too.
    ///
    /// PLACEMENT: snaps ONLY when you release the item while it is inside this zone's trigger.
    /// ALIGNMENT: snaps to the ghost's exact transform (no tilting).
    /// CORRECT ZONE: only the item whose ItemID matches this zone's targetItemPrefab is used.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class OrganizeTargetZone : MonoBehaviour
    {
        [Header("Target Configurations")]
        [Tooltip("The organize prefab that belongs in this slot. Its ItemID is used to match the item you pick up.")]
        [SerializeField] private GameObject targetItemPrefab;

        [Tooltip("Exact snap position/rotation. If empty, uses this object's transform.")]
        [SerializeField] private Transform snapPivot;

        [Header("Visual Ghost Mesh Settings")]
        [SerializeField] private Material ghostMaterial;

        [Header("Audio FX")]
        [SerializeField] private AudioClip snapSound;

        [Header("Progression Pipeline")]
        public UnityEvent OnItemSuccessfullyOrganized;

        private GameObject ghostMeshInstance;
        private bool isOrganized = false;
        private Collider triggerCollider;
        private AudioSource audioSource;
        private string targetItemID = "";

        // Items that match this zone, currently subscribed to their grab events.
        private readonly List<XRBaseInteractable> registeredItems = new List<XRBaseInteractable>();
        private float scanTimer = 0f;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider>();
            triggerCollider.isTrigger = true;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && snapSound != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1.0f;
            }

            if (snapPivot == null) snapPivot = transform;
        }

        private void OnEnable() => ScanAndSubscribe();

        private void Start()
        {
            if (targetItemPrefab != null)
            {
                var targetProps = targetItemPrefab.GetComponent<ItemProperties>();
                if (targetProps != null)
                {
                    targetItemID = targetProps.ItemID;
                    Debug.Log($"[OrganizeTargetZone] '{gameObject.name}' initialized. Target Item ID = '{targetItemID}'");
                }
                else
                {
                    Debug.LogError($"[OrganizeTargetZone] '{gameObject.name}': Target Item Prefab has no 'ItemProperties' script!");
                }
            }
            else
            {
                Debug.LogError($"[OrganizeTargetZone] '{gameObject.name}': Target Item Prefab slot is EMPTY! Assign the organize prefab.");
            }

            if (string.IsNullOrEmpty(targetItemID))
                Debug.LogWarning($"[OrganizeTargetZone] '{gameObject.name}': targetItemID is EMPTY. Set a UNIQUE ItemID on the organize prefab.");

            EnsureGhostMaterial();
            CreateGhostMesh();
            ScanAndSubscribe();
        }

        private void Update()
        {
            if (isOrganized) return;

            // Re-scan periodically so items spawned at runtime by ItemScatterer get subscribed.
            scanTimer -= Time.deltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = 0.5f;
                ScanAndSubscribe();
            }

            // Safety net: if any matching item is currently being held, keep the ghost on.
            bool anyHeld = false;
            for (int i = 0; i < registeredItems.Count; i++)
            {
                var it = registeredItems[i];
                if (it != null && it.isSelected) { anyHeld = true; break; }
            }
            if (anyHeld) SetGhostVisibility(true);
        }

        // ------------------------------------------------------------------
        // EVENT-DRIVEN GHOST (reliable on-grab)
        // ------------------------------------------------------------------
        private void ScanAndSubscribe()
        {
            if (isOrganized) return;
            if (string.IsNullOrEmpty(targetItemID)) return;

            var allInteractables = Object.FindObjectsByType<XRBaseInteractable>(FindObjectsSortMode.None);
            foreach (var it in allInteractables)
            {
                if (it == null || registeredItems.Contains(it)) continue;

                // Match the ItemID from ItemProperties anywhere on the object tree.
                var props = it.GetComponent<ItemProperties>()
                            ?? it.GetComponentInChildren<ItemProperties>()
                            ?? it.GetComponentInParent<ItemProperties>();
                if (props == null || props.ItemID != targetItemID) continue;

                registeredItems.Add(it);
                it.selectEntered.AddListener(OnItemGrabbed);
                it.selectExited.AddListener(OnItemReleased);
            }
        }

        private void OnItemGrabbed(SelectEnterEventArgs args) => SetGhostVisibility(true);
        private void OnItemReleased(SelectExitEventArgs args) => SetGhostVisibility(false);

        // ------------------------------------------------------------------
        // BACKUP: ghost shows when the item is near the shelf (like before)
        // ------------------------------------------------------------------
        private void OnTriggerEnter(Collider other)
        {
            if (isOrganized) return;
            if (IsMatchingTarget(other.gameObject)) SetGhostVisibility(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (isOrganized) return;
            if (IsMatchingTarget(other.gameObject)) SetGhostVisibility(false);
        }

        private void OnTriggerStay(Collider other)
        {
            if (isOrganized) return;
            if (IsMatchingTarget(other.gameObject, out XRBaseInteractable interactable))
            {
                // Snap ONLY when the player released the item while inside the trigger.
                if (interactable != null && !interactable.isSelected)
                {
                    SnapItemToPlace(interactable);
                }
            }
        }

        private bool IsMatchingTarget(GameObject obj)
            => IsMatchingTarget(obj, out _);

        private bool IsMatchingTarget(GameObject obj, out XRBaseInteractable interactable)
        {
            interactable = null;
            var itemProperties = obj.GetComponentInParent<ItemProperties>() ?? obj.GetComponentInChildren<ItemProperties>();
            if (itemProperties != null && itemProperties.ItemID == targetItemID)
            {
                interactable = itemProperties.GetComponent<XRBaseInteractable>()
                            ?? itemProperties.GetComponentInParent<XRBaseInteractable>()
                            ?? itemProperties.GetComponentInChildren<XRBaseInteractable>();
                return true;
            }
            return false;
        }

        private void SnapItemToPlace(XRBaseInteractable interactable)
        {
            isOrganized = true;
            SetGhostVisibility(false);

            GameObject rootObj = interactable.gameObject;

            // Snap to the ghost's exact world transform (no tilt).
            Transform targetTransform = (ghostMeshInstance != null) ? ghostMeshInstance.transform : snapPivot;
            rootObj.transform.SetPositionAndRotation(targetTransform.position, targetTransform.rotation);

            Rigidbody rb = rootObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            if (interactable != null) interactable.enabled = false;

            if (audioSource != null && snapSound != null) audioSource.PlayOneShot(snapSound);
            OnItemSuccessfullyOrganized?.Invoke();

            triggerCollider.enabled = false;
            UnsubscribeAll();
            if (ghostMeshInstance != null) Destroy(ghostMeshInstance);
        }

        private void UnsubscribeAll()
        {
            foreach (var it in registeredItems)
            {
                if (it != null)
                {
                    it.selectEntered.RemoveListener(OnItemGrabbed);
                    it.selectExited.RemoveListener(OnItemReleased);
                }
            }
            registeredItems.Clear();
        }

        // Creates a translucent cyan hologram material at runtime if none was assigned.
        private void EnsureGhostMaterial()
        {
            if (ghostMaterial != null) return;
            ghostMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
            if (ghostMaterial != null) ghostMaterial.color = new Color(0.2f, 0.8f, 1f, 0.45f);
        }

        private void CreateGhostMesh()
        {
            if (targetItemPrefab == null || ghostMaterial == null) return;

            ghostMeshInstance = Instantiate(targetItemPrefab, snapPivot.position, snapPivot.rotation, null);
            ghostMeshInstance.transform.localScale = targetItemPrefab.transform.localScale;

            var rb = ghostMeshInstance.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            var interactable = ghostMeshInstance.GetComponent<XRBaseInteractable>() ?? ghostMeshInstance.GetComponentInParent<XRBaseInteractable>();
            if (interactable != null) Destroy(interactable);

            var itemProps = ghostMeshInstance.GetComponent<ItemProperties>() ?? ghostMeshInstance.GetComponentInParent<ItemProperties>();
            if (itemProps != null) Destroy(itemProps);

            foreach (var col in ghostMeshInstance.GetComponentsInChildren<Collider>()) Destroy(col);

            foreach (var renderer in ghostMeshInstance.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] mats = new Material[renderer.materials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                renderer.materials = mats;
            }

            SetGhostVisibility(false);
        }

        private void SetGhostVisibility(bool isVisible)
        {
            if (ghostMeshInstance != null) ghostMeshInstance.SetActive(isVisible);
        }

        private void OnDestroy()
        {
            UnsubscribeAll();
            if (ghostMeshInstance != null) Destroy(ghostMeshInstance);
        }
    }
}
