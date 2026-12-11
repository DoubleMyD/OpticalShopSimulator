using UnityEngine.UIElements;

/// <summary>
/// Reusable wallet balance display. Clones MoneyDisplay.uxml and exposes
/// SetAmount() so the controller can push live balance updates.
/// Matches the HUD money zone appearance via shared label--success and label--large classes.
/// </summary>
[UxmlElement]
public partial class MoneyDisplayElement : VisualElement
{
    private Label _amountLabel;

    /// <summary>Required by [UxmlElement] — no UXML hierarchy attached yet.</summary>
    public MoneyDisplayElement() { }

    /// <summary>
    /// Clones the provided UXML asset into this element and caches the amount label.
    /// Must be called before SetAmount().
    /// </summary>
    public void BindTemplate(VisualTreeAsset uxmlAsset)
    {
        Clear();
        uxmlAsset.CloneTree(this);
        _amountLabel = this.Q<Label>("money-amount");
    }

    /// <summary>Update the displayed balance. Safe to call before BindTemplate (no-op).</summary>
    public void SetAmount(float amount)
    {
        if (_amountLabel != null)
            _amountLabel.text = $"${amount:F2}";
    }
}
