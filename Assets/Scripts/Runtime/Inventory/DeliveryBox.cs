using UnityEngine;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;

namespace Blocks.Gameplay.Inventory
{
    public class DeliveryBox : PickableObject
    {
        public string ContainedItemId { get; private set; }
        public int ContainedQuantity { get; private set; }
        public bool IsCutterHeadBox { get; private set; }
        public bool IsTrackedInInventoryBoxedPool { get; private set; }
        public bool IsEmpty => ContainedQuantity <= 0 || string.IsNullOrEmpty(ContainedItemId);

        public void AssignContents(
            string itemId,
            int quantity,
            bool isCutterHeadBox = false,
            bool isTrackedInInventoryBoxedPool = false)
        {
            ContainedItemId = itemId;
            ContainedQuantity = Mathf.Max(0, quantity);
            IsCutterHeadBox = isCutterHeadBox;
            IsTrackedInInventoryBoxedPool = isTrackedInInventoryBoxedPool;
        }

        public bool TryConsumeUnit(int count = 1)
        {
            if (count <= 0 || ContainedQuantity < count)
                return false;

            ContainedQuantity -= count;
            return true;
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
