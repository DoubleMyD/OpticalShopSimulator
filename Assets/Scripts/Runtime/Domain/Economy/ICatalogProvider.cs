using System.Collections.Generic;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Instance-backed catalog lookup abstraction isolating domain services, balance simulations,
    /// and tests from mutable static CatalogRegistry state (WF-006).
    /// </summary>
    public interface ICatalogProvider
    {
        IReadOnlyDictionary<string, ProductItem> AllItems { get; }
        bool TryGetItem(string itemId, out ProductItem item);
        IReadOnlyList<ProductItem> GetItemsByCategoryAndMaxLevel(ItemCategory category, int maxRepLevel);
    }
}
