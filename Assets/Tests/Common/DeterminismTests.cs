using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.Common
{
    public class DeterminismTests
    {
        private sealed class StubRandomProvider : IRandomProvider
        {
            private readonly int _nextValue;

            public StubRandomProvider(int nextValue)
            {
                _nextValue = nextValue;
            }

            public int Next(int minInclusive, int maxExclusive) => _nextValue;
            public double NextDouble() => 0.0;
            public float Range(float minInclusive, float maxInclusive) => minInclusive;
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_IdenticalSeed_When_DefaultRandomProviderSampled_Then_ProducesIdenticalSequence()
        {
            var rngA = new DefaultRandomProvider(1337);
            var rngB = new DefaultRandomProvider(1337);
            var rngDifferent = new DefaultRandomProvider(4242);

            bool anyDifferenceFromOtherSeed = false;

            for (int i = 0; i < 50; i++)
            {
                int nextA = rngA.Next(0, 100);
                int nextB = rngB.Next(0, 100);
                Assert.AreEqual(nextA, nextB, $"Next(0, 100) diverged at iteration {i}.");

                int signedA = rngA.Next(-25, 25);
                int signedB = rngB.Next(-25, 25);
                Assert.AreEqual(signedA, signedB, $"Next(-25, 25) diverged at iteration {i}.");

                double dblA = rngA.NextDouble();
                double dblB = rngB.NextDouble();
                Assert.AreEqual(dblA, dblB, $"NextDouble() diverged at iteration {i}.");
                Assert.GreaterOrEqual(dblA, 0.0);
                Assert.Less(dblA, 1.0);

                float rangeA = rngA.Range(-10f, 25f);
                float rangeB = rngB.Range(-10f, 25f);
                Assert.AreEqual(rangeA, rangeB, $"Range(-10f, 25f) diverged at iteration {i}.");
                Assert.GreaterOrEqual(rangeA, -10f);
                Assert.LessOrEqual(rangeA, 25f);

                int otherNext = rngDifferent.Next(0, 100);
                rngDifferent.Next(-25, 25);
                rngDifferent.NextDouble();
                rngDifferent.Range(-10f, 25f);
                if (otherNext != nextA)
                {
                    anyDifferenceFromOtherSeed = true;
                }
            }

            Assert.IsTrue(anyDifferenceFromOtherSeed, "Distinct seeds should produce distinct sequences.");
        }

        [Test]
        public void Given_CustomCatalogPopulated_When_ResetToDefaultsCalled_Then_NoCrossTestContaminationOccurs()
        {
            var customItem = new ProductItem("custom_test_sku", "Custom Test SKU", ItemCategory.Frame, 1, 9.00m, 25.00m, 1);
            CatalogRegistry.Populate(new[] { customItem });

            Assert.AreEqual(5, CatalogRegistry.AllItems.Count);
            Assert.IsTrue(CatalogRegistry.TryGetItem("custom_test_sku", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("testina_steel", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("buyout_deed", out _));
            Assert.IsFalse(CatalogRegistry.TryGetItem("frame_plastic_square", out _));

            CatalogRegistry.ResetToDefaults();

            Assert.IsFalse(CatalogRegistry.TryGetItem("custom_test_sku", out _), "Custom SKU must be removed after ResetToDefaults().");
            Assert.AreEqual(16, CatalogRegistry.AllItems.Count, "All 16 built-in catalog entries must be restored.");
            Assert.IsTrue(CatalogRegistry.TryGetItem("frame_plastic_square", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("lens_clear", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("acc_microfiber", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("testina_steel", out _));
            Assert.IsTrue(CatalogRegistry.TryGetItem("buyout_deed", out _));
        }

        [Test]
        public void Given_IdenticalSeed_When_CustomerGeneratorInvoked_Then_ProducesIdenticalCustomers()
        {
            var rngA = new DefaultRandomProvider(2026);
            var rngB = new DefaultRandomProvider(2026);

            for (int i = 0; i < 20; i++)
            {
                var customerA = CustomerGenerator.GenerateCustomer(5, rngA);
                var customerB = CustomerGenerator.GenerateCustomer(5, rngB);

                Assert.AreEqual(customerA.Archetype, customerB.Archetype, $"Archetype mismatch at customer {i}.");
                Assert.AreEqual(customerA.OrderRequest, customerB.OrderRequest, $"OrderRequest mismatch at customer {i}.");
                Assert.AreEqual(customerA.Prescription, customerB.Prescription, $"Prescription mismatch at customer {i}.");
            }
        }

        [Test]
        public void Given_IdenticalSeed_When_LensCutterSessionStartCutCalled_Then_ProducesIdenticalShatterSequence()
        {
            var rngA = new DefaultRandomProvider(9001);
            var rngB = new DefaultRandomProvider(9001);

            for (int i = 0; i < 25; i++)
            {
                var sessionA = new LensCutterSession(new TestinaHead(TestinaType.Steel), rngA);
                var sessionB = new LensCutterSession(new TestinaHead(TestinaType.Steel), rngB);

                sessionA.LoadMaterials("frame_metal", "lens_bluecut", materialTier: 2);
                sessionB.LoadMaterials("frame_metal", "lens_bluecut", materialTier: 2);

                var resA = sessionA.StartCut();
                var resB = sessionB.StartCut();
                Assert.IsTrue(resA.IsSuccess);
                Assert.IsTrue(resB.IsSuccess);

                // Drive T2 cut safely below 75% stress so the single 75% under-tiered shatter roll runs at completion
                sessionA.Tick(4.0f, isBraking: false);
                sessionA.Tick(4.0f, isBraking: true);
                sessionB.Tick(4.0f, isBraking: false);
                sessionB.Tick(4.0f, isBraking: true);

                Assert.AreEqual(sessionA.IsShattered, sessionB.IsShattered, $"IsShattered mismatch at trial {i}.");
                Assert.AreEqual(sessionA.IsCutComplete, sessionB.IsCutComplete, $"IsCutComplete mismatch at trial {i}.");
                Assert.AreEqual(sessionA.IsCutting, sessionB.IsCutting, $"IsCutting mismatch at trial {i}.");
            }

            var shatterAt74 = new LensCutterSession(new TestinaHead(TestinaType.Steel), new StubRandomProvider(74));
            shatterAt74.LoadMaterials("frame_metal", "lens_bluecut", materialTier: 2);
            Assert.IsTrue(shatterAt74.StartCut().IsSuccess);
            shatterAt74.Tick(4.0f, isBraking: false);
            shatterAt74.Tick(4.0f, isBraking: true);
            Assert.IsTrue(shatterAt74.IsShattered);
            Assert.IsFalse(shatterAt74.IsCutComplete);
            Assert.IsFalse(shatterAt74.IsCutting);

            var surviveAt75 = new LensCutterSession(new TestinaHead(TestinaType.Steel), new StubRandomProvider(75));
            surviveAt75.LoadMaterials("frame_metal", "lens_bluecut", materialTier: 2);
            Assert.IsTrue(surviveAt75.StartCut().IsSuccess);
            surviveAt75.Tick(4.0f, isBraking: false);
            surviveAt75.Tick(4.0f, isBraking: true);
            Assert.IsFalse(surviveAt75.IsShattered);
            Assert.IsTrue(surviveAt75.IsCutComplete);
            Assert.IsFalse(surviveAt75.IsCutting);
        }

        [Test]
        public void Given_InMemoryCatalogProvider_When_StaticCatalogMutated_Then_ProviderRemainsIsolatedAndFiltersDeterministically()
        {
            ICatalogProvider provider = InMemoryCatalogProvider.CreateDefault();

            CatalogRegistry.Populate(new[]
            {
                new ProductItem("mutated_only", "Mutated", ItemCategory.Special, 1, 1.00m, 2.00m)
            });

            Assert.AreEqual(16, provider.AllItems.Count);
            Assert.IsTrue(provider.TryGetItem("frame_plastic_square", out _));
            Assert.IsTrue(provider.TryGetItem("frame_metal_square", out _));
            Assert.IsFalse(provider.TryGetItem("mutated_only", out _));

            IReadOnlyList<ProductItem> level2Frames = provider.GetItemsByCategoryAndMaxLevel(ItemCategory.Frame, 2);
            Assert.AreEqual(4, level2Frames.Count);
            Assert.AreEqual("frame_plastic_round", level2Frames[0].Id);
            Assert.AreEqual("frame_plastic_square", level2Frames[1].Id);
            Assert.AreEqual("frame_metal_aviator", level2Frames[2].Id);
            Assert.AreEqual("frame_metal_square", level2Frames[3].Id);
        }

        [Test]
        public void Given_SimulationTimerAndTickables_When_TickCalledWithExplicitDeltaTime_Then_AdvancesDeterministically()
        {
            var timerSplit = new SimulationTimer(5.0f);
            var timerSingle = new SimulationTimer(5.0f);

            ISimulationTickable tickSplit = timerSplit;
            ISimulationTickable tickSingle = timerSingle;

            tickSplit.Tick(0f);
            tickSplit.Tick(-1.0f);
            Assert.AreEqual(0f, timerSplit.Elapsed, 0.0001f);
            Assert.IsTrue(timerSplit.IsRunning);

            for (int i = 0; i < 10; i++)
            {
                tickSplit.Tick(0.5f);
            }
            tickSingle.Tick(5.0f);

            Assert.AreEqual(5.0f, timerSplit.Elapsed, 0.0001f);
            Assert.AreEqual(timerSingle.Elapsed, timerSplit.Elapsed, 0.0001f);
            Assert.AreEqual(0f, timerSplit.Remaining, 0.0001f);
            Assert.AreEqual(1f, timerSplit.NormalizedProgress, 0.0001f);
            Assert.IsTrue(timerSplit.IsCompleted);
            Assert.IsFalse(timerSplit.IsRunning);

            var dayCycle = new DayCycleAggregate(1, 10f);
            dayCycle.TransitionToOpen();
            ISimulationTickable tickDayCycle = dayCycle;
            tickDayCycle.Tick(0f);
            Assert.AreEqual(10f, dayCycle.OperationalTimerRemaining, 0.0001f);
            tickDayCycle.Tick(4f);
            Assert.AreEqual(6f, dayCycle.OperationalTimerRemaining, 0.0001f);

            var patience = new CustomerPatience(2.0f, 100f);
            ISimulationTickable tickPatience = patience;
            tickPatience.Tick(-2f);
            Assert.AreEqual(100f, patience.CurrentPatience, 0.0001f);
            tickPatience.Tick(3.5f);
            Assert.AreEqual(93f, patience.CurrentPatience, 0.0001f);

            var cutter = new LensCutterSession(new TestinaHead(TestinaType.Steel), new StubRandomProvider(99));
            cutter.LoadMaterials("frame_plastic", "lens_clear", materialTier: 1);
            Assert.IsTrue(cutter.StartCut().IsSuccess);
            ISimulationTickable tickCutter = cutter;
            tickCutter.Tick(2.0f);
            Assert.AreEqual(0.5f, cutter.CutProgress, 0.0001f);
            tickCutter.Tick(2.0f);
            Assert.IsTrue(cutter.IsCutComplete);
        }
    }
}
