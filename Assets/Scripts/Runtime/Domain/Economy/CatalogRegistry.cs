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
        // Frames (2 visual variants per tier per WF-002 / GDD §§4 & 13)
        public static readonly ProductItem FramePlasticSquare = new ProductItem("frame_plastic_square", "Plastic Square Frame", ItemCategory.Frame, 1, 15.00m, 45.00m, 1);
        public static readonly ProductItem FramePlasticRound = new ProductItem("frame_plastic_round", "Plastic Round Frame", ItemCategory.Frame, 1, 15.00m, 45.00m, 1);
        public static readonly ProductItem FrameMetalSquare = new ProductItem("frame_metal_square", "Metal Square Frame", ItemCategory.Frame, 2, 35.00m, 85.00m, 2);
        public static readonly ProductItem FrameMetalAviator = new ProductItem("frame_metal_aviator", "Metal Aviator Frame", ItemCategory.Frame, 2, 35.00m, 85.00m, 2);
        public static readonly ProductItem FrameAcetateSquare = new ProductItem("frame_acetate_square", "Premium Acetate Square", ItemCategory.Frame, 3, 60.00m, 160.00m, 4);
        public static readonly ProductItem FrameAcetateRound = new ProductItem("frame_acetate_round", "Premium Acetate Round", ItemCategory.Frame, 3, 60.00m, 160.00m, 4);

        // Lenses
        public static readonly ProductItem LensClear = new ProductItem("lens_clear", "Clear Lens", ItemCategory.Lens, 1, 10.00m, 30.00m, 1);
        public static readonly ProductItem LensBlueCut = new ProductItem("lens_bluecut", "Blue-Cut Lens", ItemCategory.Lens, 2, 20.00m, 55.00m, 3);
        public static readonly ProductItem LensPhotochromic = new ProductItem("lens_photochromic", "Photochromic Lens", ItemCategory.Lens, 3, 35.00m, 95.00m, 5);

        // Accessories (Impulse buys at checkout)
        public static readonly ProductItem AccessoryMicrofiber = new ProductItem("acc_microfiber", "Microfiber Cloth", ItemCategory.Accessory, 1, 2.00m, 8.00m, 1);
        public static readonly ProductItem AccessorySpray = new ProductItem("acc_spray", "Cleaning Spray", ItemCategory.Accessory, 2, 3.50m, 12.00m, 2);
        public static readonly ProductItem AccessoryCase = new ProductItem("acc_case", "Hard Shell Case", ItemCategory.Accessory, 3, 4.50m, 15.00m, 3);

        // Cutter Heads (Non-retail domain items; English display names per WF-009)
        public static readonly ProductItem TestinaSteel = new ProductItem("testina_steel", "Steel Cutter Head", ItemCategory.CutterTestina, 1, 15.00m, 15.00m, 1);
        public static readonly ProductItem TestinaCarbide = new ProductItem("testina_carbide", "Carbide Cutter Head", ItemCategory.CutterTestina, 2, 35.00m, 35.00m, 2);
        public static readonly ProductItem TestinaDiamond = new ProductItem("testina_diamond", "Diamond Cutter Head", ItemCategory.CutterTestina, 3, 65.00m, 65.00m, 3);

        // Special Items (Non-retail domain item)
        public static readonly ProductItem CommercialBuyoutDeed = new ProductItem("buyout_deed", "Commercial Buyout Deed", ItemCategory.Special, 6, 10000.00m, 10000.00m, 6);

        private static readonly Dictionary<string, ProductItem> _itemsById = CreateDefaultDictionary();

        public static IReadOnlyList<ProductItem> CreateNonRetailDomainItems()
        {
            return new List<ProductItem>
            {
                TestinaSteel,
                TestinaCarbide,
                TestinaDiamond,
                CommercialBuyoutDeed
            };
        }

        public static IReadOnlyList<ProductItem> CreateDefaultItems()
        {
            return new List<ProductItem>
            {
                FramePlasticSquare,
                FramePlasticRound,
                FrameMetalSquare,
                FrameMetalAviator,
                FrameAcetateSquare,
                FrameAcetateRound,
                LensClear,
                LensBlueCut,
                LensPhotochromic,
                AccessoryMicrofiber,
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
        /// Adopts retail catalog items loaded from the SO asset catalog (WF-002: the assets are the
        /// single source of truth for retail SKUs) while preserving non-retail domain items
        /// (testina_steel, testina_carbide, testina_diamond, buyout_deed). Repeated calls stay idempotent.
        /// </summary>
        public static void Populate(IEnumerable<ProductItem> retailItems)
        {
            if (retailItems == null) return;

            _itemsById.Clear();
            foreach (var nonRetail in CreateNonRetailDomainItems())
            {
                _itemsById[nonRetail.Id] = nonRetail;
            }

            foreach (var item in retailItems)
            {
                if (item == null || string.IsNullOrEmpty(item.Id)) continue;
                _itemsById[item.Id] = item;
            }
        }
    }
}

