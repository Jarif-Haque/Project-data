using System.Collections.Generic;
using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// ScriptableObject database containing all furniture items available in the decoration tablet.
    /// Create via: Create -> HoarderHero -> Furniture Catalog Database
    /// </summary>
    [CreateAssetMenu(fileName = "SO_FurnitureCatalogDatabase", menuName = "HoarderHero/Furniture Catalog Database", order = 2)]
    public class FurnitureCatalogSO : ScriptableObject
    {
        [Header("Catalog Items List")]
        [Tooltip("Assign all created FurnitureItem ScriptableObjects here in order")]
        public List<FurnitureItem> availableItems = new List<FurnitureItem>();

        /// <summary>
        /// Safe retrieval of an item by index.
        /// </summary>
        public FurnitureItem GetItemAt(int index)
        {
            if (availableItems == null || availableItems.Count == 0) return null;
            if (index < 0 || index >= availableItems.Count) return null;
            return availableItems[index];
        }

        /// <summary>
        /// Safe retrieval of an item by string ID.
        /// </summary>
        public FurnitureItem GetItemByID(string id)
        {
            if (availableItems == null) return null;
            foreach (var item in availableItems)
            {
                if (item != null && item.itemID == id)
                {
                    return item;
                }
            }
            return null;
        }
    }
}
