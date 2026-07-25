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

        private VisualElement _rootContainer;
        private VisualElement _shopContainer;
        private VisualElement _filterScrollView; // UXML defines as plain VisualElement, not ScrollView
        private Button _closeButton;

        // Events exposed to the Presenter/Controller
        public event Action<ShopAppController.ShopItemModel> OnBuyRequested;
        public event Action<ItemCategory> OnFilterRequested;
        public event Action OnCloseClicked;

        public VisualTreeAsset ItemCardUxml => _itemCardUxml;

        public bool IsVisible => !_rootContainer.ClassListContains(UIConstants.HiddenClass);

        private void Awake()
        {
            var root = _uiDocument.rootVisualElement;
            _rootContainer = root.Q<VisualElement>("rootContainer");
            _shopContainer = root.Q<VisualElement>("itemScrollView");
            _filterScrollView = root.Q<VisualElement>("filterScrollView"); // UXML defines plain VisualElement, not ScrollView
            _closeButton = root.Q<Button>("closeButton");

            _closeButton.clicked += CloseApp;
        }

        private void CloseApp()
        {
            OnCloseClicked?.Invoke();
        }

        public void SetVisible(bool isVisible)
        {
            if (isVisible)
            {
                _rootContainer.RemoveFromClassList(UIConstants.HiddenClass);
            }
            else
            {
                _rootContainer.AddToClassList(UIConstants.HiddenClass);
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

        public void RenderItems(List<ShopAppController.ShopItemModel> items, int currentRepLevel)
        {
            ClearShop();
            if (_shopContainer == null || _itemCardUxml == null) return;

            foreach (var item in items)
            {
                CreateItemCard(item, currentRepLevel);
            }
        }

        public void RenderFilters(HashSet<UnlockType> uniqueUnlocks, SItemCatalog catalog, ReputationManager repManager, ItemCategory? activeFilter)
        {
            if (_filterScrollView == null || catalog == null || _filterChipUxml == null) return;
            _filterScrollView.Clear();

            foreach (UnlockType unlock in uniqueUnlocks)
            {
                string label = CategoryToChipLabel(unlock);
                bool isUnlocked = repManager.IsUnlocked(unlock);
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
        private void CreateItemCard(ShopAppController.ShopItemModel item, int currentRepLevel)
        {
            ItemCardElement card = new ItemCardElement();
            card.BindTemplate(_itemCardUxml);                 // CloneTree creates UI sub-tree within this element
            _shopContainer.Add(card);                          // Add to DOM — BindTemplate's clone is now visible

            bool canAfford = EconomyManager.Instance != null && EconomyManager.Instance.WalletBalance >= item.BaseCost;
            card.SetData(item.DisplayName, (int)item.BaseCost, null, canAfford);

            switch (item.State)
            {
                case ShopAppController.AvailabilityState.Available:
                    if (canAfford) card.OnBuyClicked += () => OnBuyRequested?.Invoke(item);
                    break;

                case ShopAppController.AvailabilityState.Preview:
                    card.SetUnlockInfo($"unlocks at rep {currentRepLevel + 1}");
                    break;

                case ShopAppController.AvailabilityState.Locked:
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
    }
}