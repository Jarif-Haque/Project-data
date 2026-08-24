using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    [DisallowMultipleComponent]
    public class InventoryBeltSync : MonoBehaviour
    {
        [Header("Tracking Anchors")]
        [Tooltip("Drag your XR Origin's Main Camera here.")]
        [SerializeField] private Transform vrCamera;

        [Header("Waist Offsets")]
        [SerializeField] private float verticalOffset = 0.5f;
        [SerializeField] private float smoothSpeed = 8.0f;

        [Header("Tool Filter")]
        [Tooltip("Tag that marks items allowed on the belt. Set this tag on your tools (Sponge, Hammer, Paint Roller, Decorator Tablet, Bug Spray). Anything WITHOUT this tag (trash, clutter, valuable, furniture, stains) is ejected immediately.")]
        [SerializeField] private string toolTag = "Tool";

        private XRSocketInteractor[] beltSockets;

        private void Awake()
        {
            beltSockets = GetComponentsInChildren<XRSocketInteractor>(true);
            foreach (var socket in beltSockets)
            {
                socket.selectEntered.AddListener(OnSocketSelected);
            }
        }

        private void OnDestroy()
        {
            if (beltSockets != null)
            {
                foreach (var socket in beltSockets)
                {
                    if (socket != null) socket.selectEntered.RemoveListener(OnSocketSelected);
                }
            }
        }

        // Reject anything that is NOT tagged as a tool, so trash / clutter / valuable /
        // furniture can never snap to (and stay on) the belt.
        private void OnSocketSelected(SelectEnterEventArgs args)
        {
            // 1. Get the item that just entered the socket.
            //    args.interactableObject is already an IXRSelectInteractable, which is
            //    exactly the type SelectExit needs (no mismatch with XRBaseInteractable).
            var interactable = args.interactableObject; // IXRSelectInteractable
            if (interactable == null) return;

            // 2. If it IS a tool, let it stay on the belt (tag lives on the Transform).
            if (interactable.transform.CompareTag(toolTag)) return;

            // 3. Not a tool -> force the socket to release it.
            //    Use the concrete socket's interaction manager, which exposes SelectExit().
            //    (EndManualInteraction() only works for manual grabs, which is why trash
            //     was staying stuck before.)
            var socket = args.interactorObject as XRSocketInteractor;
            if (socket == null) return;

            var manager = socket.interactionManager;
            if (manager != null)
            {
                manager.SelectExit(socket, interactable);
            }
        }

        private void LateUpdate()
        {
            if (vrCamera == null) return;

            Vector3 targetPosition = vrCamera.position - (Vector3.up * verticalOffset);
            Vector3 cameraEuler = vrCamera.eulerAngles;
            Quaternion targetRotation = Quaternion.Euler(0f, cameraEuler.y, 0f);

            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * smoothSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * smoothSpeed);
        }
    }
}
