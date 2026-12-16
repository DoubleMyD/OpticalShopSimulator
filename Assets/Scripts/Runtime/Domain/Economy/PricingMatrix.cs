using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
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

            _playerPrices[productId] = newPrice;
            return Result.Success();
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
            var catalogItems = GetCatalogItems();
            foreach (var kvp in savedPrices)
            {
                if (catalogItems.ContainsKey(kvp.Key) && kvp.Value >= 0m)
                {
                    _playerPrices[kvp.Key] = kvp.Value;
                }
            }
        }
    }
}

