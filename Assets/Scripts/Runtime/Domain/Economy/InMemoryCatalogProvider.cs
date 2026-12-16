using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Instance-backed in-memory implementation of <see cref="ICatalogProvider"/>.
    /// </summary>
    public class InMemoryCatalogProvider : ICatalogProvider
    {
        private readonly Dictionary<string, ProductItem> _itemsById;
        private readonly ReadOnlyDictionary<string, ProductItem> _readOnlyItems;

        public InMemoryCatalogProvider() : this(CatalogRegistry.CreateDefaultItems())
        {
        }

        public InMemoryCatalogProvider(IEnumerable<ProductItem> items)
        {
            _itemsById = new Dictionary<string, ProductItem>();
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null || string.IsNullOrEmpty(item.Id))
                    {
                        continue;
                    }

                    _itemsById[item.Id] = item;
                }
            }

            _readOnlyItems = new ReadOnlyDictionary<string, ProductItem>(_itemsById);
        }

        public static InMemoryCatalogProvider CreateDefault()
        {
            return new InMemoryCatalogProvider(CatalogRegistry.CreateDefaultItems());
        }

        public IReadOnlyDictionary<string, ProductItem> AllItems => _readOnlyItems;

        public bool TryGetItem(string itemId, out ProductItem item)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                item = null;
                return false;
            }

            return _itemsById.TryGetValue(itemId, out item);
        }

        public IReadOnlyList<ProductItem> GetItemsByCategoryAndMaxLevel(ItemCategory category, int maxRepLevel)
        {
            var results = new List<ProductItem>();
            if (maxRepLevel <= 0)
            {
                return results;
            }

            foreach (var item in _itemsById.Values)
            {
                if (item.Category != category)
                {
                    continue;
                }

                bool isUnlocked = category == ItemCategory.CutterTestina
                    ? UnlockMatrix.IsCutterTestinaUnlocked(item.Id, maxRepLevel, this)
                    : UnlockMatrix.IsStockUnlocked(item.Id, maxRepLevel, this);

                if (isUnlocked)
                {
                    results.Add(item);
                }
            }

            results.Sort((a, b) =>
            {
                int tierComparison = a.Tier.CompareTo(b.Tier);
                return tierComparison != 0 ? tierComparison : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            return results;
        }
    }
}
