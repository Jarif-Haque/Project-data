using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    /// <summary>
    /// A belt socket that ONLY accepts objects tagged with a specific tool tag.
    /// Replace the plain "XRSocketInteractor" component on each belt socket child with
    /// this "ToolFilterSocket" component.
    ///
    /// Why this fixes the belt bug properly:
    ///   The plain XRSocketInteractor auto-grabs and shows a highlight/ghost for ANY object,
    ///   and it makes the grabbed object kinematic (which is why trash seemed to float with
    ///   weak gravity). Reacting AFTER the grab (the old InventoryBeltSync eject) was too late.
    ///   This socket PREVENTS the grab entirely for non-tools by overriding CanHover and
    ///   CanSelect, so non-tools never get the highlight, never float, and never stick.
    /// </summary>
    public class ToolFilterSocket : XRSocketInteractor
    {
        [Header("Tool Filter")]
        [Tooltip("Only objects with this tag may be placed on this belt socket. Tools = Sponge, Hammer, Paint Roller, Decorator Tablet, Bug Spray.")]
        [SerializeField] private string allowedTag = "Tool";

        // Only let the player HOVER (show highlight/ghost) objects that are tools.
        public override bool CanHover(IXRHoverInteractable interactable)
        {
            if (!base.CanHover(interactable)) return false;

            var baseInteractable = interactable as XRBaseInteractable;
            return baseInteractable != null && baseInteractable.CompareTag(allowedTag);
        }

        // Only let the socket SELECT (grab + snap) objects that are tools.
        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            if (!base.CanSelect(interactable)) return false;

            var baseInteractable = interactable as XRBaseInteractable;
            return baseInteractable != null && baseInteractable.CompareTag(allowedTag);
        }
    }
}
