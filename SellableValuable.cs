using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using TMPro;

namespace HoarderHero.Core
{
    /// <summary>
    /// Put this on a VALUABLE item (jewelry, coin, watch).
    /// HOW TO SELL (like the Sponge's trigger action):
    ///   1. GRAB the valuable with your hand.
    ///   2. While holding it, PRESS THE INDEX TRIGGER.
    ///   3. You instantly earn the item's CleanupValue in cash (tablet + saved profile),
    ///      a cash sound + gold sparkle plays, and the item disappears.
    ///
    /// No throwing, no sell box. Just grab + trigger = sold.
    /// </summary>
    [RequireComponent(typeof(XRBaseInteractable))]
    public class SellableValuable : MonoBehaviour
    {
        [Header("Sell Feedback")]
        [SerializeField] private AudioClip sellSound;
        [Tooltip("Optional. World-space floating text (TextMeshPro) shown above the item while held.")]
        [SerializeField] private TMP_Text hintText;

        private XRBaseInteractable interactable;
        private AudioSource audioSource;

        private void Awake()
        {
            interactable = GetComponent<XRBaseInteractable>();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1.0f;
            }

            // Listen to the index-trigger "activate" event (same as the Sponge uses).
            interactable.activated.AddListener(OnActivate);
        }

        private void OnDestroy()
        {
            if (interactable != null) interactable.activated.RemoveListener(OnActivate);
        }

        private void Update()
        {
            // Show a small "press trigger to sell" hint while the item is being held.
            if (hintText != null && interactable != null)
                hintText.gameObject.SetActive(interactable.isSelected);
        }

        // Fires when the player presses the index trigger while holding this item.
        private void OnActivate(ActivateEventArgs args)
        {
            if (interactable == null || !interactable.isSelected) return;
            Sell(args.interactorObject);
        }

        private void Sell(IXRInteractor interactor)
        {
            float value = 10f;
            ItemProperties props = GetComponent<ItemProperties>();
            if (props != null) value = props.CleanupValue;

            // 1. Credit cash via ProgressionManager (updates tablet + saves). Fall back to tablet.
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCash(value);
            }
            else if (VRMenuTablet.Instance != null)
            {
                VRMenuTablet.Instance.AddCash(value);
            }

            // 2. Show a toast on the wrist tablet.
            if (VRMenuTablet.Instance != null)
                VRMenuTablet.Instance.SetActiveTaskInstruction($"Sold {gameObject.name} for ${value:F2}!");

            // 3. Sound + haptic + sparkle.
            if (audioSource != null && sellSound != null) audioSource.PlayOneShot(sellSound);
            SendHaptic(interactor);
            CreateGoldSparkle(transform.position);

            // 4. Remove the item.
            Destroy(gameObject);
        }

        private void SendHaptic(IXRInteractor interactor)
        {
            if (interactor is XRBaseInputInteractor inputInteractor)
                inputInteractor.xrController?.SendHapticImpulse(0.5f, 0.15f);
            else if (interactor is XRBaseControllerInteractor controllerInteractor)
                controllerInteractor.xrController?.SendHapticImpulse(0.5f, 0.15f);
        }

        private void CreateGoldSparkle(Vector3 position)
        {
            GameObject fx = new GameObject("GoldSparkle");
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
