using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace OpticalShop.Adapters.Tests
{
    public class SItemCatalogAssetValidationTests
    {
        private const string CatalogAssetPath = "Assets/Data/Economy/Catalog/SItemCatalog.asset";

        [Test]
        public void Given_SItemCatalogAsset_When_ValidatedAgainstGdd_Then_All12ItemsMatchExactCostsPricesTiersAndUnlocks()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SItemCatalog>(CatalogAssetPath);
            Assert.IsNotNull(catalog, $"Failed to load SItemCatalog at '{CatalogAssetPath}'.");
            Assert.IsNotNull(catalog.items, "SItemCatalog.items must not be null.");
            Assert.AreEqual(12, catalog.items.Length, "SItemCatalog must contain all 12 retail SKU definitions.");

            var expected = new Dictionary<string, (global::ItemCategory Category, decimal BaseCost, int SuggestedRetail, int Tier, int RequiredRepLevel)>
            {
                ["frame_plastic_square"] = (global::ItemCategory.FramePlastic, 15.00m, 45, 1, 1),
                ["frame_plastic_round"] = (global::ItemCategory.FramePlastic, 15.00m, 45, 1, 1),
                ["frame_metal_square"] = (global::ItemCategory.FrameMetal, 35.00m, 85, 2, 2),
                ["frame_metal_aviator"] = (global::ItemCategory.FrameMetal, 35.00m, 85, 2, 2),
                ["frame_acetate_square"] = (global::ItemCategory.FramePremiumAcetate, 60.00m, 160, 3, 4),
                ["frame_acetate_round"] = (global::ItemCategory.FramePremiumAcetate, 60.00m, 160, 3, 4),
                ["lens_clear"] = (global::ItemCategory.LensClear, 10.00m, 30, 1, 1),
                ["lens_bluecut"] = (global::ItemCategory.LensBlueCut, 20.00m, 55, 2, 3),
                ["lens_photochromic"] = (global::ItemCategory.LensPhotochromic, 35.00m, 95, 3, 5),
                ["acc_microfiber"] = (global::ItemCategory.AccessoryMicrofiberCloth, 2.00m, 8, 1, 1),
                ["acc_spray"] = (global::ItemCategory.AccessoryCleaningSpray, 3.50m, 12, 2, 2),
                ["acc_case"] = (global::ItemCategory.AccessoryCase, 4.50m, 15, 3, 3)
            };

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var def in catalog.items)
            {
                Assert.IsNotNull(def, "SItemCatalog.items must not contain null entries.");
                Assert.IsFalse(string.IsNullOrEmpty(def.itemId), $"Asset '{def.name}' has empty itemId.");
                Assert.AreNotEqual("lens_bluecat", def.itemId, "Typo 'lens_bluecat' must be fixed to 'lens_bluecut'.");
                Assert.IsTrue(seenIds.Add(def.itemId), $"Duplicate itemId '{def.itemId}' found in SItemCatalog.");
                Assert.IsTrue(expected.TryGetValue(def.itemId, out var spec), $"Unexpected itemId '{def.itemId}' in SItemCatalog.");

                decimal roundedCost = Math.Round((decimal)def.baseCost, 2, MidpointRounding.AwayFromZero);
                Assert.AreEqual(spec.Category, def.category, $"{def.itemId} legacy category mismatch.");
                Assert.AreEqual(spec.BaseCost, roundedCost, $"{def.itemId} baseCost mismatch.");
                Assert.AreEqual(spec.SuggestedRetail, def.suggestedRetail, $"{def.itemId} suggestedRetail mismatch.");
                Assert.AreEqual(spec.Tier, def.tier, $"{def.itemId} tier mismatch.");
                Assert.AreEqual(spec.RequiredRepLevel, def.requiredRepLevel, $"{def.itemId} requiredRepLevel mismatch.");

                bool isFrameOrLens = def.category == global::ItemCategory.FramePlastic
                    || def.category == global::ItemCategory.FrameMetal
                    || def.category == global::ItemCategory.FramePremiumAcetate
                    || def.category == global::ItemCategory.LensClear
                    || def.category == global::ItemCategory.LensBlueCut
                    || def.category == global::ItemCategory.LensPhotochromic;

                if (isFrameOrLens)
                {
                    Assert.AreEqual(0, def.suggestedRetail % 5, $"{def.itemId} suggestedRetail must end in 0 or 5.");
                }
            }

            Assert.AreEqual(expected.Count, seenIds.Count, "All 12 expected GDD retail SKUs must be present in SItemCatalog.");
        }
    }
}
