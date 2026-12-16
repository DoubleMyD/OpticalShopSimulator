using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Value object representing a catalog product definition per GDD Section 4.
    /// </summary>
    public class ProductItem : ValueObject
    {
        public string Id { get; }
        public string DisplayName { get; }
        public ItemCategory Category { get; }
        public int Tier { get; }
        public decimal BaseCost { get; }
        public decimal SuggestedRetail { get; }
        public int RequiredRepLevel { get; }

        public ProductItem(
            string id,
            string displayName,
            ItemCategory category,
            int tier,
            decimal baseCost,
            decimal suggestedRetail,
            int requiredRepLevel = 1)
        {
            Id = id;
            DisplayName = displayName;
            Category = category;
            Tier = tier;
            BaseCost = baseCost;
            SuggestedRetail = suggestedRetail;
            RequiredRepLevel = requiredRepLevel < 1 ? 1 : requiredRepLevel;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Id;
            yield return Category;
            yield return Tier;
            yield return RequiredRepLevel;
        }
    }
}

