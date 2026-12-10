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
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            return dayCycle != null && dayCycle.IsNight;
        }

        /// <summary>
        /// Dynamic prompt text indicating whether the bed can currently be used for sleep.
        /// </summary>
        public override string InteractionPromptText
        {
            get
            {
                var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
                return dayCycle != null && dayCycle.IsNight
                    ? nightSleepPrompt
                    : dayRestrictedPrompt;
            }
        }

        /// <summary>
        /// Handles the sleep interaction: atomic save, advance to the next day's Morning,
        /// and the SleepSnore audio feedback.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null || !dayCycle.IsNight)
            {
                Debug.LogWarning("[OfficeBedStation] Player can only sleep during the Night Phase.", this);
                return;
            }

            GameCompositionRoot.Instance.AudioPort.PlayCue(SoundCueId.SleepSnore);

            var compRoot = GameCompositionRoot.Instance;
            var saveResult = compRoot.SaveGameUseCase.Execute("save_slot_01");
            if (!saveResult.IsSuccess)
            {
                Debug.LogWarning($"[OfficeBedStation] Save failed: {saveResult.Error}");
            }
            else
            {
                Debug.Log($"[OfficeBedStation] Atomic save succeeded (slot {saveResult.Value.SlotKey}, Day {saveResult.Value.InGameDay}).");
            }

            var advanceResult = compRoot.AdvanceDayUseCase.Execute();
            if (advanceResult.IsSuccess)
            {
                Debug.Log("[OfficeBedStation] Slept in bed -> Advanced to next Morning.");
                CompleteInteraction(true);
            }
            else
            {
                Debug.LogWarning($"[OfficeBedStation] Cannot advance day: {advanceResult.Error}");
            }
        }

        #endregion
    }
}
