using System;

namespace Blocks.Gameplay.Inventory
{
    [Serializable]
    public struct InventoryStack
    {
        public string ItemId;
        public int Quantity;

        public InventoryStack(string itemId, int quantity)
        {
            ItemId = itemId;
            Quantity = quantity;
        }
    }
}
