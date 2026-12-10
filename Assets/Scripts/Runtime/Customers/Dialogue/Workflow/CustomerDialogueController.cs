using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Workflow orchestrator that evaluates customer requests, verifies inventory stock
    /// per GDD Decision D18, builds dialogue options, and executes player response choices.
    /// </summary>
    public class CustomerDialogueController : MonoBehaviour, ICustomerDialogueService
    {
        [Header("Dialogue Configuration")]
        [SerializeField] private CustomerDialogueCatalog dialogueCatalog;

        public static CustomerDialogueController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (dialogueCatalog == null)
            {
                dialogueCatalog = ScriptableObject.CreateInstance<CustomerDialogueCatalog>();
            }
        }

        public bool CanFulfillStock(CustomerRequest request, out string missingItemName)
        {
            missingItemName = null;
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return true;

            switch (request.Type)
            {
                case RequestType.FrameSale:
                    if (!inv.HasStockOnShelf(request.FrameItemId))
                    {
                        missingItemName = CustomerDialogueFormatter.ResolveItemName(request.FrameItemId);
                        return false;
                    }
                    if (!inv.HasStockOnShelf(request.LensItemId))
                    {
                        missingItemName = CustomerDialogueFormatter.ResolveItemName(request.LensItemId);
                        return false;
                    }
                    return true;

                case RequestType.AccessoryPurchase:
                    if (!inv.HasStockOnShelf(request.AccessoryItemId))
                    {
                        missingItemName = CustomerDialogueFormatter.ResolveItemName(request.AccessoryItemId);
                        return false;
                    }
                    return true;

                default:
                    return true;
            }
        }

        public CustomerDialogueData BuildDialogueData(ICustomerController customer)
        {
            if (customer == null || !customer.HasRequest) return null;

            var request = customer.Request;
            var mood = customer is CustomerStateMachine sm && sm.Patience != null
                ? CustomerMoodEvaluator.Evaluate(sm.Patience.CurrentPatience, sm.Patience.MaxPatience)
                : CustomerMoodState.Content;

            string template = dialogueCatalog != null
                ? dialogueCatalog.GetDialogueTemplate(request.Type, mood, request.IsFashionFrame)
                : "Hello! How can you help me today?";

            var (formattedText, primaryKeyword) = CustomerDialogueFormatter.FormatRequestDialogue(template, request);

            var data = new CustomerDialogueData
            {
                SpeakerName = "Customer",
                FormattedDialogueText = formattedText,
                HighlightedKeyword = primaryKeyword,
                RequestType = request.Type,
                Mood = mood
            };

            BuildDialogueChoices(customer, request, data);
            return data;
        }

        private void BuildDialogueChoices(ICustomerController customer, CustomerRequest request, CustomerDialogueData data)
        {
            bool hasStock = CanFulfillStock(request, out string missingItemName);

            switch (request.Type)
            {
                case RequestType.SnellenTest:
                    data.Choices.Add(new DialogueChoice(
                        "[1] Right this way to the exam chair.",
                        DialogueActionType.DispatchToExam,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha1));

                    data.Choices.Add(new DialogueChoice(
                        "[2] Please wait a moment.",
                        DialogueActionType.Wait,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha2));
                    break;

                case RequestType.FrameSale:
                    if (request.IsFashionFrame)
                    {
                        // GDD D22: Fashion frame skips Snellen test
                        data.Choices.Add(new DialogueChoice(
                            hasStock ? "[1] I'll prepare those frames right away!" : "[1] [No Stock] Cannot fulfill",
                            DialogueActionType.AcceptCraftingOrder,
                            isEnabled: hasStock,
                            disabledTooltip: hasStock ? null : $"Out of stock: {missingItemName}",
                            shortcutKey: KeyCode.Alpha1));
                    }
                    else
                    {
                        // Prescription frame requires exam first
                        data.Choices.Add(new DialogueChoice(
                            hasStock ? "[1] Let's test your vision first. Follow me to the chair." : "[1] [No Stock] Cannot fulfill",
                            DialogueActionType.DispatchToExam,
                            isEnabled: hasStock,
                            disabledTooltip: hasStock ? null : $"Out of stock: {missingItemName}",
                            shortcutKey: KeyCode.Alpha1));
                    }

                    if (!hasStock)
                    {
                        // GDD D18: Out-of-stock polite dismiss with 0 XP penalty
                        data.Choices.Add(new DialogueChoice(
                            "[2] I'm sorry, we're currently sold out of that stock.",
                            DialogueActionType.DismissNoStock,
                            isEnabled: true,
                            shortcutKey: KeyCode.Alpha2));
                    }
                    else
                    {
                        data.Choices.Add(new DialogueChoice(
                            "[2] Please wait a moment while I check.",
                            DialogueActionType.Wait,
                            isEnabled: true,
                            shortcutKey: KeyCode.Alpha2));
                    }
                    break;

                case RequestType.RepairJob:
                    data.Choices.Add(new DialogueChoice(
                        "[1] Let me take a look at the workbench.",
                        DialogueActionType.DispatchToRepair,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha1));

                    data.Choices.Add(new DialogueChoice(
                        "[2] We cannot take repairs right now.",
                        DialogueActionType.DismissBusy,
                        isEnabled: true,
                        shortcutKey: KeyCode.Alpha2));
                    break;

                case RequestType.AccessoryPurchase:
                    data.Choices.Add(new DialogueChoice(
                        hasStock ? "[1] I'll grab that for you." : "[1] [No Stock] Sold out",
                        DialogueActionType.AcceptDirectSale,
                        isEnabled: hasStock,
                        disabledTooltip: hasStock ? null : $"Out of stock: {missingItemName}",
                        shortcutKey: KeyCode.Alpha1));

                    if (!hasStock)
                    {
                        data.Choices.Add(new DialogueChoice(
                            "[2] I'm sorry, we're out of stock.",
                            DialogueActionType.DismissNoStock,
                            isEnabled: true,
                            shortcutKey: KeyCode.Alpha2));
                    }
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
                        bool keepDesk = customer.Request.Type == RequestType.FrameSale;
                        smExam.DispatchHandler.DispatchToExamChair(keepDesk);
                    }
                    break;

                case DialogueActionType.DispatchToRepair:
                    if (customer is CustomerStateMachine smRepair && smRepair.DispatchHandler != null)
                    {
                        smRepair.DispatchHandler.DispatchToRepairBench();
                    }
                    break;

                case DialogueActionType.AcceptCraftingOrder:
                    // Fashion frame advances to waiting for glasses directly
                    if (customer is CustomerStateMachine smFashion)
                    {
                        smFashion.TransitionTo<WaitingForGlassesState>();
                    }
                    break;

                case DialogueActionType.AcceptDirectSale:
                    // Customer waits at desk for item placement in bowl
                    break;

                case DialogueActionType.DismissNoStock:
                    // GDD D18: Out-of-stock dismissal carries 0 XP penalty
                    if (customer is CustomerStateMachine smDismiss)
                    {
                        smDismiss.TransitionTo<ExitSatisfiedState>();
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

