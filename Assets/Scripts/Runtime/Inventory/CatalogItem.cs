using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;
using UnityEngine;

namespace Blocks.Gameplay.Inventory
{
    public class CatalogItem : PickableObject
    {
        public override GameObject OnPickup(Transform holdPosition)
        {
            // Call base to handle the physical parenting and held state
            var obj = base.OnPickup(holdPosition);

            return obj;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
        }
    }
}
