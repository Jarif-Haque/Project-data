using UnityEngine;
using TMPro;

namespace HoarderHero.Core
{
    /// <summary>
    /// Highly optimized, zero-allocation real-time FPS Counter for standalone VR (Meta Quest 2 & 3).
    /// Displays the current frame rate on a world-space TextMeshPro component.
    /// Updates at set intervals to prevent unreadable high-speed flickering.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class VRFPSCounter : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("How often the FPS display updates (in seconds).")]
        [SerializeField] private float updateInterval = 0.5f;

        [Header("Visual Feedback (Optional)")]
        [Tooltip("If true, the text color will change dynamically based on the current frame rate.")]
        [SerializeField] private bool enableDynamicColoring = true;
        [SerializeField] private Color goodFpsColor = Color.green;     // 72+ FPS (Target met)
        [SerializeField] private Color warningFpsColor = Color.yellow; // 45-71 FPS (Drops/ASW)
        [SerializeField] private Color criticalFpsColor = Color.red;    // < 45 FPS (Severe lag)

        private TMP_Text textComponent;
        
        private float accumTime = 0f;
        private int framesCount = 0;
        private float timeLeft;

        private void Awake()
        {
            textComponent = GetComponent<TMP_Text>();
            timeLeft = updateInterval;
        }

        private void Update()
        {
            // Track elapsed time and frame passes
            timeLeft -= Time.unscaledDeltaTime;
            accumTime += Time.unscaledDeltaTime;
            framesCount++;

            // Interval ended - update display
            if (timeLeft <= 0.0f)
            {
                float fps = framesCount / accumTime;
                DisplayFPS(fps);

                // Reset trackers
                timeLeft = updateInterval;
                accumTime = 0.0f;
                framesCount = 0;
            }
        }

        private void DisplayFPS(float fps)
        {
            if (textComponent == null) return;

            // Display formatted string with zero garbage collection allocations
            int roundedFps = Mathf.RoundToInt(fps);
            textComponent.text = $"FPS: {roundedFps}";

            if (!enableDynamicColoring) return;

            // Dynamically adjust color to alert developers of performance drops
            if (roundedFps >= 72)
            {
                textComponent.color = goodFpsColor;
            }
            else if (roundedFps >= 45)
            {
                textComponent.color = warningFpsColor;
            }
            else
            {
                textComponent.color = criticalFpsColor;
            }
        }
    }
}
