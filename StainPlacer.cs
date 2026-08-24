using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Scatters visible STAINS (your dirty 3D object with a collider + DirtyTargetObject script)
    /// onto a room's FLOOR, WALLS, and optionally CEILING for Task 2.6 / cleaning (2.2).
    ///
    /// Uses the collider's true WORLD-SPACE bounds (roomBox.bounds) so stains land exactly on the
    /// wall/floor/ceiling surfaces even if the BoxCollider center is offset from the GameObject.
    /// Items are NOT parented (spawned at scene root) so a non-uniform room scale can't shear them.
    ///
    /// - Resize Stains To Fit = ON  -> stains are scaled to fit the surface and clamped inside the room.
    /// - Resize Stains To Fit = OFF -> stains keep their EXACT native prefab size; only position clamped.
    ///
    /// Setup:
    ///   - Stain prefab must have the DirtyTargetObject script (so SpongeRayCleaner can clean it).
    ///   - Put this script on the SAME room GameObject that has RoomVolume + the BoxCollider.
    ///   - Drag your stain prefab into the Stain Prefab slot.
    /// </summary>
    public class StainPlacer : MonoBehaviour
    {
        [Header("Stain Source")]
        [Tooltip("Your stain 3D object (collider + DirtyTargetObject).")]
        [SerializeField] private GameObject stainPrefab;

        [Header("Counts & Size")]
        [SerializeField] private int stainCount = 12;
        [SerializeField] private float minSize = 0.3f;
        [SerializeField] private float maxSize = 1.2f;

        [Header("Sizing")]
        [Tooltip("ON = resize stains to fit the surface. OFF = keep native prefab size, only clamp position.")]
        [SerializeField] private bool resizeStainsToFit = true;

        [Header("Surface Offsets")]
        [SerializeField] private float floorYOffset = 0.02f;      // gap above floor
        [SerializeField] private float wallSurfaceOffset = 0.1f;   // how far PROUD of the wall (into the room)
        [SerializeField] private float wallBottomOffset = 0.3f;    // gap above floor for stain center range
        [SerializeField] private float wallTopOffset = 0.4f;       // gap below ceiling
        [SerializeField] private float edgePad = 0.3f;
        [SerializeField] private bool includeCeiling = false;

        private BoxCollider roomBox;

        private void Awake()
        {
            roomBox = GetComponent<BoxCollider>();
            if (roomBox == null) roomBox = gameObject.AddComponent<BoxCollider>();
            roomBox.isTrigger = true;
        }

        private void Start() { if (stainPrefab != null) PlaceStains(); }

        [ContextMenu("Place Stains Now")]
        public void PlaceStains()
        {
            if (stainPrefab == null) return;

            // TRUE world-space bounds of the collider (accounts for any center offset / rotation / scale).
            Bounds b = roomBox.bounds;
            Vector3 center = b.center;
            Vector3 ext = b.extents; // half-size
            float floorY = b.min.y + floorYOffset;
            float wallBottomY = b.min.y + wallBottomOffset;
            float wallTopY = b.max.y - wallTopOffset;
            float wallMidY = (wallBottomY + wallTopY) * 0.5f;
            float wallHalfH = (wallTopY - wallBottomY) * 0.5f;

            int placed = 0;

            for (int i = 0; i < stainCount; i++)
            {
                float size = Random.Range(minSize, maxSize);
                if (size > (wallTopY - wallBottomY) - 0.1f) size = (wallTopY - wallBottomY) - 0.1f;

                float roll = Random.value;
                if (roll < 0.6f)
                {
                    // ---- FLOOR (proud above floor, toward room) ----
                    float hx = ext.x - edgePad - size * 0.5f;
                    float hz = ext.z - edgePad - size * 0.5f;
                    if (hx <= 0f || hz <= 0f) continue;
                    float x = center.x + Random.Range(-hx, hx);
                    float z = center.z + Random.Range(-hz, hz);
                    PlaceStain(new Vector3(x, floorY, z), Quaternion.Euler(-90f, Random.Range(0f, 360f), 0f), size, ref placed);
                }
                else if (roll < 0.95f || !includeCeiling)
                {
                    // ---- WALL (one of the 4 boundaries, placed PROUD into the room) ----
                    int wall = Random.Range(0, 4);
                    Vector3 pos; Quaternion rot;
                    if (wall == 0) // +X wall, face -X (into room)
                    {
                        float hz = ext.z - edgePad - size * 0.5f; if (hz <= 0f) continue;
                        pos = new Vector3(b.max.x - wallSurfaceOffset, wallMidY + Random.Range(-wallHalfH, wallHalfH), center.z + Random.Range(-hz, hz));
                        rot = Quaternion.Euler(0f, -90f, 0f);
                    }
                    else if (wall == 1) // -X wall, face +X
                    {
                        float hz = ext.z - edgePad - size * 0.5f; if (hz <= 0f) continue;
                        pos = new Vector3(b.min.x + wallSurfaceOffset, wallMidY + Random.Range(-wallHalfH, wallHalfH), center.z + Random.Range(-hz, hz));
                        rot = Quaternion.Euler(0f, 90f, 0f);
                    }
                    else if (wall == 2) // +Z wall, face -Z
                    {
                        float hx = ext.x - edgePad - size * 0.5f; if (hx <= 0f) continue;
                        pos = new Vector3(center.x + Random.Range(-hx, hx), wallMidY + Random.Range(-wallHalfH, wallHalfH), b.max.z - wallSurfaceOffset);
                        rot = Quaternion.Euler(0f, 180f, 0f);
                    }
                    else // -Z wall, face +Z
                    {
                        float hx = ext.x - edgePad - size * 0.5f; if (hx <= 0f) continue;
                        pos = new Vector3(center.x + Random.Range(-hx, hx), wallMidY + Random.Range(-wallHalfH, wallHalfH), b.min.z + wallSurfaceOffset);
                        rot = Quaternion.Euler(0f, 0f, 0f);
                    }
                    PlaceStain(pos, rot, size, ref placed);
                }
                else
                {
                    // ---- CEILING (only if enabled, proud below ceiling) ----
                    float hx = ext.x - edgePad - size * 0.5f;
                    float hz = ext.z - edgePad - size * 0.5f;
                    if (hx <= 0f || hz <= 0f) continue;
                    float x = center.x + Random.Range(-hx, hx);
                    float z = center.z + Random.Range(-hz, hz);
                    PlaceStain(new Vector3(x, b.max.y - floorYOffset, z), Quaternion.Euler(90f, 0f, 0f), size, ref placed);
                }
            }

            RoomVolume rv = GetComponent<RoomVolume>();
            if (rv != null && placed > 0) rv.AddMess(placed);
        }

        private void PlaceStain(Vector3 pos, Quaternion rot, float size, ref int placed)
        {
            GameObject s = Instantiate(stainPrefab, pos, rot);
            if (resizeStainsToFit)
                s.transform.localScale = Vector3.one * size; // sized to the surface it sits on
            // If resizeStainsToFit is OFF, the prefab's native scale is left untouched.
            s.layer = 0; // Default layer (project rule)
            placed++;
        }
    }
}
