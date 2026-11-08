namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Available player response actions during a customer dialogue interaction.
    /// </summary>
    public enum DialogueActionType
    {
        DispatchToExam,      // Send customer to Snellen test chair
        DispatchToRepair,    // Send customer to Repair workbench
        AcceptCraftingOrder, // Confirm order & enter WaitingForGlassesState (Fashion frame or post-exam)
        AcceptDirectSale,    // Customer waits at desk bowl for accessory purchase
        DismissNoStock,      // Dismiss customer due to missing inventory (0 XP penalty per GDD D18)
        DismissBusy,         // Dismiss/cancel interaction
        Wait                 // Customer holds in place
    }
}

