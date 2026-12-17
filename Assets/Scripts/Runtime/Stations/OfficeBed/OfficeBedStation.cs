using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Domain.Common;
using UnityEngine;

namespace Blocks.Gameplay.Stations.OfficeBed
{
    /// <summary>
    /// Office bed station located in the backroom/office (GDD Section 2 &amp; 12, Decision D7/D15).
    /// 
    /// ROLE IN MACRO GAME LOOP:
    /// In the Night Phase, after completing exterior sabotage, inventory ordering, and pricing reviews,
    /// the player interacts with this bed to sleep. Executes the full Night-to-Morning sequence:
    /// safety sweep -&gt; rival resolution -&gt; advance day / morning refill -&gt; atomic save.
    /// </summary>
    public class OfficeBedStation : InteractableStationComponent
    {
        [Header("Custom Prompt Texts")]
        [SerializeField] private string nightSleepPrompt = UiStringKeys.PromptSleepInBed;
        [SerializeField] private string dayRestrictedPrompt = UiStringKeys.PromptBedNightOnly;

        public Result<SleepAndAdvanceDayResult> LastSleepResult { get; private set; }

        #region StationComponent & IInteractable Overrides

        /// <summary>
        /// The bed can be focused during any phase so the player sees the contextual tooltip.
        /// </summary>
        protected override bool OnCanBeFocused(GameObject interactor) => true;

        /// <summary>
        /// Sleeping is only permitted during the Night Phase while unpaused (GDD Section 2).
        /// </summary>
        protected override bool OnCanInteract(GameObject interactor)
        {
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null || compRoot.IsPaused)
                return false;

            var dayCycle = compRoot.DayCycleRepository?.GetDayCycle();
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
        /// Handles the sleep interaction via SleepAndAdvanceDayUseCase:
        /// safety/box sweep -&gt; overnight rival resolution -&gt; advance day &amp; morning refill -&gt; atomic save.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            var compRoot = GameCompositionRoot.Instance;
            var dayCycle = compRoot?.DayCycleRepository?.GetDayCycle();
            if (compRoot == null || dayCycle == null || !dayCycle.IsNight || compRoot.IsPaused)
            {
                Debug.LogWarning("[OfficeBedStation] Player can only sleep during the Night Phase.", this);
                return;
            }

            LastSleepResult = compRoot.SleepInOfficeBed("save_slot_01");
            if (LastSleepResult.IsSuccess)
            {
                var value = LastSleepResult.Value;
                Debug.Log($"[OfficeBedStation] Slept in bed -> Advanced Day {value.CompletedDay} -> Day {value.NewDay} ({value.NewPhase}); saved atomically to '{value.SaveMetadata.SlotKey}'.");
                CompleteInteraction(true);
            }
            else
            {
                Debug.LogWarning($"[OfficeBedStation] Sleep & Save failed: {LastSleepResult.Error}");
            }
        }

        #endregion
    }
}
