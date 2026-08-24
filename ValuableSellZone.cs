using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    /// <summary>
    /// A "SELL BOX" where the player drops VALUABLE items (jewelry, coins, watches) to turn
    /// them into cash. Works exactly like the TrashDisposalZone, but it only accepts items
    /// tagged "Valuable", pays the item's CleanupValue in cash, and does NOT count as trash
    /// removal (valuables are not part of a room's mess count).
    ///
    /// SETUP:
    ///  1. Create a box/desk object in your level, name it "SellBox".
    ///  2. Add a Collider (make sure "Is Trigger" is ON) sized to the opening.
    ///  3. Add this "ValuableSellZone" script.
    ///  4. (Optional) assign a sound + particle prefab.
    ///  5. Tag your valuable items with "Valuable" and set their CleanupValue in ItemProperties.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ValuableSellZone : MonoBehaviour
    {
        [Header("Sell Setup")]
        [Tooltip("Items with this tag are sold. Default = Valuable.")]
        [SerializeField] private string sellableTag = "Valuable";

        [Header("Audio FX")]
        [SerializeField] private AudioClip sellSound;

        [Header("VFX")]
        [Tooltip("Optional cash/coin particle prefab spawned on sale.")]
        [SerializeField] private GameObject sellParticlePrefab;

        [Header("Scoring Pipeline")]
        [Tooltip("Called with the cash amount earned. Wire this to VRMenuTablet.AddCash if you like.")]
        public UnityEvent<float> OnValuableSold;

        private AudioSource audioSource;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && sellSound != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1.0f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(sellableTag)) return;
            SellItem(other.gameObject);
        }

        private void SellItem(GameObject item)
        {
            float value = 10f;

            ItemProperties props = item.GetComponent<ItemProperties>();
            if (props != null)
            {
                value = props.CleanupValue;
            }

            // 1. Cash the player in. Use ProgressionManager (it updates the tablet AND persists
            //    to the save file). Only fall back to the tablet directly if the manager is absent
            //    (so cash is never added twice).
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCash(value);
            }
            else if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(value);
            }

            // 3. Sound + particles.
            if (audioSource != null && sellSound != null) audioSource.PlayOneShot(sellSound);
            if (sellParticlePrefab != null)
                Instantiate(sellParticlePrefab, item.transform.position, Quaternion.identity);
            else
                CreateCoinSparkle(item.transform.position);

            // 4. Fire the scoring event.
            OnValuableSold?.Invoke(value);

            // 5. Give a small haptic nudge to the hand holding it.
            TriggerHolderHaptics(item);

            // 6. Remove the item from the world.
            Destroy(item);
        }

        private void TriggerHolderHaptics(GameObject item)
        {
            var interactable = item.GetComponent<XRBaseInteractable>();
            if (interactable != null && interactable.isSelected)
            {
                foreach (var interactor in interactable.interactorsSelecting)
                {
                    if (interactor is XRBaseInputInteractor inputInteractor)
                        inputInteractor.xrController?.SendHapticImpulse(0.4f, 0.12f);
                }
            }
        }

        /// <summary>Runtime-generated golden sparkle burst so you don't have to make a particle prefab.</summary>
        private void CreateCoinSparkle(Vector3 position)
        {
            GameObject fx = new GameObject("ValuableSparkle");
            fx.transform.position = position;

            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = 0.7f;
            main.startSpeed = 2.5f;
            main.startSize = 0.1f;
            main.startColor = new Color(1f, 0.84f, 0.2f, 1f);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var renderer = fx.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));

            ps.Play();
            Destroy(fx, 1.0f);
        }
    }
}
