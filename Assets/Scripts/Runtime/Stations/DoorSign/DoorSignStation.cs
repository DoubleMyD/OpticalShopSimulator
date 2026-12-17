using System.Collections;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

namespace Blocks.Gameplay.Stations.DoorSign
{
    /// <summary>
    /// Physical door sign station located at the storefront entrance (GDD Decision D1 & Section 2).
    /// 
    /// ROLE IN MACRO GAME LOOP:
    /// In the Morning Phase, the shop remains closed and untimed while the player stocks displays,
    /// cleans graffiti, and prepares the store. When the player is ready, interacting with this
    /// sign flips it to "OPEN", opening the shop (clean DayCycle aggregate via OpenShopUseCase)
    /// and activating customer traffic.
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

        [Header("Custom Prompt Texts")]
        [SerializeField] private string morningPrompt = UiStringKeys.PromptFlipSignOpen;
        [SerializeField] private string openStatusPrompt = UiStringKeys.PromptDoorSignOpenStatus;
        [SerializeField] private string nightStatusPrompt = UiStringKeys.PromptDoorSignNightStatus;

        private Coroutine m_flipCoroutine;
        private bool m_visualApplied;
        private DayCycleStateCache m_cachedDayCycleState;

        #region Unity Lifecycle & Event Subscriptions

        private void Start()
        {
            m_cachedDayCycleState = FindAnyObjectByType<DayCycleStateCache>();

            // Auto-sync visual state with whatever phase is active on startup
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            ApplySignVisuals(dayCycle != null && dayCycle.IsOpen, instant: true);
        }

        #endregion

        #region Phase Reaction

        /// <summary>
        /// Reads the clean day-cycle state (DayCycleStateCache or GameCompositionRoot) and syncs
        /// the sign orientation to it. ApplySignVisuals makes redundant calls no-ops.
        /// </summary>
        private void Update()
        {
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle != null)
            {
                ApplySignVisuals(dayCycle.IsOpen, instant: false);
                return;
            }

            if (m_cachedDayCycleState == null)
            {
                m_cachedDayCycleState = FindAnyObjectByType<DayCycleStateCache>();
            }

            if (m_cachedDayCycleState != null)
            {
                ApplySignVisuals(m_cachedDayCycleState.CurrentPhase == DayPhase.Open, instant: false);
            }
        }

        /// <summary>
        /// Updates the sign's rotation and visual elements.
        /// </summary>
        /// <param name="isOpen">True if the sign should display 'OPEN', false for 'CLOSED'.</param>
        /// <param name="instant">If true, snaps immediately without playing a smooth rotation coroutine.</param>
        private void ApplySignVisuals(bool isOpen, bool instant)
        {
            // No-op if already in the target state — lets Update() poll the cache freely.
            if (isOpen == m_visualApplied) return;
            m_visualApplied = isOpen;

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
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null || compRoot.IsPaused)
                return false;

            var dayCycle = compRoot.DayCycleRepository?.GetDayCycle();
            return dayCycle != null && dayCycle.IsMorning;
        }

        /// <summary>
        /// Dynamic prompt text reflecting current operational capability.
        /// </summary>
        public override string InteractionPromptText
        {
            get
            {
                var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
                if (dayCycle == null) return morningPrompt;

                return dayCycle.CurrentPhase switch
                {
                    DayPhase.Morning => morningPrompt,
                    DayPhase.Open => openStatusPrompt,
                    DayPhase.Night => nightStatusPrompt,
                    _ => promptText
                };
            }
        }

        /// <summary>
        /// Executes the sign flip. Triggers sound effect and transitions the clean
        /// DayCycle aggregate into the Open Shop phase via OpenShopUseCase.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null || !dayCycle.IsMorning)
            {
                Debug.LogWarning("[DoorSignStation] Sign can only be flipped to OPEN during Morning phase.", this);
                return;
            }

            // OpenShopUseCase plays DoorBellChime internally (same cue as legacy 06 rewire).
            var result = GameCompositionRoot.Instance.OpenShopUseCase.Execute();
            if (result.IsSuccess)
            {
                Debug.Log("[DoorSignStation] Player flipped door sign to OPEN! Shop is now open.");
                CompleteInteraction(true);
            }
            else
            {
                Debug.LogWarning($"[DoorSignStation] Cannot open shop: {result.Error}");
            }
        }

        #endregion
    }
}
