using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HoarderHero.Core
{
    /// <summary>
    /// The office-hub "laptop" shop (Task 2.7).
    /// GRAB the laptop to open the World-Space upgrade menu (opens on grab, closes on release).
    /// You can also press the index trigger while holding to toggle it.
    ///
    /// SHOW/HIDE METHOD: This keeps the canvas GameObject ALWAYS ACTIVE and toggles a
    /// CanvasGroup instead. So your Button / Image / XR Poke Follow Affordance components
    /// are NEVER auto-disabled (no more greyed-out elements) - only visibility changes.
    /// </summary>
    public class UpgradeStation : MonoBehaviour
    {
        [Header("Shop UI")]
        [SerializeField] private Canvas shopCanvas;            // World-Space canvas
        [SerializeField] private Transform buttonContainer;    // VerticalLayoutGroup holding upgrade buttons
        [SerializeField] private GameObject upgradeButtonPrefab; // UI button w/ TMP_Text child
        [SerializeField] private TMP_Text statusText;

        [Header("Interaction")]
        [Tooltip("If ON, the canvas is repositioned in front of the player when opened. Turn OFF to keep the canvas exactly where you placed it.")]
        [SerializeField] private bool showInFrontOfPlayer = false;
        [Tooltip("Open the shop automatically when the laptop is grabbed (recommended).")]
        [SerializeField] private bool openOnGrab = true;

        private XRBaseInteractable interactable;
        private CanvasGroup canvasGroup;
        private bool isOpen = false;

        private void Awake()
        {
            // Find the grab component on this object (BaseInteractableItem / XRGrabInteractable).
            interactable = GetComponent<XRBaseInteractable>();
            if (interactable == null) interactable = GetComponentInChildren<XRBaseInteractable>();

            if (interactable != null)
            {
                interactable.selectEntered.AddListener(OnGrabbed);
                interactable.selectExited.AddListener(OnReleased);
            }
        }

        private void Start()
        {
            // Auto-add a CanvasGroup on the canvas if none exists (used for show/hide).
            if (shopCanvas != null)
            {
                canvasGroup = shopCanvas.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = shopCanvas.gameObject.AddComponent<CanvasGroup>();
            }

            BuildButtons();
            RefreshStatus();

            // Start hidden via CanvasGroup (NOT SetActive), so components stay enabled.
            SetShopVisible(false);
        }

        private void OnDestroy()
        {
            if (interactable != null)
            {
                interactable.selectEntered.RemoveListener(OnGrabbed);
                interactable.selectExited.RemoveListener(OnReleased);
            }
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (openOnGrab) OpenShop();
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            CloseShop();
        }

        // Called by XRI 'activated' event on the laptop (index trigger while holding it)
        public void ToggleShop()
        {
            if (isOpen) CloseShop();
            else OpenShop();
        }

        public void OpenShop()
        {
            if (shopCanvas == null) return;
            isOpen = true;

            if (showInFrontOfPlayer && Camera.main != null)
            {
                // Place the canvas ~1.2m in front of the player, facing them
                Vector3 forward = Camera.main.transform.forward;
                forward.y = 0f; forward.Normalize();
                shopCanvas.transform.position = Camera.main.transform.position + forward * 1.2f + Vector3.up * 0.4f;
                shopCanvas.transform.LookAt(Camera.main.transform.position);
                shopCanvas.transform.Rotate(0f, 180f, 0f);
            }

            SetShopVisible(true);
            BuildButtons();
            RefreshStatus();
        }

        public void CloseShop()
        {
            isOpen = false;
            SetShopVisible(false);
        }

        // Toggle visibility with CanvasGroup - keeps all child components ENABLED.
        private void SetShopVisible(bool visible)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        // Build one button per upgrade defined in ProgressionManager (no manual onClick wiring needed)
        private void BuildButtons()
        {
            if (buttonContainer == null || upgradeButtonPrefab == null) return;
            foreach (Transform child in buttonContainer) Destroy(child.gameObject);

            if (ProgressionManager.Instance == null) return;

            foreach (var up in ProgressionManager.Instance.AvailableUpgrades)
            {
                GameObject btn = Instantiate(upgradeButtonPrefab, buttonContainer);
                var uiBtn = btn.GetComponent<Button>();
                var label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = $"{up.displayName}  (${up.cost})";
                string id = up.id; // local copy for the closure
                if (uiBtn != null) uiBtn.onClick.AddListener(() => TryBuy(id));
            }
        }

        // Wired from each upgrade button's OnClick
        public void TryBuy(string upgradeId)
        {
            if (ProgressionManager.Instance == null) return;
            bool ok = ProgressionManager.Instance.PurchaseUpgrade(upgradeId);
            RefreshStatus();
            if (statusText != null)
                statusText.text = ok ? $"Purchased {upgradeId}!" : $"Cannot buy {upgradeId} (need cash / already owned)";
        }

        public void RefreshStatus()
        {
            if (statusText == null || ProgressionManager.Instance == null) return;
            statusText.text = $"Cash: ${ProgressionManager.Instance.GetCash():F2}\nRooms cleaned: {ProgressionManager.Instance.CleanedRoomCount}/4";
        }
    }
}
