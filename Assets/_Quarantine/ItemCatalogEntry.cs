using UnityEngine;

[System.Serializable]
public struct ItemCatalogEntry
{
    public string itemId;
    public string displayName;
    public float baseCost;
    public float fairPriceMin;
    public float fairPriceMax;
    public ItemCategory category;
}
