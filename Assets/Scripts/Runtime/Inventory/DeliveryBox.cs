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

            BoxInterfaceController.Instance?.OpenBoxInterface(this);

            return obj;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            
            BoxInterfaceController.Instance?.CloseBoxInterface();
        }
    }
}
