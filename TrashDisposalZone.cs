using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    [RequireComponent(typeof(Collider))]
    public class TrashDisposalZone : MonoBehaviour
    {
        [Header("Disposal Setup")]
        [SerializeField] private string trashTag = "Trash";
        [Tooltip("Optional. If left empty, the script will automatically generate a beautiful dust puff particle explosion dynamically!")]
        [SerializeField] private GameObject disposalParticlePrefab;
        [SerializeField] private AudioClip disposalSound;

        [Header("Magnetic Vacuum Settings")]
        [SerializeField] private bool enableMagneticSuck = true;
        [SerializeField] private float suckForce = 6f;

        [Header("Scoring Pipeline")]
        public UnityEvent<float> OnTrashDisposed;

        private AudioSource audioSource;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            audioSource = GetComponent<AudioSource>();

            if (audioSource == null && disposalSound != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1.0f; // Spatial Audio
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!enableMagneticSuck || !other.CompareTag(trashTag)) return;

            Rigidbody rb = other.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                Vector3 direction = (transform.position - other.transform.position).normalized;
                rb.AddForce(direction * suckForce * Time.deltaTime, ForceMode.Force);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(trashTag))
            {
                DisposeItem(other.gameObject);
            }
        }

        private void DisposeItem(GameObject trashItem)
        {
            float itemValue = 10f;

            ItemProperties properties = trashItem.GetComponent<ItemProperties>();
            if (properties != null)
            {
                itemValue = properties.CleanupValue;
            }

            TriggerHolderHaptics(trashItem);

            if (audioSource != null && disposalSound != null)
            {
                audioSource.PlayOneShot(disposalSound);
            }

            // TRIGGER VISUAL PARTICLES (Self-Generating Fail-Safe!)
            if (disposalParticlePrefab != null)
            {
                Instantiate(disposalParticlePrefab, trashItem.transform.position, Quaternion.identity);
            }
            else
            {
                // If you haven't created a particle prefab, the script automatically generates a beautiful dust explosion for you!
                CreateDynamicPuffEffect(trashItem.transform.position);
            }

            OnTrashDisposed?.Invoke(itemValue);

            // Track lifetime items cleaned (2.7 save profile).
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.RegisterItemCleaned();

            // Notify the room this trash belonged to (room-clean gating for 3.3 / 3.8 / 3.10)
            RoomVolume room = RoomVolume.FindContaining(trashItem.transform.position);
            room?.NotifyItemRemoved();

            Destroy(trashItem);
        }

        private void TriggerHolderHaptics(GameObject item)
        {
            var interactable = item.GetComponent<XRBaseInteractable>();
            if (interactable != null && interactable.isSelected)
            {
                foreach (var interactor in interactable.interactorsSelecting)
                {
                    if (interactor is XRBaseInputInteractor inputInteractor)
                    {
                        inputInteractor.xrController?.SendHapticImpulse(0.5f, 0.15f);
                    }
                }
            }
        }

        /// <summary>
        /// Generates a beautiful, optimized dust puff particle system dynamically at runtime.
        /// You do NOT need to create, configure, or assign any particle prefabs in the Unity Editor!
        /// </summary>
        private void CreateDynamicPuffEffect(Vector3 position)
        {
            GameObject puffGO = new GameObject("DynamicDisposalPuff");
            puffGO.transform.position = position;

            ParticleSystem ps = puffGO.AddComponent<ParticleSystem>();
            
            // 1. Configure Main Module
            var main = ps.main;
            main.duration = 1.0f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.playOnAwake = true;

            // 2. Configure Emission Module (Burst of 15 particles)
            var emission = ps.emission;
            emission.rateOverTime = 0;
            var burst = new ParticleSystem.Burst(0.0f, 15);
            emission.SetBursts(new ParticleSystem.Burst[] { burst });

            // 3. Configure Shape Module (Sphere)
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            // 4. Configure Size Over Lifetime (Shrinking)
            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0.0f, 1.0f);
            sizeCurve.AddKey(1.0f, 0.0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1.0f, sizeCurve);

            // 5. Configure Color Over Lifetime (Fade Out)
            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient colorGradient = new Gradient();
            colorGradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.6f, 0.55f, 0.5f), 0.0f), new GradientColorKey(new Color(0.6f, 0.55f, 0.5f), 1.0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.7f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colorGradient);

            // 6. Apply Default Standard Shader Material
            var renderer = puffGO.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));

            // Play & Clean up
            ps.Play();
            Destroy(puffGO, 1.1f);
        }
    }
}
