using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using TMPro;

namespace HoarderHero.Core
{
    /// <summary>
    /// Attach this to your SELLER TOOL (a scanner gun, like the Sponge but for selling).
    /// When held it shoots a laser from the tool tip.
    ///  - AIM at a VALUABLE -> the laser turns GREEN and a floating HOVER UI shows the item's price.
    ///  - PRESS THE INDEX TRIGGER while aiming -> the valuable is SOLD for its price
    ///    (cash added to tablet + saved profile), gold sparkle plays, item disappears.
    ///
    /// Auto-configures its own LineRenderer + a floating price label (TextMeshPro) in code,
    /// so you don't need to build any UI objects yourself.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SellerGunTool : MonoBehaviour
    {
        [Header("Raycast Configurations")]
        [Tooltip("Front tip of the tool where the laser starts. If empty, uses this transform.")]
        [SerializeField] private Transform rayOrigin;
        [Tooltip("Maximum laser range in meters.")]
        [SerializeField] private float maxRayDistance = 5f;

        [Header("Laser Visuals")]
        [SerializeField] private Color idleLaserColor = Color.cyan;
        [SerializeField] private Color matchingLaserColor = Color.green;
        [SerializeField] private float laserLineWidth = 0.015f;

        [Header("Hover Price UI (optional override)")]
        [Tooltip("Optional: assign a world-space TMP_Text to show the price. If empty, one is auto-created.")]
        [SerializeField] private TMP_Text priceLabel;

        [Header("Sell Audio / Feedback")]
        [SerializeField] private AudioClip sellSound;

        private LineRenderer lineRenderer;
        private XRBaseInteractable grabInteractable;
        private Collider[] myColliders;
        private Collider2D[] myColliders2D;
        private AudioSource audioSource;

        private GameObject priceLabelHolder;
        private Transform canvasTransform;

        private void Awake()
        {
            grabInteractable = GetComponent<XRBaseInteractable>();
            myColliders = GetComponentsInChildren<Collider>();
            myColliders2D = GetComponentsInChildren<Collider2D>();

            if (rayOrigin == null) rayOrigin = transform;

            // ---- LineRenderer (auto) ----
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null) lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.startWidth = laserLineWidth;
            lineRenderer.endWidth = laserLineWidth;
            lineRenderer.positionCount = 2;
            lineRenderer.useWorldSpace = true;
            lineRenderer.material = new Material(Shader.Find("Hidden/Internal-Colored"));
            lineRenderer.enabled = false;

            // ---- AudioSource (auto) ----
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
            }

            // ---- Price hover label (auto-created if not assigned) ----
            if (priceLabel == null) CreateAutoPriceLabel();
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
                grabInteractable.activated.AddListener(OnSqueezeTrigger);
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
                grabInteractable.activated.RemoveListener(OnSqueezeTrigger);
        }

        private void OnDestroy()
        {
            if (priceLabelHolder != null) Destroy(priceLabelHolder);
        }

        private void Update()
        {
            // Only active while held.
            if (grabInteractable == null || !grabInteractable.isSelected)
            {
                lineRenderer.enabled = false;
                SetPriceVisible(false);
                return;
            }

            lineRenderer.enabled = true;
            AimLaser();
        }

        // ------------------------------------------------------------------
        // AIM: draw laser + show/hide price hover UI
        // ------------------------------------------------------------------
        private void AimLaser()
        {
            lineRenderer.SetPosition(0, rayOrigin.position);
            Vector3 direction = rayOrigin.forward;
            Ray ray = new Ray(rayOrigin.position, direction);

            // Default idle color + end point.
            lineRenderer.startColor = idleLaserColor;
            lineRenderer.endColor = idleLaserColor;
            lineRenderer.SetPosition(1, rayOrigin.position + direction * maxRayDistance);

            SetOwnCollidersEnabled(false);

            bool didHit3D = Physics.Raycast(ray, out RaycastHit hitInfo3D, maxRayDistance);
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, maxRayDistance);

            SetOwnCollidersEnabled(true);

            ItemProperties targetProps = null;

            // CASE A: 3D hit
            if (didHit3D)
            {
                lineRenderer.SetPosition(1, hitInfo3D.point);
                targetProps = hitInfo3D.collider.GetComponentInParent<ItemProperties>() ?? hitInfo3D.collider.GetComponentInChildren<ItemProperties>();
            }
            // CASE B: 2D hit
            else if (hit2D.collider != null)
            {
                lineRenderer.SetPosition(1, new Vector3(hit2D.point.x, hit2D.point.y, hit2D.transform.position.z));
                targetProps = hit2D.collider.GetComponentInParent<ItemProperties>() ?? hit2D.collider.GetComponentInChildren<ItemProperties>();
            }

            // Is it a VALUABLE (category Valuable or tag Valuable)?
            if (targetProps != null && IsValuable(targetProps))
            {
                lineRenderer.startColor = matchingLaserColor;
                lineRenderer.endColor = matchingLaserColor;
                Vector3 hitPos = lineRenderer.GetPosition(1);
                SetPrice($"${targetProps.CleanupValue:F2}", hitPos);
            }
            else
            {
                SetPriceVisible(false);
            }
        }

        private bool IsValuable(ItemProperties props)
        {
            if (props.Category == ItemCategory.Valuable) return true;
            // Safety: also allow via tag.
            return props.CompareTag("Valuable");
        }

        // ------------------------------------------------------------------
        // SELL on trigger
        // ------------------------------------------------------------------
        private void OnSqueezeTrigger(ActivateEventArgs args)
        {
            Vector3 direction = rayOrigin.forward;
            Ray ray = new Ray(rayOrigin.position, direction);

            SetOwnCollidersEnabled(false);
            bool didHit3D = Physics.Raycast(ray, out RaycastHit hitInfo3D, maxRayDistance);
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, maxRayDistance);
            SetOwnCollidersEnabled(true);

            ItemProperties targetProps = null;
            GameObject targetItem = null;

            if (didHit3D)
            {
                targetItem = hitInfo3D.collider.gameObject;
                targetProps = hitInfo3D.collider.GetComponentInParent<ItemProperties>() ?? hitInfo3D.collider.GetComponentInChildren<ItemProperties>();
            }
            else if (hit2D.collider != null)
            {
                targetItem = hit2D.collider.gameObject;
                targetProps = hit2D.collider.GetComponentInParent<ItemProperties>() ?? hit2D.collider.GetComponentInChildren<ItemProperties>();
            }

            if (targetProps == null || !IsValuable(targetProps)) return;
            SellItem(targetItem, targetProps, args.interactorObject);
        }

        private void SellItem(GameObject item, ItemProperties props, IXRInteractor interactor)
        {
            float value = props.CleanupValue;

            // 1. Credit cash (ProgressionManager updates tablet + saves).
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCash(value);
            }
            else if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(value);
            }

            // 2. Toast on wrist tablet.
            if (VRMenuTablet.Instance != null)
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Sold {item.name} for ${value:F2}!");

            // 3. Feedback.
            if (audioSource != null && sellSound != null) audioSource.PlayOneShot(sellSound);
            TriggerControllerHaptic(interactor, 0.8f, 0.15f);
            CreateGoldSparkle(item.transform.position);

            // 4. Remove item.
            Destroy(item);
            SetPriceVisible(false);
        }

        // ------------------------------------------------------------------
        // Hover price UI
        // ------------------------------------------------------------------
        private void SetPrice(string text, Vector3 worldPos)
        {
            if (priceLabel == null) return;
            priceLabel.text = text;
            // Move the whole label (canvas root = background + text together).
            if (priceLabelHolder != null)
            {
                priceLabelHolder.transform.position = worldPos + Vector3.up * 0.15f;
                // Billboards the label so it always faces the camera / player.
                if (Camera.main != null)
                {
                    priceLabelHolder.transform.rotation =
                        Quaternion.LookRotation(priceLabelHolder.transform.position - Camera.main.transform.position);
                }
            }
            SetPriceVisible(true);
        }

        private void SetPriceVisible(bool visible)
        {
            if (priceLabelHolder != null) priceLabelHolder.SetActive(visible);
        }

        // Builds a world-space Canvas + TextMeshProUGUI price label automatically so no manual
        // UI setup is needed. Robustly finds any TMP font already imported into the project.
        private void CreateAutoPriceLabel()
        {
            TMP_FontAsset font = FindTMPFont();

            // Root holder sits at world origin; a World-Space Canvas makes the text render.
            GameObject holder = new GameObject("SellerPriceLabel");

            // World-Space Canvas
            Canvas canvas = holder.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // 1:1 world-space scale so we can place text with world coordinates easily.
            RectTransform canvasRect = holder.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(3f, 1f);
            canvasRect.localScale = Vector3.one * 0.009f;  // 1/3 of previous size (very compact VR tag)

            // Text (TextMeshProUGUI is the UGUI component used on a Canvas).
            GameObject textObj = new GameObject("LabelText");
            textObj.transform.SetParent(holder.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            priceLabel = textObj.AddComponent<TextMeshProUGUI>();
            priceLabel.font = font;
            priceLabel.fontSize = 40f;      // in canvas units (canvas is scaled down 0.07x)
            priceLabel.alignment = TextAlignmentOptions.Center;
            priceLabel.color = Color.yellow;
            priceLabel.text = "$0";
            priceLabel.enableWordWrapping = false;

            // Dark background quad behind the text for readability.
            GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "LabelBackground";
            bg.transform.SetParent(holder.transform, false);
            bg.transform.localScale = new Vector3(1.2f, 0.4f, 1f);
            bg.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            var bgRenderer = bg.GetComponent<Renderer>();
            bgRenderer.material = new Material(Shader.Find("Hidden/Internal-Colored"));
            bgRenderer.material.color = new Color(0f, 0f, 0f, 0.65f);
            Destroy(bg.GetComponent<Collider>());

            priceLabelHolder = holder;

            if (font == null)
            {
                Debug.LogWarning("[SellerGunTool] Could not find a TextMeshPro font to auto-build the price label. Assign a font on the Price Label in the Inspector, or Import TMP Essential Resources.");
            }

            SetPriceVisible(false);
        }

        // Finds a usable TMP font: default setting first, then any imported TMP_FontAsset.
        private TMP_FontAsset FindTMPFont()
        {
            try
            {
                if (TMP_Settings.defaultFontAsset != null)
                    return TMP_Settings.defaultFontAsset;
            }
            catch { }

            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null && fonts.Length > 0)
                return fonts[0];

            return null;
        }

        private void SetOwnCollidersEnabled(bool isEnabled)
        {
            if (myColliders != null)
                foreach (var col in myColliders) if (col != null) col.enabled = isEnabled;
            if (myColliders2D != null)
                foreach (var col in myColliders2D) if (col != null) col.enabled = isEnabled;
        }

        private void TriggerControllerHaptic(IXRInteractor interactor, float amplitude, float duration)
        {
            if (interactor is XRBaseInputInteractor inputInteractor)
                inputInteractor.xrController?.SendHapticImpulse(amplitude, duration);
            else if (interactor is XRBaseControllerInteractor controllerInteractor)
                controllerInteractor.xrController?.SendHapticImpulse(amplitude, duration);
        }

        private void CreateGoldSparkle(Vector3 position)
        {
            GameObject fx = new GameObject("GoldSparkle");
            fx.transform.position = position;
            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = 0.7f;
            main.startSpeed = 2.5f;
            main.startSize = 0.1f;
            main.startColor = new Color(1f, 0.84f, 0.2f, 1f);
            main.playOnAwake = true;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var renderer = fx.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));
            ps.Play();
            Destroy(fx, 1.0f);
        }
    }
}
