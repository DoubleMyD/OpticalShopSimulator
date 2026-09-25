using System.Collections.Generic;
using Blocks.Gameplay.Economy.Data;
using Blocks.Gameplay.Placement.GridPlacement;
using UnityEngine;

namespace Blocks.Gameplay.UI.Laptop
{
    public class FurnitureShopController : MonoBehaviour
    {
        [SerializeField] private ShopAppView _view;
        [SerializeField] private List<SFurnitureItemDefinition> _furnitureItems = new();
        [SerializeField] private FurniturePlacementAddon _placementAddon;

        private void Start()
        {
            _view.OnFurnitureCardClicked += HandleFurnitureCardClicked;
            _view.OnFurniturePlaceRequested += HandleFurniturePlaceRequested;
        }

        private void OnDestroy()
        {
            _view.OnFurnitureCardClicked -= HandleFurnitureCardClicked;
            _view.OnFurniturePlaceRequested -= HandleFurniturePlaceRequested;
        }

        public void ShowShop()
        {
            _view.RenderFurnitureItems(_furnitureItems);
        }

        public void HideShop()
        {
            _view.ClearShop();
            _view.ClearFilters();
        }

        private void HandleFurnitureCardClicked(SFurnitureItemDefinition item)
        {
            bool canAfford = EconomyManager.Instance != null && EconomyManager.Instance.WalletBalance >= item.baseCost;
            _view.ShowFurnitureInspector(item, canAfford);
        }

        private void HandleFurniturePlaceRequested(SFurnitureItemDefinition item)
        {
            if (EconomyManager.Instance == null) return;
            if (EconomyManager.Instance.WalletBalance < item.baseCost) return;

            // Start Placement Mode
            if (_placementAddon != null)
            {
                _placementAddon.StartPlacement(item);
                
                // Close the laptop UI
                var nav = GetComponent<LaptopNavigationController>();
                if (nav != null)
                {
                    nav.CloseApp();
                }
            }
            else
            {
                Debug.LogError("FurniturePlacementAddon is not assigned in FurnitureShopController!");
            }
        }
    }
}
