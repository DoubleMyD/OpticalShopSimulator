using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.BoxInterface
{
    [RequireComponent(typeof(UIDocument))]
    public class BoxInterfaceController : MonoBehaviour
    {
        public string SelectedItemId { get; private set; }

        private DeliveryBox _activeBox;
        private UIDocument _uiDocument;
        private VisualElement _overlayRoot;
        private VisualElement _thumbFrame;
        private Image _itemIcon;
        private Label _titleLabel;
        private Label _itemLabel;
        private Label _hintLabel;
        private UiItemIconResolver _iconResolverOverride;

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            _iconResolverOverride = iconResolver;
        }

        private bool HasTypedActiveBox =>
            _activeBox != null && !string.IsNullOrEmpty(_activeBox.ContainedItemId);

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            BindHudElements();
            SetHudVisible(false);
        }

        public void OpenBoxInterface(DeliveryBox box)
        {
            _activeBox = box;
            BindHudElements();
            SetHudVisible(true);
            RefreshUI();
        }

        public void CloseBoxInterface()
        {
            _activeBox = null;
            SelectedItemId = null;
            ClearItemPreviewIcon();
            SetHudVisible(false);
        }

        public void RefreshUI()
        {
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return;

            if (HasTypedActiveBox)
            {
                int remaining = GetActiveTypedBoxRemaining(inv);
                SelectedItemId = remaining > 0 ? _activeBox.ContainedItemId : null;
            }
            else
            {
                // Fallback for manually instantiated untyped test boxes.
                var boxedItems = inv.GetBoxedItems();
                SelectedItemId = boxedItems.Count > 0 ? boxedItems[0].ItemId : null;
            }

            UpdateHudVisuals(inv);
        }

        public void ConsumeSelectedItem(bool toImpulseRack = false)
        {
            if (string.IsNullOrEmpty(SelectedItemId)) return;

            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return;

            bool stocked = toImpulseRack
                ? inv.TryStockImpulseRack(SelectedItemId, 1, consumeFromBoxed: true)
                : inv.TryStockShelf(SelectedItemId);

            if (!stocked) return;

            if (HasTypedActiveBox)
            {
                _activeBox.TryConsumeUnit(1);
            }

            RefreshUI();

            bool isBoxDepleted = HasTypedActiveBox
                ? GetActiveTypedBoxRemaining(inv) <= 0
                : string.IsNullOrEmpty(SelectedItemId);

            if (isBoxDepleted)
            {
                var pickupAddon = FindAnyObjectByType<PickupAddon>();
                if (pickupAddon != null && _activeBox != null &&
                    pickupAddon.HeldItem == _activeBox as IPickableItem)
                {
                    pickupAddon.OnItemUsedSuccessfully();
                    Destroy(_activeBox.gameObject);
                }
                CloseBoxInterface();
            }
        }

        private int GetActiveTypedBoxRemaining(InventoryService inv)
        {
            if (!HasTypedActiveBox || inv == null)
                return 0;

            if (_activeBox.IsTrackedInInventoryBoxedPool)
                return Mathf.Min(_activeBox.ContainedQuantity, inv.GetBoxedQuantity(_activeBox.ContainedItemId));

            return _activeBox.ContainedQuantity;
        }

        private void BindHudElements()
        {
            if (_uiDocument == null)
                _uiDocument = GetComponent<UIDocument>();

            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            BindVisualTree(root);
        }

        public void BindVisualTree(VisualElement root)
        {
            if (root == null) return;

            root.pickingMode = PickingMode.Ignore;
            _overlayRoot = root.Q<VisualElement>("delivery-box-hud-overlay");
            _thumbFrame = root.Q<VisualElement>("delivery-box-thumb-frame");
            _itemIcon = root.Q<Image>("delivery-box-item-icon");
            _titleLabel = root.Q<Label>("delivery-box-title-label");
            _itemLabel = root.Q<Label>("delivery-box-item-label");
            _hintLabel = root.Q<Label>("delivery-box-hint-label");

            if (_titleLabel != null)
            {
                _titleLabel.text = UiStringKeys.DeliveryBoxTitle;
            }
        }

        private void SetHudVisible(bool visible)
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.EnableInClassList(UIConstants.HiddenClass, !visible);
                return;
            }

            if (_uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                _uiDocument.rootVisualElement.EnableInClassList(UIConstants.HiddenClass, !visible);
            }
        }

        private void UpdateHudVisuals(InventoryService inv)
        {
            if (string.IsNullOrEmpty(SelectedItemId) || inv == null)
            {
                RenderBoxDisplay(null, null, 0);
                return;
            }

            string displayName = SelectedItemId;
            var catalog = GameCompositionRoot.Instance?.CatalogProvider;
            if (catalog != null && catalog.TryGetItem(SelectedItemId, out var product) && product != null)
            {
                displayName = product.DisplayName;
            }

            int qty = HasTypedActiveBox
                ? GetActiveTypedBoxRemaining(inv)
                : inv.GetBoxedQuantity(SelectedItemId);

            RenderBoxDisplay(SelectedItemId, displayName, qty);
        }

        public void RenderBoxDisplay(string itemId, string displayName, int quantity)
        {
            if (_titleLabel != null)
            {
                _titleLabel.text = UiStringKeys.DeliveryBoxTitle;
            }

            bool hasItem = !string.IsNullOrEmpty(itemId) && quantity > 0;
            if (!hasItem)
            {
                ClearItemPreviewIcon();
                if (_itemLabel != null)
                    _itemLabel.text = UiStringKeys.DeliveryBoxEmpty;
                if (_hintLabel != null)
                    _hintLabel.text = UiStringKeys.DeliveryBoxHintDropOnly;
                return;
            }

            var resolver = _iconResolverOverride ?? GameCompositionRoot.Instance?.ItemIconResolver;
            Sprite resolvedSprite = resolver?.Resolve(itemId);
            if (_itemIcon != null)
            {
                _itemIcon.sprite = resolvedSprite;
            }
            if (_thumbFrame != null)
            {
                _thumbFrame.EnableInClassList(UIConstants.HiddenClass, resolvedSprite == null);
            }

            string safeName = string.IsNullOrEmpty(displayName) ? itemId : displayName;
            if (_itemLabel != null)
                _itemLabel.text = string.Format(UiStringKeys.DeliveryBoxItemFormat, safeName, quantity);
            if (_hintLabel != null)
                _hintLabel.text = UiStringKeys.DeliveryBoxHintPlaceAndDrop;
        }

        private void ClearItemPreviewIcon()
        {
            if (_itemIcon != null)
                _itemIcon.sprite = null;
            _thumbFrame?.AddToClassList(UIConstants.HiddenClass);
        }
    }
}