using System.Collections.Generic;
using System.Linq;

namespace Blocks.Gameplay.Economy
{
    /// <summary>
    /// SO-asset catalog lookup service replacing EconomyManager.GetCatalogEntry (wayfinder 09).
    /// Exposes Unity-side SGlassesItemDefinition (previewPrefab / uiSprite / requiredUnlock —
    /// ProductItem has no such fields). Clean Domain consumers go through CatalogRegistry directly.
    /// </summary>
    public class StationCatalog
    {
        private readonly Dictionary<string, SGlassesItemDefinition> _byId = new();
        private readonly Dictionary<int, List<SGlassesItemDefinition>> _byLegacyCategory = new();

        public void Populate(IEnumerable<SGlassesItemDefinition> items)
        {
            if (items == null) return;
            _byId.Clear();
            _byLegacyCategory.Clear();
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.itemId)) continue;
                _byId[item.itemId] = item;
                if (!_byLegacyCategory.TryGetValue((int)item.category, out var list))
                {
                    list = new List<SGlassesItemDefinition>();
                    _byLegacyCategory[(int)item.category] = list;
                }
                list.Add(item);
            }
        }

        /// <summary>SO asset entry for an item id, or null. Replaces EconomyManager.GetCatalogEntry.</summary>
        public SGlassesItemDefinition GetEntry(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _byId.TryGetValue(itemId, out var entry) ? entry : null;
        }

        /// <summary>All items in a legacy (global) ItemCategory — replacement for GetItemsByCategory.</summary>
        public SGlassesItemDefinition[] GetItemsByCategory(global::ItemCategory category) =>
            _byLegacyCategory.TryGetValue((int)category, out var list) ? list.ToArray() : System.Array.Empty<SGlassesItemDefinition>();
    }
}