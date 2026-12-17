using UnityEngine;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;

namespace Blocks.Gameplay.Inventory
{
    public class DeliveryBox : PickableObject
    {
        public string ContainedItemId { get; private set; }
        public int ContainedQuantity { get; private set; }

        public void AssignContents(string itemId, int quantity)
        {
            ContainedItemId = itemId;
            ContainedQuantity = Mathf.Max(0, quantity);
        }

        public override GameObject OnPickup(Transform holdPosition)
        {
            // Call base to handle the physical parenting and held state
            var obj = base.OnPickup(holdPosition);

            FindFirstObjectByType<BoxInterfaceController>()?.OpenBoxInterface(this);  // 12: singleton dead (wayfinder 12)

            return obj;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            FindFirstObjectByType<BoxInterfaceController>()?.CloseBoxInterface();  // 12: singleton dead (wayfinder 12)
        }
    }
}
