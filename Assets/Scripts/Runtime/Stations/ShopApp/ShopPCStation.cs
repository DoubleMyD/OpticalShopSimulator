using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using UnityEngine;

namespace Blocks.Gameplay.Stations.ShopApp
{
    /// <summary>
    /// Interactable Office PC / Laptop station that toggles the clean Laptop Hub UI panel on/off.
    /// Extends InteractableStationComponent for auto-registration to StationQueryService and IInteractable.
    /// </summary>
    public class ShopPCStation : InteractableStationComponent
    {
        [Header("Laptop Hub Wiring")]
        [SerializeField] private LaptopHubViewAdapter _laptopHubView;

        public override string InteractionPromptText => UiStringKeys.PromptOpenLaptopHub;

        public void BindLaptopHub(LaptopHubViewAdapter laptopHub)
        {
            _laptopHubView = laptopHub;
        }

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            return base.OnCanBeFocused(interactor);
        }

        protected override bool OnCanInteract(GameObject interactor) => ResolveLaptopHub() != null;

        protected override void OnInteract(GameObject interactor)
        {
            var hub = ResolveLaptopHub();
            if (hub == null)
                return;

            hub.ToggleHub();
        }

        private LaptopHubViewAdapter ResolveLaptopHub()
        {
            if (_laptopHubView == null)
            {
                _laptopHubView = FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            }

            return _laptopHubView;
        }
    }
}
