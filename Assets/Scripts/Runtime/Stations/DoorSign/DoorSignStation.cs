using System.Collections;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace Blocks.Gameplay.Stations.DoorSign
{
    /// <summary>
    /// Physical door sign station located at the storefront entrance (GDD Decision D1 & Section 2).
    /// 
    /// ROLE IN MACRO GAME LOOP:
    /// In the Morning Phase, the shop remains closed and untimed while the player stocks displays,
    /// cleans graffiti, and prepares the store. When the player is ready, interacting with this
    /// sign flips it to "OPEN", triggering PhaseManager.TransitionToOpen() to begin store hours
    /// and activate customer traffic.
    /// </summary>
    public class DoorSignStation : InteractableStationComponent
    {
        [Header("Visual References")]
        [Tooltip("The pivot transform of the sign that physically rotates/flips.")]
        [SerializeField] private Transform signTransform;

        [Tooltip("Optional visual GameObject for the 'OPEN' face of the sign.")]
        [SerializeField] private GameObject openVisual;

        [Tooltip("Optional visual GameObject for the 'CLOSED' face of the sign.")]
        [SerializeField] private GameObject closedVisual;

        [Header("Rotation Settings")]
        [Tooltip("Local Euler rotation when the sign displays 'CLOSED' (Morning & Night).")]
        [SerializeField] private Vector3 closedRotation = Vector3.zero;

        [Tooltip("Local Euler rotation when the sign displays 'OPEN' (Open Shop Phase).")]
        [SerializeField] private Vector3 openRotation = new Vector3(0f, 180f, 0f);

        [Tooltip("Duration in seconds for the sign flipping animation.")]
        [SerializeField] private float flipDuration = 0.4f;

        [Header("Audio")]
        [Tooltip("Legacy SoundDef ref, unused since 06 rewired onto SoundCueId (DoorBellChime).")]
        [SerializeField] private SoundDef flipSoundDef;

        [Header("Custom Prompt Texts")]
        [SerializeField] private string morningPrompt = "Flip Sign to OPEN";
        [SerializeField] private string openStatusPrompt = "Shop is OPEN";
        [SerializeField] private string nightStatusPrompt = "Shop is CLOSED";

        private Coroutine m_flipCoroutine;

        #region Unity Lifecycle & Event Subscriptions

        private void OnEnable()
        {
            PhaseManager.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            PhaseManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void Start()
        {
            // Auto-sync visual state with whatever phase is active on startup
            if (PhaseManager.Instance != null)
            {
                ApplySignVisuals(PhaseManager.Instance.CurrentPhase == Phase.Open, instant: true);
            }
            else
            {
                ApplySignVisuals(false, instant: true);
            }
        }

        #endregion

        #region Phase Reaction

        /// <summary>
        /// Responds to global phase changes from PhaseManager to ensure sign orientation
        /// and active visuals stay perfectly in sync with the current store state.
        /// </summary>
        /// <param name="newPhase">The newly entered phase.</param>
        private void HandlePhaseChanged(Phase newPhase)
        {
            bool isOpen = newPhase == Phase.Open;
            ApplySignVisuals(isOpen, instant: false);
        }

        /// <summary>
        /// Updates the sign's rotation and visual elements.
        /// </summary>
        /// <param name="isOpen">True if the sign should display 'OPEN', false for 'CLOSED'.</param>
        /// <param name="instant">If true, snaps immediately without playing a smooth rotation coroutine.</param>
        private void ApplySignVisuals(bool isOpen, bool instant)
        {
            if (openVisual != null) openVisual.SetActive(isOpen);
            if (closedVisual != null) closedVisual.SetActive(!isOpen);

            if (signTransform != null)
            {
                Vector3 targetEuler = isOpen ? openRotation : closedRotation;
                Quaternion targetRot = Quaternion.Euler(targetEuler);

                if (instant)
                {
                    signTransform.localRotation = targetRot;
                }
                else
                {
                    if (m_flipCoroutine != null) StopCoroutine(m_flipCoroutine);
                    m_flipCoroutine = StartCoroutine(AnimateFlip(targetRot));
                }
            }
        }

        /// <summary>
        /// Smoothly rotates the sign transform towards the target orientation.
        /// </summary>
        private IEnumerator AnimateFlip(Quaternion targetRot)
        {
            Quaternion startRot = signTransform.localRotation;
            float elapsed = 0f;

            while (elapsed < flipDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / flipDuration);
                signTransform.localRotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            signTransform.localRotation = targetRot;
            m_flipCoroutine = null;
        }

        #endregion

        #region StationComponent & IInteractable Overrides

        /// <summary>
        /// The sign can be focused in any phase so the player receives contextual information (e.g. 'Shop is OPEN').
        /// </summary>
        protected override bool OnCanBeFocused(GameObject interactor) => true;

        /// <summary>
        /// Interaction is only allowed during the Morning phase to flip the sign to OPEN.
        /// During Open and Night phases, the sign acts as an informative placard.
        /// </summary>
        protected override bool OnCanInteract(GameObject interactor)
        {
            if (PhaseManager.Instance == null) return false;
            return PhaseManager.Instance.CurrentPhase == Phase.Morning;
        }

        /// <summary>
        /// Dynamic prompt text reflecting current operational capability.
        /// </summary>
        public override string InteractionPromptText
        {
            get
            {
                if (PhaseManager.Instance == null) return morningPrompt;

                return PhaseManager.Instance.CurrentPhase switch
                {
                    Phase.Morning => morningPrompt,
                    Phase.Open => openStatusPrompt,
                    Phase.Night => nightStatusPrompt,
                    _ => promptText
                };
            }
        }

        /// <summary>
        /// Executes the sign flip. Triggers sound effect and transitions PhaseManager into the Open Shop phase.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            if (PhaseManager.Instance == null || PhaseManager.Instance.CurrentPhase != Phase.Morning)
            {
                Debug.LogWarning("[DoorSignStation] Sign can only be flipped to OPEN during Morning phase.", this);
                return;
            }

            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.DoorBellChime);

            Debug.Log("[DoorSignStation] Player flipped door sign to OPEN! Transitioning to Open Shop phase.");
            PhaseManager.Instance.TransitionToOpen();
            CompleteInteraction(true);
        }

        #endregion
    }
}
