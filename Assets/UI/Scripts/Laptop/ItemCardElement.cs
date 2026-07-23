using System;
using UnityEngine;
using UnityEngine.UIElements;

// 1. Mark the class with [UxmlElement] to expose it to UI Builder
[UxmlElement]
public partial class ItemCardElement : VisualElement
{
    private Image _iconElement;
    private Label _nameLabel;
    private Label _priceLabel;
    private Button _buyButton;

    public Action OnBuyClicked;

    // 2. Public parameterless constructor is REQUIRED for [UxmlElement]
    public ItemCardElement()
    {
        // Initialization logic that doesn't depend on cloned UXML hierarchy yet
    }

    /// <summary>
    /// Binds the cloned UXML hierarchy and sets up callbacks
    /// </summary>
    public void BindTemplate(VisualTreeAsset uxmlAsset)
    {
        Clear(); // Clear any previously attached children if re-binding
        uxmlAsset.CloneTree(this);

        // Query elements after CloneTree has populated 'this'
        _iconElement = this.Q<Image>("icon");
        _nameLabel = this.Q<Label>("item-name");
        _priceLabel = this.Q<Label>("item-price");
        _buyButton = this.Q<Button>("buy-button");

        _buyButton.UnregisterCallback<ClickEvent>(OnBuyButtonClicked);
        // Unregister previous callbacks if needed, then register
        _buyButton.RegisterCallback<ClickEvent>(OnBuyButtonClicked);
    }

    private void OnBuyButtonClicked(ClickEvent evt)
    {
        OnBuyClicked?.Invoke();
    }

    /// <summary>
    /// Populate the card with runtime item data
    /// </summary>
    public void SetData(string itemName, int price, Sprite icon, bool canAfford)
    {
        _nameLabel.text = itemName;
        _priceLabel.text = $"{price} $";
        _iconElement.style.backgroundImage = new StyleBackground(icon);

        _buyButton.SetEnabled(canAfford);
    }
}
