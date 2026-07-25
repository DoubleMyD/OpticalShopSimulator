using Blocks.Gameplay.UI.Laptop;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.ShopApp
{
    /// <summary>Interactable PC that toggles the shop UI panel on/off.
    /// Extends StationComponent for auto-registration to StationRegistry and IInteractable implementation.
    /// Drag LaptopShopUIDocument from scene into _shopUIDocument field in Inspector.</summary>
    public class ShopPCStation : StationComponent
    {
        [SerializeField] private ShopAppController _shopAppController;  // Reference to LaptopShopUIDocument (populated in Inspector)

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            return base.OnCanBeFocused(interactor) && !_shopAppController.IsViewVisible;
        }

        protected override bool OnCanInteract(GameObject interactor) => true;  // Always available to interact — no phase gating needed for shop access

        protected override void OnInteract(GameObject interactor)
        {
            if (_shopAppController == null)
            {
                Debug.LogWarning("[ShopPCStation] _shopAppController is null. Drag LaptopShopUIDocument from scene into the Inspector.", this);
                return;
            }

            _shopAppController.ShowShop();
        }

    }
}