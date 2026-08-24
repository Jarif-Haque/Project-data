using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HoarderHero.Core
{
    /// <summary>
    /// A filtered XRSocketInteractor for the player's toolbelt.
    /// Overrides CanSelect / CanHover so it ONLY grabs interactables that carry a BeltTool component.
    /// This stops trash, clutter, and furniture from snapping onto the belt.
    ///
    /// To use: replace the XRSocketInteractor on each belt socket with this ToolSocket
    /// (keep the same socket settings), and put a BeltTool component on every tool prefab.
    /// </summary>
    public class ToolSocket : XRSocketInteractor
    {
        protected override bool CanHover(XRBaseInteractable interactable)
        {
            return base.CanHover(interactable) && interactable.GetComponent<BeltTool>() != null;
        }

        protected override bool CanSelect(XRBaseInteractable interactable)
        {
            return base.CanSelect(interactable) && interactable.GetComponent<BeltTool>() != null;
        }
    }
}
