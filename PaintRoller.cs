using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on your Paint Roller tool in Unity 6.
    /// It handles dipping into paint buckets to absorb colors, and manually tracks its own
    /// real-world speed in code so it works perfectly with kinematic held VR controllers.
    /// Works 100% on the standard DEFAULT layer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PaintRoller : MonoBehaviour
    {
        [Header("Paint Charge Configurations")]
        [Tooltip("How much paint the roller holds (in seconds of active rolling before going dry).")]
        [SerializeField] private float maxPaintCharge = 15f;

        [Tooltip("The visual cylinder mesh representing the sponge roller itself (will change color when dipped).")]
        [SerializeField] private Renderer rollerCylinderRenderer;

        [Header("Velocity Settings")]
        [Tooltip("Minimum physical movement speed required to paint the wall. Prevents static touch painting.")]
        [SerializeField] private float minimumPaintSpeed = 0.05f;

        private Color activeColor = Color.white;
        private float currentPaintCharge = 0f;
        private bool hasPaint = false;

        private Vector3 lastPosition;
        private float calculatedSpeed = 0f;
        private bool isFirstFrame = true;

        public Color ActiveColor => activeColor;
        public float CurrentSpeed => calculatedSpeed;
        public bool HasPaint => hasPaint;
        public float MinimumPaintSpeed => minimumPaintSpeed;

        private void Start()
        {
            lastPosition = transform.position;
            gameObject.tag = "Tools"; // Tag as tool for belt socket compatibility
            
            // Set the roller to be white/dry initially
            SetRollerColor(Color.white, false);
        }

        private void Update()
        {
            Vector3 currentPosition = transform.position;

            if (!isFirstFrame)
            {
                // Calculate manual velocity magnitude (immune to kinematic VR locks!)
                float distanceMoved = Vector3.Distance(currentPosition, lastPosition);
                calculatedSpeed = distanceMoved / Time.deltaTime;
            }

            lastPosition = currentPosition;
            isFirstFrame = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Detect if the roller is dipped into a PaintBucket
            PaintBucket bucket = other.GetComponentInParent<PaintBucket>() ?? other.GetComponentInChildren<PaintBucket>();
            if (bucket != null)
            {
                Debug.Log($"[PaintRoller] Dipped into bucket! Absorbing color: {bucket.BucketColor}");
                
                // Absorb the paint color and fill charge
                SetRollerColor(bucket.BucketColor, true);
                currentPaintCharge = maxPaintCharge;
                
                // Play dynamic controller haptic pulse to represent fluid resistance
                TriggerDippingHaptics();
            }
        }

        /// <summary>
        /// Consumes paint charge slowly while actively painting the wall.
        /// </summary>
        public void ConsumePaint(float amount)
        {
            if (!hasPaint) return;

            currentPaintCharge -= amount;
            if (currentPaintCharge <= 0f)
            {
                Debug.Log("[PaintRoller] Roller went dry! Dip into a paint bucket to reload color.");
                SetRollerColor(Color.white, false); // Return to dry white state
            }
        }

        private void SetRollerColor(Color color, bool active)
        {
            activeColor = color;
            hasPaint = active;

            if (rollerCylinderRenderer != null)
            {
                rollerCylinderRenderer.material.color = color;
            }
        }

        private void TriggerDippingHaptics()
        {
            var interactableItem = GetComponentInParent<BaseInteractableItem>() ?? GetComponentInChildren<BaseInteractableItem>();
            if (interactableItem != null)
            {
                // Deliver a wet, heavy rumble pulse
                interactableItem.SendHapticRumble(0.6f, 0.25f);
            }
        }

        private void OnDisable()
        {
            isFirstFrame = true;
            calculatedSpeed = 0f;
        }
    }
}
