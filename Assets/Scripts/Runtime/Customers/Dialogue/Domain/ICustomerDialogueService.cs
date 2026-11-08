namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Port interface defining the Customer Dialogue generation contract.
    /// </summary>
    public interface ICustomerDialogueService
    {
        CustomerDialogueData BuildDialogueData(ICustomerController customer);
        bool CanFulfillStock(CustomerRequest request, out string missingItemName);
    }
}

