using System.Collections.Generic;
using System.Collections.ObjectModel;
// ponytail: static dictionary replaced wholesale by Populate(); domain has no thread-safety need (single-threaded Unity).

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Master Product Catalog registry matching GDD Section 4 and Section 7.2.
    /// </summary>
    public static class CatalogRegistry
    {
        // Frames
        public static readonly ProductItem FramePlastic = new ProductItem("frame_plastic", "Plastica (T1)", ItemCategory.Frame, 1, 15.00m, 45.00m);
        public static readonly ProductItem FrameMetal = new ProductItem("frame_metal", "Metallo (T2)", ItemCategory.Frame, 2, 35.00m, 85.00m);
        public static readonly ProductItem FrameAcetate = new ProductItem("frame_acetate", "Acetato (T3)", ItemCategory.Frame, 3, 60.00m, 160.00m);

        // Lenses
        public static readonly ProductItem LensClear = new ProductItem("lens_clear", "Clear (T1)", ItemCategory.Lens, 1, 10.00m, 30.00m);
        public static readonly ProductItem LensBlueCut = new ProductItem("lens_bluecut", "Blue-Cut (T2)", ItemCategory.Lens, 2, 20.00m, 55.00m);
        public static readonly ProductItem LensPhotochromic = new ProductItem("lens_photochromic", "Photochromic (T3)", ItemCategory.Lens, 3, 35.00m, 95.00m);

        // Accessories (Impulse buys at checkout)
        public static readonly ProductItem AccessoryCloth = new ProductItem("acc_cloth", "Microfiber Cloth", ItemCategory.Accessory, 1, 2.00m, 8.00m);
        public static readonly ProductItem AccessorySpray = new ProductItem("acc_spray", "Cleaning Spray", ItemCategory.Accessory, 2, 3.50m, 12.00m);
        public static readonly ProductItem AccessoryCase = new ProductItem("acc_case", "Hard Shell Case", ItemCategory.Accessory, 3, 4.50m, 15.00m);

        // Cutter Testine (Tool wear replacement)
        public static readonly ProductItem TestinaSteel = new ProductItem("testina_steel", "Testina Acciaio (Standard)", ItemCategory.CutterTestina, 1, 15.00m, 15.00m);
        public static readonly ProductItem TestinaCarbide = new ProductItem("testina_carbide", "Testina Carburo", ItemCategory.CutterTestina, 2, 35.00m, 35.00m);
        public static readonly ProductItem TestinaDiamond = new ProductItem("testina_diamond", "Testina Diamante", ItemCategory.CutterTestina, 3, 65.00m, 65.00m);

        // Special Items
        public static readonly ProductItem CommercialBuyoutDeed = new ProductItem("buyout_deed", "Commercial Buyout Deed", ItemCategory.Special, 6, 10000.00m, 10000.00m);

        private static readonly Dictionary<string, ProductItem> _itemsById = CreateDefaultDictionary();

        public static IReadOnlyList<ProductItem> CreateDefaultItems()
        {
            return new List<ProductItem>
            {
                FramePlastic,
                FrameMetal,
                FrameAcetate,
                LensClear,
                LensBlueCut,
                LensPhotochromic,
                AccessoryCloth,
                AccessorySpray,
                AccessoryCase,
                TestinaSteel,
                TestinaCarbide,
                TestinaDiamond,
                CommercialBuyoutDeed
            };
        }

        private static Dictionary<string, ProductItem> CreateDefaultDictionary()
        {
            var map = new Dictionary<string, ProductItem>();
            foreach (var item in CreateDefaultItems())
            {
                map[item.Id] = item;
            }
            return map;
        }

        public static IReadOnlyDictionary<string, ProductItem> AllItems => new ReadOnlyDictionary<string, ProductItem>(_itemsById);

        public static bool TryGetItem(string itemId, out ProductItem item)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                item = null;
                return false;
            }

            return _itemsById.TryGetValue(itemId, out item);
        }

        /// <summary>
        /// Restores the static registry to the built-in default items for test isolation (WF-006).
        /// </summary>
        public static void ResetToDefaults()
        {
            _itemsById.Clear();
            foreach (var item in CreateDefaultItems())
            {
                _itemsById[item.Id] = item;
            }
        }

        /// <summary>
        /// Adopts catalog items loaded from the SO asset catalog (wayfinder 09: the assets are the
        /// single source of truth; this map adopts their ids — frame_plastic_square …). Entries are
        /// replaced wholesale so repeated Populate() calls stay idempotent. Called by
        /// GameCompositionRoot before any repository is constructed (PricingMatrix ctor seeds from here).
        /// </summary>
        public static void Populate(IEnumerable<ProductItem> items)
        {
            if (items == null) return;

            _itemsById.Clear();
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.Id)) continue;
                _itemsById[item.Id] = item;
            }
        }
    }
}

