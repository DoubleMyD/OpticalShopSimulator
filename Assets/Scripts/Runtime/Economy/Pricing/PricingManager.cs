using System;
using System.Collections.Generic;
using UnityEngine;

public class PricingManager
{
    public event Action<string> OnPlayerPriceChanged;

    private SItemCatalog _catalog;
    private Dictionary<string, SGlassesItemDefinition> _catalogLookup;
    private Dictionary<string, float> _playerPrices;

    // Price bounds for sensitivity calculation
    private const float HighPriceCapMultiplier = 2f;   // above this multiplier: zero conversion
    private const float LowPriceFloorMultiplier = 0.5f; // below this multiplier: full bonus
    private const float MaxSensitivity = 1.5f;
    private const float MinSensitivity = 0.3f;

    public void Initialize(SItemCatalog catalog)
    {
        _catalog = catalog;
        _catalogLookup = new Dictionary<string, SGlassesItemDefinition>();
        for (int i = 0; i < catalog.items.Length; i++)
            _catalogLookup[catalog.items[i].itemId] = catalog.items[i];
        _playerPrices = new Dictionary<string, float>();
    }

    public void LoadPlayerPrices(Dictionary<string, float> prices)
    {
        _playerPrices = prices ?? new Dictionary<string, float>();
    }

    public Dictionary<string, float> SavePlayerPrices() => _playerPrices;

    public bool HasPrice(string itemId) => _playerPrices.ContainsKey(itemId);

    public float GetSalePrice(string itemId)
    {
        if (_playerPrices.TryGetValue(itemId, out float price)) return price;
        return GetSuggestedPrice(itemId);
    }

    public float GetSuggestedPrice(string itemId)
    {
        if (!_catalogLookup.TryGetValue(itemId, out var entry))
            return 0f; // no catalog data — caller should use a default
        return (entry.fairPriceMin + entry.fairPriceMax) / 2f;
    }

    /// <summary>
    /// Returns a sensitivity multiplier for customer conversion rate based on pricing vs fair range.
    /// Returns 0 if item not found in catalog. Range: [MinSensitivity..MaxSensitivity].
    /// </summary>
    public float GetMarketSensitivity(string itemId, float price)
    {
        if (!_catalogLookup.TryGetValue(itemId, out var entry))
            return 0f;

        if (price >= entry.fairPriceMin && price <= entry.fairPriceMax)
            return 1.0f;

        if (price > entry.fairPriceMax)
            return Mathf.Lerp(1.0f, MinSensitivity,
                Mathf.InverseLerp(entry.fairPriceMax, entry.baseCost * HighPriceCapMultiplier, price));

        return Mathf.Lerp(1.0f, MaxSensitivity,
            Mathf.InverseLerp(entry.fairPriceMin, entry.baseCost * LowPriceFloorMultiplier, price));
    }

    public void SetPlayerPrice(string itemId, float price)
    {
        _playerPrices ??= new Dictionary<string, float>();
        _playerPrices[itemId] = price;
        OnPlayerPriceChanged?.Invoke(itemId);
    }

    public SGlassesItemDefinition GetCatalogEntry(string itemId)
    {
        if (_catalogLookup.TryGetValue(itemId, out var entry))
            return entry;
        return null;
    }

    public bool TryGetFairRange(string itemId, out float min, out float max)
    {
        if (_catalogLookup.TryGetValue(itemId, out var entry))
        {
            min = entry.fairPriceMin;
            max = entry.fairPriceMax;
            return true;
        }
        min = 0f;
        max = 0f;
        return false;
    }

    public SGlassesItemDefinition[] GetItemsByCategory(ItemCategory category)
    {
        var results = new List<SGlassesItemDefinition>();
        for (int i = 0; i < _catalog.items.Length; i++)
        {
            if (_catalog.items[i].category == category)
                results.Add(_catalog.items[i]);
        }
        return results.ToArray();
    }

}
