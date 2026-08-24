using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on your Paint Bucket objects in Unity 6.
    /// It defines what color of paint is inside the bucket, allowing the Paint Roller
    /// to physically dip into it and absorb the paint color!
    /// Works 100% on the standard DEFAULT layer.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PaintBucket : MonoBehaviour
    {
        [Header("Paint Configuration")]
        [Tooltip("The color of the paint inside this bucket.")]
        [SerializeField] private Color bucketColor = new Color(0f, 0.6f, 1f); // Default Cyan Blue

        [Header("Visual Feedback")]
        [Tooltip("Drag the child GameObject that represents the liquid paint surface here (it will auto-color on start!).")]
        [SerializeField] private Renderer paintLiquidRenderer;

        public Color BucketColor => bucketColor;

        private void Start()
        {
            // Configure collider to be a Trigger so the roller can physically slide inside to dip
            GetComponent<Collider>().isTrigger = true;

            // Apply the paint color to the liquid surface mesh automatically
            if (paintLiquidRenderer != null)
            {
                paintLiquidRenderer.material.color = bucketColor;
            }
        }
    }
}
