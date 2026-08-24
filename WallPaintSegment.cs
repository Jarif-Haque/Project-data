using UnityEngine;
using UnityEngine.Events;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on your vertical wall panel segments (e.g., 1-meter wide wall cubes/panels).
    /// When the player rubs a color-loaded Paint Roller against this panel, it slowly transitions
    /// its material color to match the paint color in real-time, playing sounds and updating progress!
    /// Optimized for Unity 6, works 100% on the standard DEFAULT layer.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(AudioSource))]
    public class WallPaintSegment : MonoBehaviour
    {
        [Header("Painting Settings")]
        [Tooltip("How fast the paint applies to the wall segment (seconds of continuous rolling to complete).")]
        [SerializeField] private float paintRequiredTime = 3.0f;

        [Tooltip("The sound clip played upon successfully completing the paint segment.")]
        [SerializeField] private AudioClip paintCompleteSound;

        [Header("Progression Pipeline")]
        [SerializeField] private float cashReward = 40f;
        [SerializeField] private float progressIncrement = 0.08f;
        public UnityEvent OnSegmentFullyPainted;

        private Renderer segmentRenderer;
        private AudioSource audioSource;
        private bool isPainted = false;
        private float currentPaintProgress = 0f;
        private Color targetPaintColor = Color.white;
        private Color originalWallColor;

        private float lastSplatSoundTime = 0f;
        private const float SPLAT_COOLDOWN = 0.5f;

        private void Awake()
        {
            segmentRenderer = GetComponent<Renderer>();
            audioSource = GetComponent<AudioSource>();

            // Configure standard spatial audio settings for realistic VR feedback
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f; // 3D Spatial Audio
            audioSource.maxDistance = 8f;

            if (segmentRenderer != null)
            {
                // Save the original wall plaster color (e.g., standard grey/beige drywall color)
                originalWallColor = segmentRenderer.material.color;
            }

            // Force this collider to be a Trigger so the roller can slide over the surface smoothly
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (isPainted || segmentRenderer == null) return;

            // 1. Verify if the overlapping object has the 'PaintRoller' component
            PaintRoller roller = other.GetComponentInParent<PaintRoller>() ?? other.GetComponentInChildren<PaintRoller>();
            if (roller == null) return;

            // 2. Prevent painting if the roller has run dry of paint!
            if (!roller.HasPaint)
            {
                Debug.Log($"[WallPaintSegment] '{gameObject.name}' touched, but paint roller is dry! Dip into a paint bucket first.");
                return;
            }

            // 3. Prevent painting if the player is holding the roller static without rubbing (checks speed)
            float speed = roller.CurrentSpeed;
            if (speed < roller.MinimumPaintSpeed) return;

            // 4. Register active painting!
            targetPaintColor = roller.ActiveColor;
            currentPaintProgress += Time.deltaTime;

            // Consume paint charge on the roller
            roller.ConsumePaint(Time.deltaTime);

            // 5. Lerp the wall color in real-time towards the target paint color
            float blendRatio = Mathf.Clamp01(currentPaintProgress / paintRequiredTime);
            segmentRenderer.material.color = Color.Lerp(originalWallColor, targetPaintColor, blendRatio);

            // Play random squishy wet paint splat sounds while actively rolling (with cooldown)
            if (Time.time - lastSplatSoundTime > SPLAT_COOLDOWN)
            {
                lastSplatSoundTime = Time.time;
                // Soft haptic pulse representing wet foam texture
                TriggerSwingingHaptics(roller.gameObject);
            }

            // 6. Check if the segment is fully saturated/completed!
            if (blendRatio >= 0.95f)
            {
                CompletePaintSegment();
            }
        }

        private void CompletePaintSegment()
        {
            isPainted = true;
            Debug.Log($"[WallPaintSegment] SUCCESS! '{gameObject.name}' has been 100% painted.");

            // Force snap the final color to be perfectly crisp
            segmentRenderer.material.color = targetPaintColor;

            // 1. Play success sound chime
            if (audioSource != null && paintCompleteSound != null)
            {
                audioSource.PlayOneShot(paintCompleteSound);
            }

            // 2. Update the Smartwatch UI dynamically!
            if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(cashReward);
                VRMenuTablet.Instance.UpdateProgress(progressIncrement);
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Painted {gameObject.name}!");
            }

            // 3. Trigger progression events
            OnSegmentFullyPainted?.Invoke();

            // Disable trigger zone
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        private void TriggerSwingingHaptics(GameObject rollerObj)
        {
            var interactableItem = rollerObj.GetComponentInParent<BaseInteractableItem>() ?? rollerObj.GetComponentInChildren<BaseInteractableItem>();
            if (interactableItem != null)
            {
                // Soft continuous rumble matching the rolling action
                interactableItem.SendHapticRumble(0.2f, 0.1f);
            }
        }
    }
}
﻿