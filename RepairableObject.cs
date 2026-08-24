using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this script on any broken furniture or structures (broken chairs, loose drawers, cracked desks) in Unity 6.
    /// Handles the physical VR Repair Hammer mechanics: striking this object with your physical hammer 
    /// multiple times swaps the broken mesh with its healthy, repaired version, playing haptic and audio feedback!
    /// 🛠️ ULTIMATE VR PERFORMANCE REPAIR ENGINE:
    /// Fully passive target design. Let's the moving Hammer Tool run its own Trigger checks,
    /// guaranteeing 100% reliable held/grabbed swings and thrown hits on any Unity 6 project!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(AudioSource))]
    public class RepairableObject : MonoBehaviour
    {
        [Header("Repair Configurations")]
        [Tooltip("How many physical hammer strikes are required to repair this item.")]
        [SerializeField] private int hitsRequired = 3;

        [Header("Mesh Swapping")]
        [Tooltip("The gameobject holding the broken version of the mesh (visible on startup).")]
        [SerializeField] private GameObject brokenMeshGroup;

        [Tooltip("The gameobject holding the clean, fixed version of the mesh (hidden on startup).")]
        [SerializeField] private GameObject repairedMeshGroup;

        [Header("Audio & Visual Effects")]
        [Tooltip("The sound clip played on each successful hammer hit (wood clank/metallic strike).")]
        [SerializeField] private AudioClip hitSound;

        [Tooltip("The sound clip played once the item is 100% repaired (sparkle chime/achievement ding).")]
        [SerializeField] private AudioClip successRepairSound;

        [Tooltip("Optional. Spawns this particle effect at the hammer contact point upon each hit.")]
        [SerializeField] private GameObject hitSparkPrefab;

        [Tooltip("Optional. Spawns this particle effect when the object is fully repaired.")]
        [SerializeField] private GameObject successParticlePrefab;

        [Header("Progression Pipeline")]
        [SerializeField] private float cashReward = 30f;
        [SerializeField] private float progressIncrement = 0.08f;
        public UnityEvent OnObjectFullyRepaired;

        private int remainingHits;
        private bool isRepaired = false;
        private AudioSource audioSource;
        private float lastHitTime = 0f;
        private const float HIT_COOLDOWN = 0.4f; // Prevents accidental double-hits in a single swing

        private void Awake()
        {
            remainingHits = hitsRequired;
            audioSource = GetComponent<AudioSource>();

            // Configure standard spatial audio settings for realistic VR feedback
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f; // 3D Spatial Audio
            audioSource.maxDistance = 8f;

            // Enforce correct initial mesh visibility
            if (brokenMeshGroup != null) brokenMeshGroup.SetActive(true);
            if (repairedMeshGroup != null) repairedMeshGroup.SetActive(false);

            // Mark this collider as a Trigger so the moving hammer can intersect and register hits
            GetComponent<Collider>().isTrigger = true;
        }

        /// <summary>
        /// 🛠️ THE GOLDEN VR API:
        /// This public method is called directly by the Hammer's own active sensor script ('RepairTool.cs')
        /// on impact. Because the moving hammer runs the trigger, Unity's physics engine is forced
        /// to register the hit 100% of the time, whether held, swung, or thrown!
        /// </summary>
        public void RegisterStrikeFromTool(float swingSpeed, GameObject hammerObj)
        {
            if (isRepaired) return;

            // Prevent rapid double-registering
            if (Time.time - lastHitTime < HIT_COOLDOWN) return;
            lastHitTime = Time.time;

            // Register the strike!
            RegisterHammerStrike(hammerObj.transform.position, swingSpeed, hammerObj);
        }

        private void RegisterHammerStrike(Vector3 contactPoint, float force, GameObject hammerObj)
        {
            remainingHits--;
            Debug.Log($"[RepairableObject] Successful strike! '{gameObject.name}' hits remaining: {remainingHits}/{hitsRequired}");

            // 4. Play hit clank audio
            if (audioSource != null && hitSound != null)
            {
                // Scale volume slightly based on physical swing force
                float scaledVolume = Mathf.Clamp01(force / 4f);
                audioSource.PlayOneShot(hitSound, scaledVolume);
            }

            // 5. Spawn wood/sparks particles right at the physical hammer contact point
            if (hitSparkPrefab != null)
            {
                Instantiate(hitSparkPrefab, contactPoint, Quaternion.identity);
            }
            else
            {
                // Fallback built-in spark VFX
                CreateFallbackSparkVFX(contactPoint);
            }

            // 6. Deliver haptic vibration directly to the player's swinging hand holding this specific hammer
            TriggerHammerHaptics(hammerObj);

            // 7. Check if repair sequence is finished
            if (remainingHits <= 0)
            {
                CompleteRepairSequence();
            }
        }

        private void CompleteRepairSequence()
        {
            isRepaired = true;
            Debug.Log($"[RepairableObject] SUCCESS! '{gameObject.name}' has been 100% repaired.");

            // 1. Swap the meshes instantly
            if (brokenMeshGroup != null) brokenMeshGroup.SetActive(false);
            if (repairedMeshGroup != null) repairedMeshGroup.SetActive(true);

            // 2. Play success sound chime
            if (audioSource != null && successRepairSound != null)
            {
                audioSource.PlayOneShot(successRepairSound);
            }

            // 3. Spawn success particle burst
            if (successParticlePrefab != null)
            {
                Instantiate(successParticlePrefab, transform.position, Quaternion.identity);
            }
            else
            {
                // Fallback success visual
                CreateFallbackSuccessVFX(transform.position);
            }

            // 4. Update the Smartwatch UI dynamically!
            //    Route cash through ProgressionManager so it's PERSISTED to the save file.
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
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Repaired {gameObject.name}!");
            }

            // 5. Trigger progression events
            OnObjectFullyRepaired?.Invoke();
        }

        /// <summary>
        /// Highly optimized haptic feedback router. Reads the grabbing interactors from the colliding hammer 
        /// itself, delivering a physical hit rumble to the exact swinging hand with zero scene queries!
        /// </summary>
        private void TriggerHammerHaptics(GameObject hammerObj)
        {
            var interactableItem = hammerObj.GetComponentInParent<BaseInteractableItem>() ?? hammerObj.GetComponentInChildren<BaseInteractableItem>();
            if (interactableItem != null)
            {
                // Delivers a high-amplitude hit rumble directly to the swinging hand safely
                interactableItem.SendHapticRumble(0.9f, 0.15f);
            }
        }

        private void CreateFallbackSparkVFX(Vector3 position)
        {
            GameObject sparkGO = new GameObject("DynamicHitSpark");
            sparkGO.transform.position = position;

            ParticleSystem ps = sparkGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            var burst = new ParticleSystem.Burst(0.0f, 12);
            emission.SetBursts(new ParticleSystem.Burst[] { burst });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient colorGradient = new Gradient();
            colorGradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.6f, 0f), 0.0f), new GradientColorKey(new Color(1f, 0.3f, 0f), 1.0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colorGradient);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Sprites/Default"));
            }

            ps.Play();
            Destroy(sparkGO, 0.6f);
        }

        private void CreateFallbackSuccessVFX(Vector3 position)
        {
            GameObject successGO = new GameObject("DynamicSuccessVFX");
            successGO.transform.position = position;

            ParticleSystem ps = successGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.0f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            var burst = new ParticleSystem.Burst(0.0f, 25);
            emission.SetBursts(new ParticleSystem.Burst[] { burst });

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient colorGradient = new Gradient();
            colorGradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.9f, 0.2f), 0.0f), new GradientColorKey(new Color(1f, 0.5f, 0f), 1.0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colorGradient);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Sprites/Default"));
            }

            ps.Play();
            Destroy(successGO, 1.1f);
        }
    }
}
﻿