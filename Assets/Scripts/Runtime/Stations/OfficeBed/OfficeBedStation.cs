using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace Blocks.Gameplay.Stations.OfficeBed
{
    /// <summary>
    /// Office bed station located in the backroom/office (GDD Section 2 & 12, Decision D7).
    /// 
    /// ROLE IN MACRO GAME LOOP:
    /// In the Night Phase, after completing exterior sabotage, inventory ordering, and pricing reviews,
    /// the player interacts with this bed to sleep. This triggers the daily auto-save and advances
    /// the simulation to the next day's Morning Phase (incrementing Day count and spawning morning deliveries).
    /// </summary>
    public class OfficeBedStation : InteractableStationComponent
    {
        [Header("Audio")]
        [Tooltip("Legacy SoundDef ref, unused since 06 rewired onto SoundCueId (SleepSnore).")]
        [SerializeField] private SoundDef sleepSoundDef;

        [Header("Custom Prompt Texts")]
        [SerializeField] private string nightSleepPrompt = "Sleep & Save (Advance to Next Day)";
        [SerializeField] private string dayRestrictedPrompt = "Can only sleep during Night Phase";

        #region StationComponent & IInteractable Overrides

        /// <summary>
        /// The bed can be focused during any phase so the player sees the contextual tooltip.
        /// </summary>
        protected override bool OnCanBeFocused(GameObject interactor) => true;

        /// <summary>
        /// Sleeping is only permitted during the Night Phase (GDD Section 2).
        /// </summary>
        protected override bool OnCanInteract(GameObject interactor)
        {
            if (PhaseManager.Instance == null) return false;
            return PhaseManager.Instance.CurrentPhase == Phase.Night;
        }

        /// <summary>
        /// Dynamic prompt text indicating whether the bed can currently be used for sleep.
        /// </summary>
        public override string InteractionPromptText
        {
            get
            {
                if (PhaseManager.Instance == null) return promptText;

                return PhaseManager.Instance.CurrentPhase == Phase.Night
                    ? nightSleepPrompt
                    : dayRestrictedPrompt;
            }
        }

        /// <summary>
        /// Handles the sleep interaction. Plays audio feedback, logs save state, and advances to the next day.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            if (PhaseManager.Instance == null || PhaseManager.Instance.CurrentPhase != Phase.Night)
            {
                Debug.LogWarning("[OfficeBedStation] Player can only sleep during the Night Phase.", this);
                return;
            }

            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.SleepSnore);

            Debug.Log("[OfficeBedStation] Player went to sleep. Triggering auto-save and advancing to next day Morning.");

            // Advance PhaseManager to next day (increments day index and starts Morning)
            PhaseManager.Instance.AdvanceToNextDay();
            CompleteInteraction(true);
        }

        #endregion
    }
}
