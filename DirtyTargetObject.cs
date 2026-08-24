using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script directly on your 2D and 3D dirty target objects (like mold splats, grease stains, or debris).
    /// It defines how much cash and progress this specific object awards, and holds its unique sound and particle FX.
    /// This updated version fully supports 2D colliders (BoxCollider2D) with zero errors!
    /// </summary>
    public class DirtyTargetObject : MonoBehaviour
    {
        [Header("Scoring & Rewards")]
        [Tooltip("Cash rewarded to the player when this specific object is cleaned.")]
        [SerializeField] private float cashReward = 15f;

        [Tooltip("Percentage progress added to the wristwatch (e.g., 0.05f = 5% progress).")]
        [SerializeField] private float progressIncrement = 0.05f;

        [Header("Custom Visual & Audio FX")]
        [Tooltip("Drag your custom 'ZapDissolve_FX' Prefab here. If left empty, it will auto-generate a fallback sparkle burst!")]
        [SerializeField] private GameObject dissolveParticlePrefab;

        [Tooltip("The unique sound clip played when this specific item is cleaned.")]
        [SerializeField] private AudioClip cleanSound;

        /// <summary>
        /// Called by the Sponge Ray Interactor when the user successfully shoots and cleans this object.
        /// Supports both 2D and 3D objects flawlessly.
        /// </summary>
        public void DissolveAndClean()
        {
            // 1. Play 3D Audio at the exact position
            if (cleanSound != null)
            {
                AudioSource.PlayClipAtPoint(cleanSound, transform.position, 1.0f);
            }

            // 2. Spawn Custom Particles (ZapDissolve_FX) at the object's position
            if (dissolveParticlePrefab != null)
            {
                Instantiate(dissolveParticlePrefab, transform.position, Quaternion.identity);
            }
            else
            {
                // Fallback auto-generated sparkles if no prefab is assigned in the inspector
                CreateFallbackDissolveVFX(transform.position);
            }

            // 3. Update the Smartwatch UI dynamically!
            //    Route cash through ProgressionManager so it's PERSISTED to the save file
            //    (ProgressionManager.AddCash updates the tablet AND saves). Fall back to the
            //    tablet directly if the manager is absent (never double-count).
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCash(cashReward);
            }
            else if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(cashReward);
            }

            if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.UpdateProgress(progressIncrement);
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Cleared {gameObject.name}!");
            }

            Debug.Log($"[DirtyTargetObject] successfully dissolved: '{gameObject.name}'.");

            // Notify the room this stain belonged to (room-clean gating for 3.3 / 3.8 / 3.10).
            // Stains are NOT parented to the room, so find the room by world position.
            RoomVolume room = RoomVolume.FindContaining(transform.position);
            room?.NotifyItemRemoved();

            // 4. Delete the dirty 2D/3D object from the scene
            Destroy(gameObject);
        }

        private void CreateFallbackDissolveVFX(Vector3 position)
        {
            GameObject particleGO = new GameObject("DynamicDissolveVFX");
            particleGO.transform.position = position;

            ParticleSystem ps = particleGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            var burst = new ParticleSystem.Burst(0.0f, 20);
            emission.SetBursts(new ParticleSystem.Burst[] { burst });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0.0f, 1.0f);
            sizeCurve.AddKey(1.0f, 0.0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1.0f, sizeCurve);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient colorGradient = new Gradient();
            colorGradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.0f, 1.0f, 0.8f), 0.0f), new GradientColorKey(new Color(0.0f, 1.0f, 0.5f), 1.0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colorGradient);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Sprites/Default"));
            }

            ps.Play();
            Destroy(particleGO, 0.95f);
        }
    }
}
﻿