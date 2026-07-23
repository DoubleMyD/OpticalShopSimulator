using UnityEngine;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;

namespace Blocks.Gameplay.Inventory
{
    public class DeliveryBox : PickableObject
    {
        public override GameObject OnPickup(Transform holdPosition)
        {
            // Call base to handle the physical parenting and held state
            var obj = base.OnPickup(holdPosition);

            // Open the UI specifically for selecting what to unpack from this box
            if (BoxInterfaceController.Instance != null)
            {
                BoxInterfaceController.Instance.OpenBoxInterface(this);
            }

            return obj;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            
            // Close UI if the box is dropped or destroyed
            if (BoxInterfaceController.Instance != null)
            {
                BoxInterfaceController.Instance.CloseBoxInterface();
            }
        }
    }
}
