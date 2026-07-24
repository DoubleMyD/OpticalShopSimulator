using System;
using Blocks.Gameplay.Inventory;  // ItemCategory for direct enum passing — avoids string parse round-trip
using UnityEngine.UIElements;

[UxmlElement]
public partial class FilterChipElement : VisualElement
{
    private Button _chipButton;
    private ItemCategory _categoryID;  // Direct enum storage — no ToString/Parse needed

    public Action<ItemCategory> OnFilterClicked;  // Strongly typed callback — callers get enum directly

    public FilterChipElement() {}

    public void BindTemplate(VisualTreeAsset uxmlAsset, string categoryName, ItemCategory categoryID)
    {
        Clear();
        uxmlAsset.CloneTree(this);

        this._categoryID = categoryID;
        _chipButton = this.Q<Button>("filter-chip-btn");

        if (_chipButton != null)
        {
            _chipButton.text = categoryName;

            // Clean up old callbacks to prevent duplicates
            _chipButton.UnregisterCallback<ClickEvent>(OnButtonClicked);
            _chipButton.RegisterCallback<ClickEvent>(OnButtonClicked);
        }
    }

    private void OnButtonClicked(ClickEvent evt)
    {
        OnFilterClicked?.Invoke(_categoryID);  // Invoke with stored enum — no parsing needed
    }

    // Optional: Methods to change visual style if this filter is currently selected
    public void SetActive(bool isActive)
    {
        if (isActive)
        {
            _chipButton.AddToClassList("btn--primary");
            _chipButton.RemoveFromClassList("btn--secondary");
        }
        else
        {
            _chipButton.AddToClassList("btn--secondary");
            _chipButton.RemoveFromClassList("btn--primary");
        }
    }
}