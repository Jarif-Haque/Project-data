using UnityEngine;

namespace HoarderHero.Core
{
    public enum ItemCategory { Trash, Valuable, Organize, Repair }

    [DisallowMultipleComponent]
    public class ItemProperties : MonoBehaviour
    {
        [Header("Classification")]
        [Tooltip("What category does this item belong to?")]
        [SerializeField] private ItemCategory itemCategory = ItemCategory.Trash;

        [Tooltip("A unique string identifier to match items (e.g., 'sponge', 'hammer', 'sodacan'). Avoids brittle name-string checks!")]
        [SerializeField] private string itemID = "sponge";

        [Header("Progression Metrics")]
        [Tooltip("Point score or cash awarded upon successful cleanup.")]
        [SerializeField] private float cleanupValue = 10f;

        [Tooltip("Store purchase value if bought as a decoration.")]
        [SerializeField] private float purchaseCost = 50f;

        [Header("Interaction Details")]
        [Tooltip("Toggle ON if this prop demands two-handed lifting.")]
        [SerializeField] private bool requiresTwoHands = false;

        public ItemCategory Category => itemCategory;
        public string ItemID => itemID;
        public float CleanupValue => cleanupValue;
        public float PurchaseCost => purchaseCost;
        public bool RequiresTwoHands => requiresTwoHands;

        private void Start()
        {
            // Auto-tag items on start to prevent editor configuration mistakes.
            // Guarded so a missing tag in the Tag Manager never throws.
            if (itemCategory == ItemCategory.Trash) SetTagSafely("Trash");
            else if (itemCategory == ItemCategory.Valuable) SetTagSafely("Valuable");
        }

        private void SetTagSafely(string tag)
        {
            try { gameObject.tag = tag; }
            catch (UnityException) { /* tag not defined - ignore */ }
        }
    }
}
