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

        public IReadOnlyDictionary<string, decimal> PlayerPrices => _playerPrices;

        public PricingMatrix() : base("singleton_pricing_matrix")
        {
            // Seed with suggested retail prices by default
            foreach (var item in CatalogRegistry.AllItems.Values)
            {
                _playerPrices[item.Id] = item.SuggestedRetail;
            }
        }

        public decimal GetPrice(string productId)
        {
            if (_playerPrices.TryGetValue(productId, out var price))
                return price;

            if (CatalogRegistry.TryGetItem(productId, out var item))
                return item.SuggestedRetail;

            return 0.00m;
        }

        public Result SetPrice(string productId, decimal newPrice)
        {
            if (newPrice < 0m)
                return Result.Failure("Price cannot be negative.");

            if (!CatalogRegistry.TryGetItem(productId, out var item))
                return Result.Failure($"Product '{productId}' does not exist in catalog.");

            _playerPrices[productId] = newPrice;
            return Result.Success();
        }

        public ProductPrice GetProductPrice(string productId)
        {
            if (!CatalogRegistry.TryGetItem(productId, out var item))
                throw new KeyNotFoundException($"Product '{productId}' not in catalog.");

            decimal currentPrice = GetPrice(productId);
            return new ProductPrice(item.Id, item.BaseCost, item.SuggestedRetail, currentPrice);
        }

        public void LoadPrices(IDictionary<string, decimal> savedPrices)
        {
            if (savedPrices == null) return;
            foreach (var kvp in savedPrices)
            {
                if (CatalogRegistry.AllItems.ContainsKey(kvp.Key) && kvp.Value >= 0m)
                {
                    _playerPrices[kvp.Key] = kvp.Value;
                }
            }
        }
    }
}

