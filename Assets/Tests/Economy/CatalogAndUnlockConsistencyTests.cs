using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Economy
{
    public class CatalogAndUnlockConsistencyTests
    {
        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_DefaultCatalog_When_PopulatedWithRetailItems_Then_TestinaAndBuyoutItemsRemainPresent()
        {
            var customRetailSubset = new[]
            {
                new ProductItem("frame_plastic_square", "Plastic Square Frame", ItemCategory.Frame, 1, 15.00m, 45.00m, 1),
                new ProductItem("lens_clear", "Clear Lens", ItemCategory.Lens, 1, 10.00m, 30.00m, 1)
            };

            CatalogRegistry.Populate(customRetailSubset);

            Assert.AreEqual(6, CatalogRegistry.AllItems.Count, "Expected 2 retail items + 4 preserved non-retail domain items.");
            AssertNonRetailDomainItemsPresent();

            var fullRetailItems = new[]
            {
                CatalogRegistry.FramePlasticSquare,
                CatalogRegistry.FramePlasticRound,
                CatalogRegistry.FrameMetalSquare,
                CatalogRegistry.FrameMetalAviator,
                CatalogRegistry.FrameAcetateSquare,
                CatalogRegistry.FrameAcetateRound,
                CatalogRegistry.LensClear,
                CatalogRegistry.LensBlueCut,
                CatalogRegistry.LensPhotochromic,
                CatalogRegistry.AccessoryMicrofiber,
                CatalogRegistry.AccessorySpray,
                CatalogRegistry.AccessoryCase
            };

            // Populate twice to verify idempotency.
            CatalogRegistry.Populate(fullRetailItems);
            CatalogRegistry.Populate(fullRetailItems);

            Assert.AreEqual(16, CatalogRegistry.AllItems.Count);
            AssertNonRetailDomainItemsPresent();
        }

        [Test]
        public void Given_AllFramesAndLenses_When_SuggestedRetailChecked_Then_AllAreWholeDollarsEndingIn0Or5()
        {
            var expectedRetailSpecs = new Dictionary<string, (ItemCategory Category, int Tier, decimal Cost, decimal SuggestedRetail, int RepLevel)>
            {
                ["frame_plastic_square"] = (ItemCategory.Frame, 1, 15.00m, 45.00m, 1),
                ["frame_plastic_round"] = (ItemCategory.Frame, 1, 15.00m, 45.00m, 1),
                ["frame_metal_square"] = (ItemCategory.Frame, 2, 35.00m, 85.00m, 2),
                ["frame_metal_aviator"] = (ItemCategory.Frame, 2, 35.00m, 85.00m, 2),
                ["frame_acetate_square"] = (ItemCategory.Frame, 3, 60.00m, 160.00m, 4),
                ["frame_acetate_round"] = (ItemCategory.Frame, 3, 60.00m, 160.00m, 4),
                ["lens_clear"] = (ItemCategory.Lens, 1, 10.00m, 30.00m, 1),
                ["lens_bluecut"] = (ItemCategory.Lens, 2, 20.00m, 55.00m, 3),
                ["lens_photochromic"] = (ItemCategory.Lens, 3, 35.00m, 95.00m, 5),
                ["acc_microfiber"] = (ItemCategory.Accessory, 1, 2.00m, 8.00m, 1),
                ["acc_spray"] = (ItemCategory.Accessory, 2, 3.50m, 12.00m, 2),
                ["acc_case"] = (ItemCategory.Accessory, 3, 4.50m, 15.00m, 3)
            };

            ICatalogProvider provider = InMemoryCatalogProvider.CreateDefault();
            Assert.AreEqual(16, CatalogRegistry.AllItems.Count);
            Assert.AreEqual(16, provider.AllItems.Count);

            foreach (var kvp in expectedRetailSpecs)
            {
                Assert.IsTrue(CatalogRegistry.TryGetItem(kvp.Key, out var registryItem), $"Missing '{kvp.Key}' in CatalogRegistry.");
                Assert.IsTrue(provider.TryGetItem(kvp.Key, out var providerItem), $"Missing '{kvp.Key}' in InMemoryCatalogProvider.");

                foreach (var item in new[] { registryItem, providerItem })
                {
                    Assert.AreEqual(kvp.Value.Category, item.Category, $"{kvp.Key} category mismatch.");
                    Assert.AreEqual(kvp.Value.Tier, item.Tier, $"{kvp.Key} tier mismatch.");
                    Assert.AreEqual(kvp.Value.Cost, item.BaseCost, $"{kvp.Key} baseCost mismatch.");
                    Assert.AreEqual(kvp.Value.SuggestedRetail, item.SuggestedRetail, $"{kvp.Key} suggestedRetail mismatch.");
                    Assert.AreEqual(kvp.Value.RepLevel, item.RequiredRepLevel, $"{kvp.Key} requiredRepLevel mismatch.");

                    if (item.Category == ItemCategory.Frame || item.Category == ItemCategory.Lens)
                    {
                        Assert.AreEqual(decimal.Truncate(item.SuggestedRetail), item.SuggestedRetail, $"{item.Id} P_sug must be a whole dollar.");
                        Assert.AreEqual(0, ((int)item.SuggestedRetail) % 5, $"{item.Id} P_sug must end in 0 or 5 for GDD §7.1 exact change.");
                    }
                }
            }
        }

        [Test]
        public void Given_UnlockMatrix_When_QueriedAtLevels1To6_Then_MatchesGddSection13AndRejectsUnknownIds()
        {
            var expectedUnlockLevels = new Dictionary<string, int>
            {
                ["frame_plastic_square"] = 1,
                ["frame_plastic_round"] = 1,
                ["lens_clear"] = 1,
                ["acc_microfiber"] = 1,
                ["testina_steel"] = 1,

                ["frame_metal_square"] = 2,
                ["frame_metal_aviator"] = 2,
                ["acc_spray"] = 2,
                ["testina_carbide"] = 2,

                ["lens_bluecut"] = 3,
                ["acc_case"] = 3,
                ["testina_diamond"] = 3,

                ["frame_acetate_square"] = 4,
                ["frame_acetate_round"] = 4,

                ["lens_photochromic"] = 5,

                ["buyout_deed"] = 6
            };

            ICatalogProvider isolatedProvider = InMemoryCatalogProvider.CreateDefault();

            // Mutate static CatalogRegistry to verify ICatalogProvider-backed UnlockMatrix remains isolated.
            CatalogRegistry.Populate(new[]
            {
                new ProductItem("mutated_only", "Mutated Only", ItemCategory.Special, 1, 1.00m, 5.00m, 1)
            });

            foreach (var kvp in expectedUnlockLevels)
            {
                for (int level = 0; level <= 6; level++)
                {
                    bool expected = level >= kvp.Value && level > 0;
                    Assert.AreEqual(
                        expected,
                        UnlockMatrix.IsStockUnlocked(kvp.Key, level, isolatedProvider),
                        $"Stock unlock mismatch for '{kvp.Key}' at rep level {level} via ICatalogProvider.");
                }
            }

            // Restore defaults and verify static CatalogRegistry-backed path too.
            CatalogRegistry.ResetToDefaults();
            foreach (var kvp in expectedUnlockLevels)
            {
                for (int level = 0; level <= 6; level++)
                {
                    bool expected = level >= kvp.Value && level > 0;
                    Assert.AreEqual(
                        expected,
                        UnlockMatrix.IsStockUnlocked(kvp.Key, level),
                        $"Stock unlock mismatch for '{kvp.Key}' at rep level {level} via CatalogRegistry.");
                }
            }

            // Cutter Testina specific check
            Assert.IsTrue(UnlockMatrix.IsCutterTestinaUnlocked("testina_steel", 1));
            Assert.IsFalse(UnlockMatrix.IsCutterTestinaUnlocked("testina_carbide", 1));
            Assert.IsTrue(UnlockMatrix.IsCutterTestinaUnlocked("testina_carbide", 2));
            Assert.IsFalse(UnlockMatrix.IsCutterTestinaUnlocked("testina_diamond", 2));
            Assert.IsTrue(UnlockMatrix.IsCutterTestinaUnlocked("testina_diamond", 3));
            Assert.IsFalse(UnlockMatrix.IsCutterTestinaUnlocked("frame_plastic_square", 6), "Non-cutter SKU must be rejected by IsCutterTestinaUnlocked.");

            // Unknown / obsolete IDs and invalid rep levels must return false (no default: return true bypass).
            string[] unknownIds = { "unknown_sku", "lens_bluecat", "acc_cloth", "frame_plastic", "", null };
            foreach (string badId in unknownIds)
            {
                Assert.IsFalse(UnlockMatrix.IsStockUnlocked(badId, 6), $"Unknown/legacy ID '{badId}' must not unlock.");
                Assert.IsFalse(UnlockMatrix.IsStockUnlocked(badId, 6, isolatedProvider), $"Unknown/legacy ID '{badId}' must not unlock via provider.");
                Assert.IsFalse(UnlockMatrix.IsCutterTestinaUnlocked(badId, 6), $"Unknown/legacy ID '{badId}' must not unlock as cutter head.");
            }
        }

        private static void AssertNonRetailDomainItemsPresent()
        {
            Assert.IsTrue(CatalogRegistry.TryGetItem("testina_steel", out var steel));
            Assert.AreEqual("Steel Cutter Head", steel.DisplayName);
            Assert.AreEqual(15.00m, steel.BaseCost);
            Assert.AreEqual(1, steel.RequiredRepLevel);

            Assert.IsTrue(CatalogRegistry.TryGetItem("testina_carbide", out var carbide));
            Assert.AreEqual("Carbide Cutter Head", carbide.DisplayName);
            Assert.AreEqual(35.00m, carbide.BaseCost);
            Assert.AreEqual(2, carbide.RequiredRepLevel);

            Assert.IsTrue(CatalogRegistry.TryGetItem("testina_diamond", out var diamond));
            Assert.AreEqual("Diamond Cutter Head", diamond.DisplayName);
            Assert.AreEqual(65.00m, diamond.BaseCost);
            Assert.AreEqual(3, diamond.RequiredRepLevel);

            Assert.IsTrue(CatalogRegistry.TryGetItem("buyout_deed", out var deed));
            Assert.AreEqual("Commercial Buyout Deed", deed.DisplayName);
            Assert.AreEqual(10000.00m, deed.BaseCost);
            Assert.AreEqual(6, deed.RequiredRepLevel);
        }
    }
}
