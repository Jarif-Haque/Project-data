using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Placed on items that BELONG on the player's toolbelt (Sponge, Hammer, Paint Roller,
    /// Paint Bucket, Bug Spray, Decorator Tablet, etc.).
    /// ToolSocket only accepts interactables that have this component, so trash / clutter /
    /// furniture can never snap to the belt.
    /// </summary>
    public class BeltTool : MonoBehaviour
    {
        public enum ToolType { Sponge, Hammer, PaintRoller, PaintBucket, BugSpray, Tablet, Other }
        public ToolType toolType = ToolType.Other;
    }
}
