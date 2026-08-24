using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HoarderHero.Core
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(AudioSource))]
    public class BaseInteractableItem : XRGrabInteractable
    {
        [Header("Haptics Profile")]
        [Range(0f, 1f)] [SerializeField] private float grabHapticIntensity = 0.4f;
        [SerializeField] private float grabHapticDuration = 0.1f;
        [Range(0f, 1f)] [SerializeField] private float dropHapticIntensity = 0.15f;
        [SerializeField] private float dropHapticDuration = 0.08f;

        [Header("Dynamic Physics Audios")]
        [SerializeField] private AudioClip[] impactSounds;
        [SerializeField] private float minimumImpactSpeed = 1.2f;

        private AudioSource audioSource;
        private Rigidbody rb;

        protected override void Awake()
        {
            base.Awake();
            audioSource = GetComponent<AudioSource>();
            rb = GetComponent<Rigidbody>();

            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f; // Spatial Audio
            audioSource.maxDistance = 8f;
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;

            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            
            // Set default movement type to Instantaneous to stop shaking
            movementType = MovementType.Instantaneous;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            TriggerHapticFeedback(args.interactorObject, grabHapticIntensity, grabHapticDuration);
        }

        protected override void OnSelectExited(SelectExitEventArgs args) // FIX: Removed the extra "ed" to match XRI standard class name
        {
            base.OnSelectExited(args);
            TriggerHapticFeedback(args.interactorObject, dropHapticIntensity, dropHapticDuration);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude > minimumImpactSpeed)
            {
                PlayImpactSound(collision.relativeVelocity.magnitude);
            }
        }

        private void PlayImpactSound(float impactVelocity)
        {
            if (impactSounds == null || impactSounds.Length == 0) return;

            AudioClip clip = impactSounds[Random.Range(0, impactSounds.Length)];
            float scaledVolume = Mathf.Clamp01((impactVelocity - minimumImpactSpeed) / 4f);
            audioSource.PlayOneShot(clip, scaledVolume);
        }

        /// <summary>
        /// Public helper function to trigger haptic rumble to the holding controller anytime.
        /// This is 100% compile-safe and avoids putting XRI namespaces inside other gameplay scripts!
        /// </summary>
        public void SendHapticRumble(float amplitude, float duration)
        {
            if (isSelected)
            {
                foreach (var interactor in interactorsSelecting)
                {
                    TriggerHapticFeedback(interactor, amplitude, duration);
                }
            }
        }

        private void TriggerHapticFeedback(IXRInteractor interactor, float amplitude, float duration)
        {
            if (interactor is XRBaseInputInteractor inputInteractor)
            {
                var controller = inputInteractor.xrController;
                if (controller != null)
                {
                    controller.SendHapticImpulse(amplitude, duration);
                }
            }
            else if (interactor is XRBaseControllerInteractor controllerInteractor)
            {
                var controller = controllerInteractor.xrController;
                if (controller != null)
                {
                    controller.SendHapticImpulse(amplitude, duration);
                }
            }
        }
    }
}
