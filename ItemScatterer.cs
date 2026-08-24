using System.Collections.Generic;
using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Scatters ITEMS inside a room for Task 2.6. Attach one to EACH RoomVolume GameObject.
    /// Pools: Trash, Clutter, Valuable, Organize.
    /// Repair items are placed manually (not scattered). Stains use StainPlacer.
    ///
    /// YOUR PREFABS KEEP THEIR EXACT NATIVE SCALE/SHAPE. This script NEVER resizes them.
    /// If a pool is empty, that category is simply skipped (no placeholder cubes are spawned),
    /// so you will only ever see your real prefabs - never a changed shape.
    /// All items go on the Default layer (project rule) and are tagged.
    /// </summary>
    public class ItemScatterer : MonoBehaviour
    {
        [Header("Scatter Counts")]
        [SerializeField] private int trashCount = 25;
        [SerializeField] private int clutterCount = 15;
        [SerializeField] private int valuableCount = 5;
        [SerializeField] private int organizeCount = 5;

        [Header("Prefab Pools (empty pool = category skipped, no placeholder)")]
        [SerializeField] private List<GameObject> trashPrefabs = new List<GameObject>();
        [SerializeField] private List<GameObject> clutterPrefabs = new List<GameObject>();
        [SerializeField] private List<GameObject> valuablePrefabs = new List<GameObject>();
        [SerializeField] private List<GameObject> organizePrefabs = new List<GameObject>();

        [Header("Placement")]
        [SerializeField] private float yOffset = 0.25f;
        [SerializeField] private float edgePadding = 0.6f;

        private BoxCollider volume;

        private void Awake()
        {
            volume = GetComponent<BoxCollider>();
            if (volume == null) volume = gameObject.AddComponent<BoxCollider>();
            volume.isTrigger = true;
        }

        private void Start() { ScatterAll(); }

        [ContextMenu("Scatter Items Now")]
        public void ScatterAll()
        {
            Scatter(trashPrefabs, trashCount, "Trash");
            // Clutter is just extra trash (cardboard boxes / junk) -> tag it "Trash" too so it
            // can be thrown into the TrashDisposalZone and the room can actually reach clean.
            Scatter(clutterPrefabs, clutterCount, "Trash");
            Scatter(valuablePrefabs, valuableCount, "Valuable");
            Scatter(organizePrefabs, organizeCount, "Organize");

            RoomVolume rv = GetComponent<RoomVolume>();
            if (rv != null) rv.AddMess(trashCount + clutterCount);
        }

        // Sets the GameObject tag only if the tag actually exists, to avoid throwing
        // exceptions when a custom tag hasn't been created in the Tag Manager.
        private void SetTagSafely(GameObject go, string tag)
        {
            if (string.IsNullOrEmpty(tag)) return;
            try { go.tag = tag; }
            catch (UnityException) { /* tag not defined - ignore */ }
        }

        private void Scatter(List<GameObject> pool, int count, string tag)
        {
            if (count <= 0) return;

            // No prefabs assigned -> skip this category. We do NOT spawn placeholder cubes.
            if (pool == null || pool.Count == 0)
            {
                Debug.LogWarning($"[ItemScatterer] '{tag}' pool is empty on {gameObject.name} -> skipped (no items spawned).");
                return;
            }

            Vector3 half = volume.size * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector3 local = new Vector3(
                    Random.Range(-half.x + edgePadding, half.x - edgePadding),
                    yOffset,
                    Random.Range(-half.z + edgePadding, half.z - edgePadding)
                );
                Vector3 world = transform.TransformPoint(local);

                // Instantiate keeps the prefab's native scale/shape EXACTLY.
                GameObject prefab = pool[Random.Range(0, pool.Count)];
                GameObject go = Instantiate(prefab, world, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                go.transform.localScale = prefab.transform.localScale; // GUARANTEE exact native size
                SetTagSafely(go, tag);
                go.layer = 0; // Default layer (project rule)
                // Intentionally NOT parented: a non-uniform parent scale would shear/stretch the item.
            }
        }
    }
}
