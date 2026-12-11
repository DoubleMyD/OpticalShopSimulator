using Blocks.Gameplay.Economy.Data;
using OpticalShop.Adapters.Composition;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.Laptop
{
    public class ShopAppView : MonoBehaviour
    {
        [SerializeField] private UIDocument _uiDocument;
        [SerializeField] private VisualTreeAsset _itemCardUxml;
        [SerializeField] private VisualTreeAsset _filterChipUxml; // Optional if chips use a separate template
        [SerializeField] private VisualTreeAsset _moneyDisplayUxml;

        private VisualElement _rootContainer;
        private VisualElement _shopContainer;
        private VisualElement _filterScrollView; // UXML defines as plain VisualElement, not ScrollView
        private VisualElement _economyContainer;
        private Button _closeButton;

        private Button _tabStockBtn;
        private Button _tabFurnitureBtn;

        private VisualElement _furnitureInspector;
        private Label _furnitureName;
        private Label _furnitureDesc;
        private Label _furnitureCost;
        private Label _furnitureRep;
        private Button _placeFurnitureBtn;
        private VisualElement _furniturePreviewContainer;

        // Events exposed to the Presenter/Controller
        public event Action<StockShopController.ShopItemModel> OnBuyRequested;
        public event Action<ItemCategory> OnFilterRequested;
        public event Action OnCloseClicked;
        
        public event Action OnTabStockClicked;
        public event Action OnTabFurnitureClicked;
        public event Action<SFurnitureItemDefinition> OnFurnitureCardClicked;
        public event Action<SFurnitureItemDefinition> OnFurniturePlaceRequested;
        
        private SFurnitureItemDefinition _currentInspectedFurniture;

        public VisualTreeAsset ItemCardUxml => _itemCardUxml;

        public bool IsVisible => !_rootContainer.ClassListContains(UIConstants.InvisibleClass);

        private void Awake()
        {
            var root = _uiDocument.rootVisualElement;
            _rootContainer = root.Q<VisualElement>("rootContainer");
            _shopContainer = root.Q<VisualElement>("itemScrollView");
            _filterScrollView = root.Q<VisualElement>("filterScrollView"); // UXML defines plain VisualElement, not ScrollView
            _economyContainer = root.Q<VisualElement>("economyContainer");
            _closeButton = root.Q<Button>("closeButton");

            _tabStockBtn = root.Q<Button>("tabStockBtn");
            _tabFurnitureBtn = root.Q<Button>("tabFurnitureBtn");
            
            _furnitureInspector = root.Q<VisualElement>("furnitureInspector");
            _furnitureName = root.Q<Label>("furnitureName");
            _furnitureDesc = root.Q<Label>("furnitureDesc");
            _furnitureCost = root.Q<Label>("furnitureCost");
            _furnitureRep = root.Q<Label>("furnitureRep");
            _placeFurnitureBtn = root.Q<Button>("placeFurnitureBtn");
            _furniturePreviewContainer = root.Q<VisualElement>("furniturePreviewContainer");

            _closeButton.clicked += CloseApp;
            
            if (_tabStockBtn != null) _tabStockBtn.clicked += () => OnTabStockClicked?.Invoke();
            if (_tabFurnitureBtn != null) _tabFurnitureBtn.clicked += () => OnTabFurnitureClicked?.Invoke();
            if (_placeFurnitureBtn != null) _placeFurnitureBtn.clicked += () => {
                if (_currentInspectedFurniture != null)
                    OnFurniturePlaceRequested?.Invoke(_currentInspectedFurniture);
            };
        }

        private void CloseApp()
        {
            OnCloseClicked?.Invoke();
        }

        public void SetVisible(bool isVisible)
        {
            if (isVisible)
            {
                _rootContainer.RemoveFromClassList(UIConstants.InvisibleClass);
            }
            else
            {
                _rootContainer.AddToClassList(UIConstants.InvisibleClass);
            }
        }

        public void ClearShop()
        {
            _shopContainer?.Clear();
        }

        public void ClearFilters()
        {
            _filterScrollView?.Clear();
        }

        public void RenderItems(List<StockShopController.ShopItemModel> items, int currentRepLevel)
        {
            ClearShop();
            if (_shopContainer == null || _itemCardUxml == null) return;

            foreach (var item in items)
            {
                CreateItemCard(item, currentRepLevel);
            }
        }

        public void RenderFurnitureItems(List<SFurnitureItemDefinition> items)
        {
            ClearShop();
            if (_shopContainer == null || _itemCardUxml == null) return;

            foreach (var item in items)
            {
                ItemCardElement card = new ItemCardElement();
                card.BindTemplate(_itemCardUxml);
                _shopContainer.Add(card);

                bool canAfford = (decimal)(GameCompositionRoot.Instance?.WalletRepository.GetWallet().Balance ?? 0m) >= (decimal)item.baseCost;  // 09: wallet read via repo (EconomyManager died)
                card.SetData(item.displayName, (int)item.baseCost, item.uiSprite, canAfford);

                card.OnBuyClicked += () => OnFurnitureCardClicked?.Invoke(item);
            }
        }

        public void RenderFilters(HashSet<UnlockType> uniqueUnlocks, SItemCatalog catalog, int currentRepLevel, ItemCategory? activeFilter)
        {
            if (_filterScrollView == null || catalog == null || _filterChipUxml == null) return;
            _filterScrollView.Clear();

            // 13: chip unlocked state = rep level >= requiredUnlock int (legacy requiredUnlock ints stay)
            foreach (UnlockType unlock in uniqueUnlocks)
            {
                string label = CategoryToChipLabel(unlock);
                bool isUnlocked = currentRepLevel >= (int)unlock;
                ItemCategory sampleCat = catalog.items.First(i => i.requiredUnlock == unlock).category;

                FilterChipElement chip = new FilterChipElement();  // New chip instance per iteration
                chip.BindTemplate(_filterChipUxml, label, sampleCat);  // Bind chip with correct template — not item card UXML
                chip.SetActive(isUnlocked);  // Active/unlocked chips get primary styling, preview chips stay greyed out

                chip.OnFilterClicked += (catId) => OnFilterRequested?.Invoke(catId);  // Bind click handler — triggers re-render with new active filter
                _filterScrollView.Add(chip);
            }
        }

        /// <summary>Creates a single card from UXML and binds it to this shop instance.
        /// ItemCardElement owns its own UI elements (icon, name, price, button). Controller only supplies data and the buy callback.</summary>
        private void CreateItemCard(StockShopController.ShopItemModel item, int currentRepLevel)
        {
            ItemCardElement card = new ItemCardElement();
            card.BindTemplate(_itemCardUxml);                 // CloneTree creates UI sub-tree within this element
            _shopContainer.Add(card);                          // Add to DOM — BindTemplate's clone is now visible

            bool canAfford = (decimal)(GameCompositionRoot.Instance?.WalletRepository.GetWallet().Balance ?? 0m) >= (decimal)item.BaseCost;  // 09: wallet read via repo (EconomyManager died)
            card.SetData(item.DisplayName, (int)item.BaseCost, null, canAfford);

            switch (item.State)
            {
                case StockShopController.AvailabilityState.Available:
                    if (canAfford) card.OnBuyClicked += () => OnBuyRequested?.Invoke(item);
                    break;

                case StockShopController.AvailabilityState.Preview:
                    card.SetUnlockInfo($"unlocks at rep {currentRepLevel + 1}");
                    break;

                case StockShopController.AvailabilityState.Locked:
                    card.style.display = DisplayStyle.None;
                    return;
            }
        }

        /// <summary>Map UnlockType to human-readable chip label using predefined category names.</summary>
        private string CategoryToChipLabel(UnlockType unlock)
        {
            return unlock switch
            {
                UnlockType.MetalFrames => "Metal Frames",
                UnlockType.PremiumAcetate => "Premium Acetate",
                UnlockType.BlueCutLenses => "Blue Cut Lenses",
                UnlockType.PhotochromicLenses => "Photochromic",
                _ => unlock.ToString(),
            };

        }

        public void ShowInventorySidebar()
        {
            if (_economyContainer == null || _furnitureInspector == null) return;
            
            _economyContainer.style.display = DisplayStyle.Flex;
            _furnitureInspector.style.display = DisplayStyle.None;
            
            if (_tabStockBtn != null)
            {
                _tabStockBtn.RemoveFromClassList("btn--secondary");
                _tabStockBtn.AddToClassList("btn--primary");
            }
            if (_tabFurnitureBtn != null)
            {
                _tabFurnitureBtn.RemoveFromClassList("btn--primary");
                _tabFurnitureBtn.AddToClassList("btn--secondary");
            }
        }

        public void ShowFurnitureInspector(SFurnitureItemDefinition item, bool canAfford)
        {
            if (_economyContainer == null || _furnitureInspector == null) return;
            
            _economyContainer.style.display = DisplayStyle.None;
            _furnitureInspector.style.display = DisplayStyle.Flex;
            
            if (_tabFurnitureBtn != null)
            {
                _tabFurnitureBtn.RemoveFromClassList("btn--secondary");
                _tabFurnitureBtn.AddToClassList("btn--primary");
            }
            if (_tabStockBtn != null)
            {
                _tabStockBtn.RemoveFromClassList("btn--primary");
                _tabStockBtn.AddToClassList("btn--secondary");
            }

            _currentInspectedFurniture = item;
            _furnitureName.text = item.displayName;
            _furnitureDesc.text = $"Placement: {item.placementConstraint}"; // Placeholder description
            _furnitureCost.text = $"${item.baseCost:F2}";
            _furnitureRep.text = ""; // Furniture doesn't have XP on it yet

            _placeFurnitureBtn.SetEnabled(canAfford);

            if (item.uiSprite != null)
            {
                _furniturePreviewContainer.style.backgroundImage = new StyleBackground(item.uiSprite);
            }
            else
            {
                _furniturePreviewContainer.style.backgroundImage = null;
            }
        }

        /// <summary>Renders the sidebar with current wallet balance and scrollable list of inventory items.</summary>
        public void RenderSidebar(float balance, List<StockShopController.InventoryDisplayRow> inventory)
        {
            if (_economyContainer == null) return;
            _economyContainer.Clear();

            // 1. Render Money Display Component
            if (_moneyDisplayUxml != null)
            {
                MoneyDisplayElement moneyDisp = new MoneyDisplayElement();
                moneyDisp.BindTemplate(_moneyDisplayUxml);
                moneyDisp.SetAmount(balance);
                _economyContainer.Add(moneyDisp);
            }

            // 2. Render Inventory Section Title
            Label titleLabel = new Label("INVENTORY");
            titleLabel.AddToClassList("label-heading");
            titleLabel.AddToClassList("inv-section-header");
            _economyContainer.Add(titleLabel);

            // 3. Render Scrollable Inventory List
            ScrollView scrollView = new ScrollView(ScrollViewMode.Vertical);
            scrollView.AddToClassList("inv-scroll");
            scrollView.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;

            if (inventory == null || inventory.Count == 0)
            {
                Label emptyLabel = new Label("No items in inventory.");
                emptyLabel.AddToClassList("label-caption");
                emptyLabel.AddToClassList("inv-empty");
                scrollView.Add(emptyLabel);
            }
            else
            {
                foreach (var row in inventory)
                {
                    VisualElement rowEl = new VisualElement();
                    rowEl.AddToClassList("inv-row");

                    Label nameLabel = new Label(row.DisplayName);
                    nameLabel.AddToClassList("inv-row__name");
                    rowEl.Add(nameLabel);

                    VisualElement badgesContainer = new VisualElement();
                    badgesContainer.AddToClassList("inv-row__counts");

                    if (row.InTransit > 0)
                    {
                        Label badge = new Label($"Transit: {row.InTransit}");
                        badge.AddToClassList("inv-badge");
                        badge.AddToClassList("inv-badge--transit");
                        badgesContainer.Add(badge);
                    }
                    if (row.Boxed > 0)
                    {
                        Label badge = new Label($"Boxed: {row.Boxed}");
                        badge.AddToClassList("inv-badge");
                        badge.AddToClassList("inv-badge--boxed");
                        badgesContainer.Add(badge);
                    }
                    if (row.OnShelf > 0)
                    {
                        Label badge = new Label($"Shelf: {row.OnShelf}");
                        badge.AddToClassList("inv-badge");
                        badge.AddToClassList("inv-badge--shelf");
                        badgesContainer.Add(badge);
                    }

                    rowEl.Add(badgesContainer);
                    scrollView.Add(rowEl);
                }
            }

            _economyContainer.Add(scrollView);
        }
    }
}