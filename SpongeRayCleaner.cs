using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    /// <summary>
    /// Attach this script to your Sponge object.
    /// Dynamically creates and configures its own LineRenderer in code.
    /// When held, it shoots a visual laser ray from the sponge.
    /// 🛠️ DUAL 3D/2D RAYCAST ENGINE:
    /// Automatically detects BOTH 3D colliders and 2D colliders (BoxCollider2D) seamlessly!
    /// Works 100% on the DEFAULT layer.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SpongeRayCleaner : MonoBehaviour
    {
        [Header("Raycast Configurations")]
        [Tooltip("The front transform tip of your sponge where the laser originates.")]
        [SerializeField] private Transform rayOrigin;

        [Tooltip("Maximum laser distance range (in meters).")]
        [SerializeField] private float maxRayDistance = 5f;

        [Header("Laser Line Visuals")]
        [SerializeField] private Color idleLaserColor = Color.cyan;
        [SerializeField] private Color matchingLaserColor = Color.green;
        [SerializeField] private float laserLineWidth = 0.015f;

        private LineRenderer lineRenderer;
        private XRBaseInteractable grabInteractable;
        private Collider[] myColliders;
        private Collider2D[] myColliders2D;

        private void Awake()
        {
            grabInteractable = GetComponent<XRBaseInteractable>();
            myColliders = GetComponentsInChildren<Collider>();
            myColliders2D = GetComponentsInChildren<Collider2D>();

            // 🛠️ AUTO-CREATE LINE RENDERER IN SCRIPT
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null)
            {
                lineRenderer = gameObject.AddComponent<LineRenderer>();
            }

            // If no custom origin tip is assigned, use the sponge center as the origin
            if (rayOrigin == null)
            {
                rayOrigin = transform;
            }

            // Configure Line Renderer properties
            lineRenderer.startWidth = laserLineWidth;
            lineRenderer.endWidth = laserLineWidth;
            lineRenderer.positionCount = 2;
            lineRenderer.useWorldSpace = true;
            
            // Auto-assign mobile-guaranteed shader
            lineRenderer.material = new Material(Shader.Find("Hidden/Internal-Colored"));
            
            lineRenderer.enabled = false; // Hidden by default until grabbed
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.activated.AddListener(OnSqueezeTrigger);
            }
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.activated.RemoveListener(OnSqueezeTrigger);
            }
        }

        private void Update()
        {
            // Only draw the laser if the player is actively holding the sponge!
            if (grabInteractable == null || !grabInteractable.isSelected)
            {
                lineRenderer.enabled = false;
                return;
            }

            // Always display the line when held
            lineRenderer.enabled = true;

            // Draw the visual laser line and check for Editor Mouse/Keyboard clicks
            DrawVisualLaser();
        }

        /// <summary>
        /// Draws the visual laser beam and supports mouse clicks/spacebar for fast Editor testing.
        /// </summary>
        private void DrawVisualLaser()
        {
            lineRenderer.SetPosition(0, rayOrigin.position);

            Vector3 direction = rayOrigin.forward;
            Ray ray = new Ray(rayOrigin.position, direction);

            // Set default idle laser color and endpoint
            lineRenderer.startColor = idleLaserColor;
            lineRenderer.endColor = idleLaserColor;
            lineRenderer.SetPosition(1, rayOrigin.position + (direction * maxRayDistance));

            // Temporarily disable the sponge's own physical colliders
            SetOwnCollidersEnabled(false);

            // 🛠️ DUAL RAYCAST SCANNING (3D first, 2D fallback)
            bool didHit3D = Physics.Raycast(ray, out RaycastHit hit3D, maxRayDistance);
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, maxRayDistance);

            // Re-enable our own colliders
            SetOwnCollidersEnabled(true);

            // CASE A: We hit a standard 3D collider on the wall
            if (didHit3D)
            {
                lineRenderer.SetPosition(1, hit3D.point);

                DirtyTargetObject dirtyObject = hit3D.collider.GetComponentInParent<DirtyTargetObject>() ?? hit3D.collider.GetComponentInChildren<DirtyTargetObject>();
                if (dirtyObject != null)
                {
                    lineRenderer.startColor = matchingLaserColor;
                    lineRenderer.endColor = matchingLaserColor;

                    if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
                    {
                        dirtyObject.DissolveAndClean();
                    }
                }
            }
            // CASE B: We hit a 2D BoxCollider2D on the wall!
            else if (hit2D.collider != null)
            {
                lineRenderer.SetPosition(1, new Vector3(hit2D.point.x, hit2D.point.y, hit2D.transform.position.z));

                DirtyTargetObject dirtyObject = hit2D.collider.GetComponentInParent<DirtyTargetObject>() ?? hit2D.collider.GetComponentInChildren<DirtyTargetObject>();
                if (dirtyObject != null)
                {
                    lineRenderer.startColor = matchingLaserColor;
                    lineRenderer.endColor = matchingLaserColor;

                    if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
                    {
                        dirtyObject.DissolveAndClean();
                    }
                }
            }
        }

        /// <summary>
        /// Fires automatically on the exact frame the player pulls their VR Index Trigger while grabbing the sponge!
        /// Supports both 3D and 2D target object interactions.
        /// </summary>
        private void OnSqueezeTrigger(ActivateEventArgs args)
        {
            Vector3 direction = rayOrigin.forward;
            Ray ray = new Ray(rayOrigin.position, direction);

            // Temporarily disable colliders
            SetOwnCollidersEnabled(false);

            bool didHit3D = Physics.Raycast(ray, out RaycastHit hit3D, maxRayDistance);
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, maxRayDistance);

            // Re-enable colliders
            SetOwnCollidersEnabled(true);

            if (didHit3D)
            {
                DirtyTargetObject dirtyObject = hit3D.collider.GetComponentInParent<DirtyTargetObject>() ?? hit3D.collider.GetComponentInChildren<DirtyTargetObject>();
                if (dirtyObject != null)
                {
                    TriggerControllerHaptic(args.interactorObject, 0.8f, 0.15f);
                    dirtyObject.DissolveAndClean();
                }
            }
            else if (hit2D.collider != null)
            {
                DirtyTargetObject dirtyObject = hit2D.collider.GetComponentInParent<DirtyTargetObject>() ?? hit2D.collider.GetComponentInChildren<DirtyTargetObject>();
                if (dirtyObject != null)
                {
                    TriggerControllerHaptic(args.interactorObject, 0.8f, 0.15f);
                    dirtyObject.DissolveAndClean();
                }
            }
        }

        private void SetOwnCollidersEnabled(bool isEnabled)
        {
            if (myColliders != null)
            {
                foreach (var col in myColliders) if (col != null) col.enabled = isEnabled;
            }
            if (myColliders2D != null)
            {
                foreach (var col in myColliders2D) if (col != null) col.enabled = isEnabled;
            }
        }

        private void TriggerControllerHaptic(IXRInteractor interactor, float amplitude, float duration)
        {
            if (interactor is XRBaseInputInteractor inputInteractor)
            {
                inputInteractor.xrController?.SendHapticImpulse(amplitude, duration);
            }
            else if (interactor is XRBaseControllerInteractor controllerInteractor)
            {
                controllerInteractor.xrController?.SendHapticImpulse(amplitude, duration);
            }
        }
    }
}
﻿