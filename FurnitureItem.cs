using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// ScriptableObject defining an individual piece of furniture or decoration
    /// available for purchase in the Hoarder Hero catalog.
    /// Create via: Create -> HoarderHero -> Furniture Item
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Item_NewFurniture", menuName = "HoarderHero/Furniture Item", order = 1)]
    public class FurnitureItem : ScriptableObject
    {
        [Header("Item Identification")]
        [Tooltip("Unique string identifier (e.g., 'sofa_leather_01')")]
        public string itemID = "sofa_01";
        
        [Tooltip("Friendly name displayed on the tablet UI")]
        public string displayName = "Modern Leather Sofa";
        
        [Tooltip("Category classification")]
        public string category = "Living Room";

        [Header("Economy & Cost")]
        [Tooltip("Purchase cost deducted from VRMenuTablet cash pool")]
        [Min(0f)]
        public float price = 120.0f;

        [Header("3D Assets")]
        [Tooltip("The actual physical physics prefab spawned when purchased")]
        public GameObject solidPrefab;

        [Tooltip("Optional custom ghost mesh for hologram preview. If null, the script auto-generates one from solidPrefab")]
        public GameObject customGhostPrefab;

        [Header("Placement & Collision Bounds")]
        [Tooltip("Center offset for obstacle detection CheckBox relative to floor origin")]
        public Vector3 centerOffset = new Vector3(0f, 0.5f, 0f);

        [Tooltip("Half-extents (width/height/depth radius) for checking obstacles during hologram placement")]
        public Vector3 boundsExtents = new Vector3(0.6f, 0.5f, 0.4f);
    }
}
