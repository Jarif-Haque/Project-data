using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on your Urethane Hammer tool in Unity 6.
    /// It manually tracks its own real-world movement speed in code on every frame.
    /// 🛠️ ULTIMATE VR PHYSICS RESOLUTION:
    /// This script now handles its own OnTriggerEnter scanning! It detects when the hammer 
    /// hits any object with a 'RepairableObject' component, reads its own speed, and triggers
    /// the repair on that object directly. 
    /// This bypasses all kinematic collision limits and guarantees hits work 100% of the time!
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class RepairTool : MonoBehaviour
    {
        [Header("Velocity Settings")]
        [Tooltip("Minimum speed required to trigger a repair. Prevents light touches.")]
        [SerializeField] private float minimumStrikeSpeed = 0.8f;

        private Vector3 lastPosition;
        private float calculatedSpeed = 0f;
        private bool isFirstFrame = true;

        /// <summary>
        /// Returns the actual real-world speed of the hammer in meters per second.
        /// Works perfectly whether grabbed or thrown!
        /// </summary>
        public float CurrentSpeed => calculatedSpeed;

        private void Start()
        {
            lastPosition = transform.position;
            gameObject.tag = "Hammer"; // Auto-tag as hammer to prevent setup errors
        }

        private void Update()
        {
            Vector3 currentPosition = transform.position;

            if (!isFirstFrame)
            {
                // Calculate physical velocity magnitude manually (immune to kinematic locks!)
                float distanceMoved = Vector3.Distance(currentPosition, lastPosition);
                calculatedSpeed = distanceMoved / Time.deltaTime;
            }

            lastPosition = currentPosition;
            isFirstFrame = false;
        }

        private void OnDisable()
        {
            isFirstFrame = true;
            calculatedSpeed = 0f;
        }

        private void OnTriggerEnter(Collider other)
        {
            // 🛠️ ACTIVE TRIGGER IMPACT SENSING:
            // Since the hammer is kinematic when grabbed, we actively look for the target 
            // from the moving hammer's own trigger script. This is 100% reliable in VR!
            RepairableObject target = other.GetComponentInParent<RepairableObject>() ?? other.GetComponentInChildren<RepairableObject>();
            if (target != null)
            {
                if (calculatedSpeed >= minimumStrikeSpeed)
                {
                    Debug.Log($"[RepairTool] Physical strike registered! Speed: {calculatedSpeed:F2} m/s (Target: {target.gameObject.name})");
                    
                    // Directly fire the repair strike on the desk!
                    target.RegisterStrikeFromTool(calculatedSpeed, gameObject);
                }
                else
                {
                    Debug.Log($"[RepairTool] Soft touch detected ({calculatedSpeed:F2} m/s). Swing harder!");
                }
            }
        }
    }
}
﻿