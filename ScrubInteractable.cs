using UnityEngine;
using UnityEngine.Events;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on dirty surfaces (walls, floors, windows) in Unity 6.
    /// It works with the custom URP_DirtVertexScrub shader to allow players to physically 
    /// rub dirt off the surface using their cleaning sponge in VR.
    /// Optimized using TRIGGER-based checks to ensure 100% reliable cleaning in VR even if 
    /// the player pushes their hand through the solid wall mesh!
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(Collider))]
    public class ScrubInteractable : MonoBehaviour
    {
        [Header("Scrubbing Settings")]
        [Tooltip("The unique ItemID of the cleaning tool required to clean this surface (e.g., 'sponge').")]
        [SerializeField] private string cleaningToolID = "sponge";

        [Tooltip("The physical radius of the cleaning brush stroke (in meters).")]
        [SerializeField] private float scrubRadius = 0.25f; // Increased slightly for easier VR scrubbing!

        [Tooltip("How fast the dirt dissolves when actively rubbed (higher = faster cleaning).")]
        [SerializeField] private float cleanSpeed = 4.0f;

        [Tooltip("Minimum speed the player must move the sponge to clean. Prevents static touch cleaning.")]
        [SerializeField] private float minimumScrubSpeed = 0.05f; // Lowered slightly so gentle rubbing is registered easily!

        [Header("Progression Pipeline")]
        [Tooltip("Fires once the surface is considered 'clean' (e.g., 90% of dirt removed).")]
        public UnityEvent OnSurfaceCleaned;

        private Mesh filterMesh;
        private Color[] vertexColors;
        private Vector3[] vertices;
        private bool isMeshInitialized = false;
        private bool isFullyCleaned = false;
        private int totalVerticesCount = 0;
        private int dirtyVerticesRemaining = 0;

        // Custom velocity tracker to bypass the kinematic/Instantaneous Rigidbody speed bug!
        private Vector3 lastToolPosition;
        private bool isFirstTrackFrame = true;

        private void Start()
        {
            // Ensure the collider is configured as a trigger so VR players can intersect the wall smoothly
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            InitializeMeshColors();
        }

        /// <summary>
        /// Populates the mesh with solid vertex colors on startup, ensuring the surface starts 100% dirty.
        /// </summary>
        private void InitializeMeshColors()
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogError($"[ScrubInteractable] Error on '{gameObject.name}': MeshFilter or Mesh is missing!");
                return;
            }

            // Create a unique instance of the mesh so we don't modify the source asset file!
            filterMesh = Instantiate(filter.sharedMesh);
            filter.mesh = filterMesh;

            vertices = filterMesh.vertices;
            totalVerticesCount = vertices.Length;
            vertexColors = new Color[totalVerticesCount];

            // Fill the vertex array with solid white, but set ALPHA to 1.0f (100% dirty)
            for (int i = 0; i < totalVerticesCount; i++)
            {
                vertexColors[i] = new Color(1f, 1f, 1f, 1f); // Alpha = 1.0f means fully dirty
            }

            filterMesh.colors = vertexColors;
            dirtyVerticesRemaining = totalVerticesCount;
            isMeshInitialized = true;

            Debug.Log($"[ScrubInteractable] '{gameObject.name}' initialized with {totalVerticesCount} dirty vertices.");
        }

        private void OnTriggerStay(Collider other)
        {
            if (!isMeshInitialized || isFullyCleaned) return;

            // 1. Verify if the overlapping object is our designated cleaning tool (the Sponge)
            var itemProperties = other.gameObject.GetComponentInParent<ItemProperties>() ?? other.gameObject.GetComponentInChildren<ItemProperties>();
            if (itemProperties == null) return;

            // Output log so developer can verify the collision is working
            Debug.Log($"[ScrubInteractable] Trigger overlap active with: '{other.gameObject.name}'. ItemID is: '{itemProperties.ItemID}'");

            if (itemProperties.ItemID != cleaningToolID) return;

            // 2. FIXED: Manual Velocity Tracker
            // Since VR hands hold tools "Instantaneously", the Rigidbody velocity is forced to 0 by the physics engine.
            // We calculate real movement speed manually by measuring the distance moved between frames.
            Vector3 currentToolPosition = other.transform.position;
            float calculatedSpeed = 0f;

            if (!isFirstTrackFrame)
            {
                float distanceMoved = Vector3.Distance(currentToolPosition, lastToolPosition);
                calculatedSpeed = distanceMoved / Time.deltaTime;
            }
            
            lastToolPosition = currentToolPosition;
            isFirstTrackFrame = false;

            // If the player is holding the sponge static without rubbing, ignore collision
            if (calculatedSpeed < minimumScrubSpeed)
            {
                Debug.Log($"[ScrubInteractable] Sponge detected, but speed ({calculatedSpeed:F2}) is below required minimum ({minimumScrubSpeed:F2}). Rub more actively!");
                return;
            }

            bool meshUpdated = false;

            // 3. Convert the tool's world position directly to the local space of the wall mesh
            // This is 1000% more reliable in VR than standard physical collision contacts!
            Vector3 localContactPoint = transform.InverseTransformPoint(currentToolPosition);

            // 4. Update adjacent vertex alphas
            for (int i = 0; i < totalVerticesCount; i++)
            {
                // Calculate distance in local mesh space
                float dist = Vector3.Distance(vertices[i], localContactPoint);
                if (dist < scrubRadius)
                {
                    // Lerp the alpha down toward 0.0f (clean) based on speed and contact duration
                    float oldAlpha = vertexColors[i].a;
                    vertexColors[i].a = Mathf.MoveTowards(oldAlpha, 0f, Time.deltaTime * cleanSpeed);

                    if (oldAlpha > 0f && vertexColors[i].a <= 0.01f)
                    {
                        dirtyVerticesRemaining--;
                    }

                    meshUpdated = true;
                }
            }

            // 5. Submit updated colors back to the GPU and update the live progress meters!
            if (meshUpdated)
            {
                filterMesh.colors = vertexColors;
                CheckCleanlinessPercentage();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Reset velocity tracking when sponge leaves the wall
            isFirstTrackFrame = true;
        }

        private void CheckCleanlinessPercentage()
        {
            float cleanRatio = 1f - ((float)dirtyVerticesRemaining / totalVerticesCount);
            
            // 💡 LIVE VISUALIZATION FEEDBACK:
            // Send the real-time scrubbing percentage directly to your wristwatch screen!
            if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Scrubbing Wall ({Mathf.RoundToInt(cleanRatio * 100)}%)");
                VRMenuTablet.Instance.UpdateProgress(cleanRatio);
            }

            // If the surface is 90% cleaned, trigger completion automatically
            if (cleanRatio >= 0.90f)
            {
                isFullyCleaned = true;
                CleanRemainingVertices();
                
                Debug.Log($"[ScrubInteractable] SUCCESS! '{gameObject.name}' has been fully scrubbed clean.");
                CleanItemSuccessfully();
            }
        }

        private void CleanItemSuccessfully()
        {
            // Trigger completion events (wrist watch updates)
            OnSurfaceCleaned?.Invoke();

            if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.SetActiveTaskInstruction("Wall Cleaned! (100%)");
                VRMenuTablet.Instance.AddCash(50f); // Reward cash!
            }

            // Disable colliders so it stops checking collisions and saves performance
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        private void CleanRemainingVertices()
        {
            // Clean remaining vertices (smooth finish)
            for (int i = 0; i < totalVerticesCount; i++)
            {
                vertexColors[i].a = 0f; // Force 100% clean
            }
            filterMesh.colors = vertexColors;
            dirtyVerticesRemaining = 0;
        }
    }
}
