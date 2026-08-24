using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace HoarderHero.Core
{
    /// <summary>
    /// Governs the wearable computer smartwatch/tablet attached to the player's left hand in Unity 6.
    /// It displays real-time levels statistics: Level Progress %, Current Cash, and active task prompts.
    /// This script acts as the core UI controller for the Phase 1 MVP.
    /// </summary>
    public class VRMenuTablet : MonoBehaviour
    {
        [Header("UI Text References")]
        [SerializeField] private TMP_Text progressPercentageText;
        [SerializeField] private TMP_Text currentCashText;
        [SerializeField] private TMP_Text activeTaskStatusText;

        [Header("UI Graphical Elements")]
        [SerializeField] private Slider progressFillBar;
        [SerializeField] private Image statusPulseLight;

        [Header("Testing Defaults (For Editor Preview)")]
        [SerializeField] private float initialCash = 150f;

        private float currentProgress = 0f;
        private float currentCashValue = 0f;
        public float CurrentCash => currentCashValue;

        /// <summary>Directly set the cash value (used by ProgressionManager when loading a save).</summary>
        public void SetCash(float amount)
        {
            currentCashValue = amount;
            UpdateDisplay();
        }

        // Singleton-like instance for easy progression routing
        public static VRMenuTablet Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Set up starting values from local memory
            currentCashValue = initialCash;
            UpdateDisplay();
        }

        /// <summary>
        /// Call this method to update the level progress percentage.
        /// </summary>
        /// <param name="normalizedProgress">Value between 0.0f and 1.0f</param>
        public void UpdateProgress(float normalizedProgress)
        {
            currentProgress = Mathf.Clamp01(normalizedProgress);
            UpdateDisplay();
            
            // Pulse the status light green on progress update
            if (statusPulseLight != null)
            {
                StartCoroutine(PulseStatusLight(Color.green));
            }
        }

        /// <summary>
        /// Call this method to add cash and update the smartwatch.
        /// </summary>
        public void AddCash(float amount)
        {
            currentCashValue += amount;
            UpdateDisplay();
            
            // Pulse the status light gold on cash update
            if (statusPulseLight != null)
            {
                StartCoroutine(PulseStatusLight(new Color(1f, 0.7f, 0f)));
            }
        }

        /// <summary>
        /// Sets a new text instructions prompt for the player's active task.
        /// </summary>
        public void SetActiveTaskInstruction(string instructionText)
        {
            if (activeTaskStatusText != null)
            {
                activeTaskStatusText.text = instructionText;
            }
        }

        private void UpdateDisplay()
        {
            // 1. Format and write percentages (e.g., "24%")
            if (progressPercentageText != null)
            {
                progressPercentageText.text = $"{Mathf.RoundToInt(currentProgress * 100)}%";
            }

            // 2. Set the physical UI Slider fill
            if (progressFillBar != null)
            {
                progressFillBar.value = currentProgress;
            }

            // 3. Format and write cash (e.g., "$150.00")
            if (currentCashText != null)
            {
                currentCashText.text = $"${currentCashValue:F2}";
            }
        }

        private System.Collections.IEnumerator PulseStatusLight(Color targetColor)
        {
            if (statusPulseLight == null) yield break;

            Color originalColor = statusPulseLight.color;
            statusPulseLight.color = targetColor;
            
            float duration = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                statusPulseLight.color = Color.Lerp(targetColor, originalColor, elapsed / duration);
                yield return null;
            }

            statusPulseLight.color = originalColor;
        }
    }
}
