using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.UI.Laptop
{
    public class LaptopNavigationController : MonoBehaviour
    {
        [SerializeField] private ShopAppView _view;
        [SerializeField] private StockShopController _stockController;
        [SerializeField] private FurnitureShopController _furnitureController;

        [Header("Input Map Switching")]
        [SerializeField] private GameEvent onSwitchToPlayerInputMap;
        [SerializeField] private GameEvent onSwitchToUIInputMap;

        public bool IsAppVisible { get; private set; }

        private enum ActiveTab { Stock, Furniture }
        private ActiveTab _currentTab = ActiveTab.Stock;

        private void Start()
        {
            if (_view == null) return;
            
            _view.OnTabStockClicked += () => SwitchTab(ActiveTab.Stock);
            _view.OnTabFurnitureClicked += () => SwitchTab(ActiveTab.Furniture);
            _view.OnCloseClicked += CloseApp;

            _view.SetVisible(false);
        }

        private void OnDestroy()
        {
            if (_view == null) return;
            
            _view.OnTabStockClicked -= () => SwitchTab(ActiveTab.Stock);
            _view.OnTabFurnitureClicked -= () => SwitchTab(ActiveTab.Furniture);
            _view.OnCloseClicked -= CloseApp;
        }

        [ContextMenu("Open App")]
        public void OpenApp()
        {
            IsAppVisible = true;
            _view.SetVisible(true);
            if (onSwitchToUIInputMap != null) onSwitchToUIInputMap.Raise();
            SwitchTab(_currentTab);
        }

        [ContextMenu("Close App")]
        public void CloseApp()
        {
            IsAppVisible = false;
            _view.SetVisible(false);
            if (_stockController != null) _stockController.HideShop();
            if (_furnitureController != null) _furnitureController.HideShop();
            if (onSwitchToPlayerInputMap != null) onSwitchToPlayerInputMap.Raise();
        }

        private void SwitchTab(ActiveTab tab)
        {
            _currentTab = tab;
            if (tab == ActiveTab.Stock)
            {
                if (_furnitureController != null) _furnitureController.HideShop();
                if (_stockController != null) _stockController.ShowShop();
            }
            else
            {
                if (_stockController != null) _stockController.HideShop();
                if (_furnitureController != null) _furnitureController.ShowShop();
            }
        }
    }
}
