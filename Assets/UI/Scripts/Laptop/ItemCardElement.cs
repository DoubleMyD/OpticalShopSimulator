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

    /// <summary>Constructor required by [UxmlElement] — no dependencies on cloned UXML hierarchy yet.</summary>
    public ItemCardElement()
    {
        // Initialization logic that doesn't depend on cloned UXML hierarchy yet
    }

    /// <summary>Binds the cloned UXML hierarchy and sets up callbacks.
    /// Called after CloneTree to wire element references — must be called before SetData.</summary>
    public void BindTemplate(VisualTreeAsset uxmlAsset)
    {
        Clear(); // Clear any previously attached children if re-binding
        uxmlAsset.CloneTree(this);

        // Query elements after CloneTree has populated 'this' — names match UI Builder layout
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

    /// <summary>Populate the card with runtime item data. Icon is optional (null = no icon displayed).
    /// canAfford drives button interactivity — false also greys out price for visual consistency.</summary>
    public void SetData(string itemName, int price, Sprite icon, bool canAfford)
    {
        _nameLabel.text = itemName;
        _priceLabel.text = $"{price} $";
        if (icon != null) _iconElement.style.backgroundImage = new StyleBackground(icon);  // Only set icon if provided — avoid stale sprite reuse

        _buyButton.SetEnabled(canAfford);
    }

    /// <summary>Show lock indicator on the card's price label and keep button disabled.
    /// Used for Preview items where unlock message needs to be displayed.</summary>
    public void SetUnlockInfo(string unlockMessage)
    {
        _priceLabel.text += $" ({unlockMessage})";  // Append unlock info to existing price string — reuses price label as messaging channel
        _buyButton.SetEnabled(false);  // Force disabled state even if user has sufficient funds
    }
}
