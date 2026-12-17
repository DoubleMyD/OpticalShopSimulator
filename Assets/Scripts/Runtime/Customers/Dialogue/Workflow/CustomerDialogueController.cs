using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Workflow orchestrator that evaluates customer requests, verifies combined on-hand inventory stock,
    /// builds English UiStringKeys dialogue options, and executes player response choices.
    /// </summary>
    public class CustomerDialogueController : MonoBehaviour
    {
        [Header("Dialogue Configuration")]
        [SerializeField] private CustomerDialogueCatalog dialogueCatalog;

        private void Awake()
        {
            if (dialogueCatalog == null)
            {
                dialogueCatalog = ScriptableObject.CreateInstance<CustomerDialogueCatalog>();
            }
        }

        public bool CanFulfillStock(CustomerRequest request, out string missingItemName)
        {
            missingItemName = null;
            var inv = GameCompositionRoot.Instance?.InventoryPort;
            if (inv == null) return true;

            if (request.Type == RequestType.FrameSale)
            {
                if (request.IsPendingFrontDeskOrder)
                    return true;

                if (inv.GetOnHandQuantity(request.FrameItemId) <= 0)
                {
                    missingItemName = CustomerDialogueFormatter.ResolveItemName(request.FrameItemId);
                    return false;
                }
                if (inv.GetOnHandQuantity(request.LensItemId) <= 0)
                {
                    missingItemName = CustomerDialogueFormatter.ResolveItemName(request.LensItemId);
                    return false;
                }
                return true;
            }

            return true;
        }

        public CustomerDialogueData BuildDialogueData(ICustomerController customer)
        {
            if (customer == null || !customer.HasRequest) return null;

            var request = customer.Request;
            var mood = customer is CustomerStateMachine sm && sm.Patience != null
                ? CustomerMoodEvaluator.Evaluate(sm.Patience.CurrentPatience, sm.Patience.MaxPatience)
                : CustomerMoodState.Content;

            var rng = GameCompositionRoot.Instance?.RandomProvider;
            string template = dialogueCatalog != null
                ? dialogueCatalog.GetDialogueTemplate(request.Type, mood, rng)
                : UiStringKeys.CustomerDialogueDefaultGreeting;

            var (formattedText, primaryKeyword) = CustomerDialogueFormatter.FormatRequestDialogue(template, request);

            var data = new CustomerDialogueData
            {
                SpeakerName = UiStringKeys.CustomerSpeakerDefault,
                FormattedDialogueText = formattedText,
                HighlightedKeyword = primaryKeyword,
                RequestType = request.Type,
                Mood = mood
            };

            BuildDialogueChoices(request, data);
            return data;
        }

        private void BuildDialogueChoices(CustomerRequest request, CustomerDialogueData data)
        {
            bool hasStock = CanFulfillStock(request, out string missingItemName);

            switch (request.Type)
            {
                case RequestType.FrameSale:
                    data.Choices.Add(new DialogueChoice(
                        hasStock ? UiStringKeys.CustomerChoiceDispatchExam : UiStringKeys.CustomerChoiceNoStockDisabled,
                        DialogueActionType.DispatchToExam,
                        isEnabled: hasStock,
                        disabledTooltip: hasStock ? null : string.Format(UiStringKeys.CustomerTooltipOutOfStockFormat, missingItemName),
                        shortcutKey: KeyCode.Alpha1));

                    if (!hasStock)
                    {
                        data.Choices.Add(new DialogueChoice(
                            UiStringKeys.CustomerChoiceDismissNoStock,
                            DialogueActionType.DismissNoStock,
                            isEnabled: true,
                            shortcutKey: KeyCode.Alpha2));
                    }
                    else
                    {
                        data.Choices.Add(new DialogueChoice(
                            UiStringKeys.CustomerChoiceWait,
                            DialogueActionType.Wait,
                            isEnabled: true,
                            shortcutKey: KeyCode.Alpha2));
                    }
                    break;

                case RequestType.RepairJob:
                    data.Choices.Add(new DialogueChoice(
                        UiStringKeys.CustomerChoiceDispatchRepair,
                        DialogueActionType.DispatchToRepair,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha1));

                    data.Choices.Add(new DialogueChoice(
                        UiStringKeys.CustomerChoiceDismissBusy,
                        DialogueActionType.DismissBusy,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha2));
                    break;
            }
        }

        public void ExecuteChoice(ICustomerController customer, DialogueActionType action)
        {
            if (customer == null) return;

            switch (action)
            {
                case DialogueActionType.DispatchToExam:
                    if (customer is CustomerStateMachine smExam && smExam.DispatchHandler != null)
                    {
                        smExam.DispatchHandler.DispatchToExamChair(keepDeskReserved: true);
                    }
                    break;

                case DialogueActionType.DispatchToRepair:
                    if (customer is CustomerStateMachine smRepair && smRepair.DispatchHandler != null)
                    {
                        smRepair.DispatchHandler.DispatchToRepairBench();
                    }
                    break;

                case DialogueActionType.DismissNoStock:
                    // GDD §6 & D9: Out-of-stock dismissal transitions to ExitNeutralState (0 XP)
                    if (customer is CustomerStateMachine smDismiss)
                    {
                        smDismiss.TransitionTo<ExitNeutralState>();
                    }
                    break;

                case DialogueActionType.DismissBusy:
                    if (customer is CustomerStateMachine smAngry)
                    {
                        smAngry.TransitionTo<ExitAngryState>();
                    }
                    break;

                case DialogueActionType.Wait:
                    break;
            }
        }
    }
}
