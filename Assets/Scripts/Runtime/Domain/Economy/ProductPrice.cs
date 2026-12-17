using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Value Object representing an item's active price, profit margin, and customer sensitivity evaluation.
    /// </summary>
    public class ProductPrice : ValueObject
    {
        public string ProductId { get; }
        public decimal BaseCost { get; }
        public decimal SuggestedRetail { get; }
        public decimal CurrentPrice { get; }

        public decimal ProfitMargin => CurrentPrice > 0m ? (CurrentPrice - BaseCost) / CurrentPrice : 0m;
        public decimal NetProfit => CurrentPrice - BaseCost;

        public ProductPrice(string productId, decimal baseCost, decimal suggestedRetail, decimal currentPrice)
        {
            if (string.IsNullOrWhiteSpace(productId)) throw new ArgumentException("Product ID cannot be empty.", nameof(productId));
            if (currentPrice < 0m) throw new ArgumentOutOfRangeException(nameof(currentPrice), "Price cannot be negative.");

            ProductId = productId;
            BaseCost = baseCost;
            SuggestedRetail = suggestedRetail;
            CurrentPrice = currentPrice;
        }

        /// <summary>
        /// Evaluates market sensitivity against a customer's specific budget max (GDD Section 6).
        /// </summary>
        public PriceSensitivityCategory EvaluateSensitivity(decimal customerBudgetMax)
        {
            if (CurrentPrice > customerBudgetMax)
                return PriceSensitivityCategory.OverBudget;

            if (CurrentPrice <= 0.90m * SuggestedRetail)
                return PriceSensitivityCategory.SuperDeal;

            if (CurrentPrice <= SuggestedRetail)
                return PriceSensitivityCategory.FairPrice;

            return PriceSensitivityCategory.AcceptedMarkup;
        }

        /// <summary>
        /// Evaluates market sensitivity against general retail benchmarks when browsing the Laptop Hub.
        /// </summary>
        public PriceSensitivityCategory EvaluateMarketSensitivity()
        {
            if (SuggestedRetail <= 0m) return PriceSensitivityCategory.FairPrice;

            if (CurrentPrice <= 0.90m * SuggestedRetail)
                return PriceSensitivityCategory.SuperDeal;

            if (CurrentPrice <= SuggestedRetail)
                return PriceSensitivityCategory.FairPrice;

            if (CurrentPrice <= 1.35m * SuggestedRetail)
                return PriceSensitivityCategory.AcceptedMarkup;

            return PriceSensitivityCategory.OverBudget;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return ProductId;
            yield return CurrentPrice;
        }
    }
}

