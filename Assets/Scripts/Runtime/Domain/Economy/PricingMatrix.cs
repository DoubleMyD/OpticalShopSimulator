using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    public enum PricePreset
    {
        SuperDealMinus10,
        SuggestedRetail,
        MarginPlus15
    }

    /// <summary>
    /// Aggregate Root managing player-configured retail prices across all catalog items (GDD Section 10).
    /// Pure C# domain model.
    /// </summary>
    public class PricingMatrix : Entity<string>
    {
        private readonly Dictionary<string, decimal> _playerPrices = new Dictionary<string, decimal>();
        private readonly ICatalogProvider _catalogProvider;

        public IReadOnlyDictionary<string, decimal> PlayerPrices => _playerPrices;

        public PricingMatrix(ICatalogProvider catalogProvider = null) : base("singleton_pricing_matrix")
        {
            _catalogProvider = catalogProvider;

            // Seed with suggested retail prices by default
            foreach (var item in GetCatalogItems().Values)
            {
                _playerPrices[item.Id] = item.SuggestedRetail;
            }
        }

        private IReadOnlyDictionary<string, ProductItem> GetCatalogItems()
        {
            return _catalogProvider != null ? _catalogProvider.AllItems : CatalogRegistry.AllItems;
        }

        private bool TryGetCatalogItem(string productId, out ProductItem item)
        {
            return _catalogProvider != null
                ? _catalogProvider.TryGetItem(productId, out item)
                : CatalogRegistry.TryGetItem(productId, out item);
        }

        public decimal GetPrice(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return 0.00m;

            if (_playerPrices.TryGetValue(productId, out var price))
                return price;

            if (TryGetCatalogItem(productId, out var item))
                return item.SuggestedRetail;

            return 0.00m;
        }

        public Result SetPrice(string productId, decimal newPrice)
        {
            if (string.IsNullOrEmpty(productId))
                return Result.Failure("Product ID cannot be empty.");

            if (newPrice < 0m)
                return Result.Failure("Price cannot be negative.");

            if (!TryGetCatalogItem(productId, out var item))
                return Result.Failure($"Product '{productId}' does not exist in catalog.");

            if (item.Category == ItemCategory.Accessory && newPrice != item.SuggestedRetail)
                return Result.Failure("Impulse accessories remain fixed at suggested retail in the MVP.");

            if ((item.Category == ItemCategory.Frame || item.Category == ItemCategory.Lens)
                && newPrice != decimal.Truncate(newPrice))
            {
                return Result.Failure("Frame and lens prices must be whole-dollar ($1.00) increments.");
            }

            _playerPrices[productId] = newPrice;
            return Result.Success();
        }

        public static decimal CalculatePresetPrice(decimal suggestedRetail, PricePreset preset)
        {
            switch (preset)
            {
                case PricePreset.SuperDealMinus10:
                    return Math.Floor(0.90m * suggestedRetail);
                case PricePreset.MarginPlus15:
                    return Math.Floor(1.15m * suggestedRetail);
                case PricePreset.SuggestedRetail:
                default:
                    return Math.Floor(suggestedRetail);
            }
        }

        public Result ApplyPreset(string productId, PricePreset preset)
        {
            if (string.IsNullOrEmpty(productId))
                return Result.Failure("Product ID cannot be empty.");

            if (!TryGetCatalogItem(productId, out var item))
                return Result.Failure($"Product '{productId}' does not exist in catalog.");

            if (item.Category != ItemCategory.Frame && item.Category != ItemCategory.Lens)
                return Result.Failure($"Pricing presets apply only to frames and lenses (got '{item.Category}').");

            decimal presetPrice = CalculatePresetPrice(item.SuggestedRetail, preset);
            return SetPrice(productId, presetPrice);
        }

        public void ApplyPresetToAllOpticalSkus(PricePreset preset)
        {
            foreach (var item in GetCatalogItems().Values)
            {
                if (item.Category == ItemCategory.Frame || item.Category == ItemCategory.Lens)
                {
                    _playerPrices[item.Id] = CalculatePresetPrice(item.SuggestedRetail, preset);
                }
                else if (item.Category == ItemCategory.Accessory)
                {
                    _playerPrices[item.Id] = item.SuggestedRetail;
                }
            }
        }

        public ProductPrice GetProductPrice(string productId)
        {
            if (string.IsNullOrEmpty(productId) || !TryGetCatalogItem(productId, out var item))
                throw new KeyNotFoundException($"Product '{productId}' not in catalog.");

            decimal currentPrice = GetPrice(productId);
            return new ProductPrice(item.Id, item.BaseCost, item.SuggestedRetail, currentPrice);
        }

        public void LoadPrices(IDictionary<string, decimal> savedPrices)
        {
            if (savedPrices == null) return;
            foreach (var kvp in savedPrices)
            {
                if (!TryGetCatalogItem(kvp.Key, out var item) || kvp.Value < 0m)
                    continue;

                if (item.Category == ItemCategory.Accessory)
                {
                    _playerPrices[kvp.Key] = item.SuggestedRetail;
                }
                else if (item.Category == ItemCategory.Frame || item.Category == ItemCategory.Lens)
                {
                    _playerPrices[kvp.Key] = decimal.Truncate(kvp.Value);
                }
                else
                {
                    _playerPrices[kvp.Key] = kvp.Value;
                }
            }
        }
    }
}

