using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Economy
{
    public class EconomyBalanceSimulationTests
    {
        private static readonly int[] FixedSeeds = { 42, 1337, 2026, 9001, 31415 };

        private const int StandardDaysPerSeed = 2000;
        private const int RepeatabilityDaysPerSeed = 500;
        private const int FullScaleDaysPerSeed = 15000;

        private const double ServedProbability = 0.95;
        private const double SloppyFitProbability = 0.20;

        private static readonly decimal[] ExpectedTargets =
        {
            290.25m, 537.00m, 725.25m, 1175.25m, 1482.00m, 1905.00m
        };

        private static readonly double[] ExpectedTicketRatios =
        {
            1.000, 1.001, 1.021, 0.969, 0.993, 1.019
        };

        private static readonly double[] ExpectedFullServedHitRates =
        {
            1.000, 0.892, 0.920, 0.718, 0.796, 0.888
        };

        private static readonly double[] ExpectedScenarioHitRates =
        {
            0.807, 0.651, 0.701, 0.509, 0.581, 0.673
        };

        private readonly struct SeedResult
        {
            public readonly int Seed;
            public readonly decimal FullServedRevenueSum;
            public readonly decimal ScenarioRevenueSum;
            public readonly int FullServedHits;
            public readonly int ScenarioHits;
            public readonly double TicketRatio;
            public readonly double FullServedHitRate;
            public readonly double ScenarioHitRate;

            public SeedResult(
                int seed,
                decimal fullServedRevenueSum,
                decimal scenarioRevenueSum,
                int fullServedHits,
                int scenarioHits,
                double ticketRatio,
                double fullServedHitRate,
                double scenarioHitRate)
            {
                Seed = seed;
                FullServedRevenueSum = fullServedRevenueSum;
                ScenarioRevenueSum = scenarioRevenueSum;
                FullServedHits = fullServedHits;
                ScenarioHits = scenarioHits;
                TicketRatio = ticketRatio;
                FullServedHitRate = fullServedHitRate;
                ScenarioHitRate = scenarioHitRate;
            }
        }

        private sealed class LevelSimulationResult
        {
            public int Level { get; }
            public decimal ExpectedGross { get; }
            public decimal TargetGross { get; }
            public decimal FullServedRevenueSum { get; }
            public decimal ScenarioRevenueSum { get; }
            public int FullServedHits { get; }
            public int ScenarioHits { get; }
            public double TicketRatio { get; }
            public double FullServedHitRate { get; }
            public double ScenarioHitRate { get; }
            public double ScenarioHitRateMin { get; }
            public double ScenarioHitRateMax { get; }
            public IReadOnlyList<SeedResult> SeedResults { get; }

            public LevelSimulationResult(
                int level,
                decimal expectedGross,
                decimal targetGross,
                decimal fullServedRevenueSum,
                decimal scenarioRevenueSum,
                int fullServedHits,
                int scenarioHits,
                double ticketRatio,
                double fullServedHitRate,
                double scenarioHitRate,
                double scenarioHitRateMin,
                double scenarioHitRateMax,
                IReadOnlyList<SeedResult> seedResults)
            {
                Level = level;
                ExpectedGross = expectedGross;
                TargetGross = targetGross;
                FullServedRevenueSum = fullServedRevenueSum;
                ScenarioRevenueSum = scenarioRevenueSum;
                FullServedHits = fullServedHits;
                ScenarioHits = scenarioHits;
                TicketRatio = ticketRatio;
                FullServedHitRate = fullServedHitRate;
                ScenarioHitRate = scenarioHitRate;
                ScenarioHitRateMin = scenarioHitRateMin;
                ScenarioHitRateMax = scenarioHitRateMax;
                SeedResults = seedResults;
            }
        }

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

        [Test, Category("Simulation")]
        public void Given_GddBaselineWeightsAndF090_When_MultiSeedSimulationRuns_Then_ReproducesGdd2016TicketRatiosAndHitRates()
        {
            Assert.AreEqual(0.90m, EconomicBalanceModel.TARGET_FACTOR, "GDD §11 / WF-008 TargetFactor F must remain 0.90m.");

            List<LevelSimulationResult> results = RunMultiSeedSimulation(StandardDaysPerSeed);
            LogSimulationSummary("Standard (2,000 days/seed/level = 10,000 days/level)", StandardDaysPerSeed, results);

            for (int i = 0; i < results.Count; i++)
            {
                LevelSimulationResult r = results[i];
                Assert.AreEqual(ExpectedTargets[i], r.TargetGross, $"Lv{r.Level} R_target mismatch.");
                Assert.AreEqual(ExpectedTicketRatios[i], r.TicketRatio, 0.010, $"Lv{r.Level} ticket/expected ratio out of bounds.");
                Assert.AreEqual(ExpectedFullServedHitRates[i], r.FullServedHitRate, 0.020, $"Lv{r.Level} 100%-served hit rate out of bounds.");
                Assert.AreEqual(ExpectedScenarioHitRates[i], r.ScenarioHitRate, 0.020, $"Lv{r.Level} 95%-served + 20%-Sloppy hit rate out of bounds.");
            }

            // Explicitly lock the documented GDD §18 / §20.16 / WF-008 baseline exception for Lv4 & Lv5.
            Assert.Less(results[3].ScenarioHitRate, 0.65, "Lv4 baseline must reproduce the documented WF-008 / GDD §20.16 <65% hit-rate exception (~50.9%).");
            Assert.Less(results[4].ScenarioHitRate, 0.65, "Lv5 baseline must reproduce the documented WF-008 <65% hit-rate exception (~58.1%).");
        }

        [Test, Category("Simulation")]
        public void Given_SameSeeds_When_SimulationExecutedTwice_Then_ResultsAreBitIdentical()
        {
            List<LevelSimulationResult> firstRun = RunMultiSeedSimulation(RepeatabilityDaysPerSeed);
            List<LevelSimulationResult> secondRun = RunMultiSeedSimulation(RepeatabilityDaysPerSeed);

            Assert.AreEqual(firstRun.Count, secondRun.Count);

            for (int i = 0; i < firstRun.Count; i++)
            {
                LevelSimulationResult a = firstRun[i];
                LevelSimulationResult b = secondRun[i];

                Assert.AreEqual(a.Level, b.Level);
                Assert.AreEqual(a.ExpectedGross, b.ExpectedGross);
                Assert.AreEqual(a.TargetGross, b.TargetGross);
                Assert.AreEqual(a.FullServedRevenueSum, b.FullServedRevenueSum);
                Assert.AreEqual(a.ScenarioRevenueSum, b.ScenarioRevenueSum);
                Assert.AreEqual(a.FullServedHits, b.FullServedHits);
                Assert.AreEqual(a.ScenarioHits, b.ScenarioHits);
                Assert.AreEqual(BitConverter.DoubleToInt64Bits(a.TicketRatio), BitConverter.DoubleToInt64Bits(b.TicketRatio));
                Assert.AreEqual(BitConverter.DoubleToInt64Bits(a.FullServedHitRate), BitConverter.DoubleToInt64Bits(b.FullServedHitRate));
                Assert.AreEqual(BitConverter.DoubleToInt64Bits(a.ScenarioHitRate), BitConverter.DoubleToInt64Bits(b.ScenarioHitRate));

                Assert.AreEqual(a.SeedResults.Count, b.SeedResults.Count);
                for (int s = 0; s < a.SeedResults.Count; s++)
                {
                    SeedResult sa = a.SeedResults[s];
                    SeedResult sb = b.SeedResults[s];

                    Assert.AreEqual(sa.Seed, sb.Seed);
                    Assert.AreEqual(sa.FullServedRevenueSum, sb.FullServedRevenueSum);
                    Assert.AreEqual(sa.ScenarioRevenueSum, sb.ScenarioRevenueSum);
                    Assert.AreEqual(sa.FullServedHits, sb.FullServedHits);
                    Assert.AreEqual(sa.ScenarioHits, sb.ScenarioHits);
                    Assert.AreEqual(BitConverter.DoubleToInt64Bits(sa.TicketRatio), BitConverter.DoubleToInt64Bits(sb.TicketRatio));
                    Assert.AreEqual(BitConverter.DoubleToInt64Bits(sa.FullServedHitRate), BitConverter.DoubleToInt64Bits(sb.FullServedHitRate));
                    Assert.AreEqual(BitConverter.DoubleToInt64Bits(sa.ScenarioHitRate), BitConverter.DoubleToInt64Bits(sb.ScenarioHitRate));
                }
            }
        }

        [Test, Explicit("Full 75,000-day/level WF-008 verification; run explicitly when auditing balance changes."), Category("Simulation")]
        public void Given_GddBaselineWeightsAndF090_When_FullScale15000DaySimulationRuns_Then_MatchesWf008BaselineWithinTightBounds()
        {
            Assert.AreEqual(0.90m, EconomicBalanceModel.TARGET_FACTOR, "GDD §11 / WF-008 TargetFactor F must remain 0.90m.");

            List<LevelSimulationResult> results = RunMultiSeedSimulation(FullScaleDaysPerSeed);
            LogSimulationSummary("Full-Scale (15,000 days/seed/level = 75,000 days/level)", FullScaleDaysPerSeed, results);

            for (int i = 0; i < results.Count; i++)
            {
                LevelSimulationResult r = results[i];
                Assert.AreEqual(ExpectedTargets[i], r.TargetGross, $"Lv{r.Level} R_target mismatch.");
                Assert.AreEqual(ExpectedTicketRatios[i], r.TicketRatio, 0.005, $"Lv{r.Level} full-scale ticket/expected ratio out of bounds.");
                Assert.AreEqual(ExpectedFullServedHitRates[i], r.FullServedHitRate, 0.010, $"Lv{r.Level} full-scale 100%-served hit rate out of bounds.");
                Assert.AreEqual(ExpectedScenarioHitRates[i], r.ScenarioHitRate, 0.010, $"Lv{r.Level} full-scale 95%-served + 20%-Sloppy hit rate out of bounds.");
            }

            Assert.Less(results[3].ScenarioHitRate, 0.65, "Lv4 full-scale baseline must reproduce the documented WF-008 / GDD §20.16 <65% hit-rate exception (~50.9%).");
            Assert.Less(results[4].ScenarioHitRate, 0.65, "Lv5 full-scale baseline must reproduce the documented WF-008 <65% hit-rate exception (~58.1%).");
        }

        private static List<LevelSimulationResult> RunMultiSeedSimulation(int daysPerSeed)
        {
            ICatalogProvider catalog = InMemoryCatalogProvider.CreateDefault();
            var pricing = new PricingMatrix(catalog);
            var levelResults = new List<LevelSimulationResult>(ReputationEngine.MAX_LEVEL);

            for (int level = 1; level <= ReputationEngine.MAX_LEVEL; level++)
            {
                levelResults.Add(RunLevelSimulation(catalog, pricing, level, daysPerSeed));
            }

            return levelResults;
        }

        public static string FormatLevelSimulationReport(int level, int daysPerSeed)
        {
            CatalogRegistry.ResetToDefaults();
            ICatalogProvider catalog = InMemoryCatalogProvider.CreateDefault();
            var pricing = new PricingMatrix(catalog);
            LevelSimulationResult r = RunLevelSimulation(catalog, pricing, level, daysPerSeed);
            return string.Format(
                CultureInfo.InvariantCulture,
                "Lv{0}: R_target=${1:0.00} | R_expected=${2:0.00} | Ticket/Exp={3:0.0000} | 100%-Served={4:P2} | 95%+20%Sloppy={5:P2} [{6:P2}-{7:P2}]",
                r.Level,
                r.TargetGross,
                r.ExpectedGross,
                r.TicketRatio,
                r.FullServedHitRate,
                r.ScenarioHitRate,
                r.ScenarioHitRateMin,
                r.ScenarioHitRateMax);
        }

        private static LevelSimulationResult RunLevelSimulation(
            ICatalogProvider catalog,
            PricingMatrix pricing,
            int level,
            int daysPerSeed)
        {
            (int opticalCount, int repairCount) = EconomicBalanceModel.GetBaselineRosterCounts(level);
            decimal expectedGross = EconomicBalanceModel.CalculateExpectedGrossRevenue(level, opticalCount, repairCount, catalog);
            decimal targetGross = EconomicBalanceModel.CalculateTargetGrossRevenue(level, opticalCount, repairCount, catalog);

            decimal totalFullServedRevenue = 0m;
            decimal totalScenarioRevenue = 0m;
            int totalFullServedHits = 0;
            int totalScenarioHits = 0;
            double minSeedScenarioHitRate = double.MaxValue;
            double maxSeedScenarioHitRate = double.MinValue;
            var seedResults = new List<SeedResult>(FixedSeeds.Length);

            for (int s = 0; s < FixedSeeds.Length; s++)
            {
                int seed = FixedSeeds[s];
                IRandomProvider rng = new DefaultRandomProvider(seed + level * 100);

                decimal seedFullServedRevenue = 0m;
                decimal seedScenarioRevenue = 0m;
                int seedFullServedHits = 0;
                int seedScenarioHits = 0;

                for (int day = 0; day < daysPerSeed; day++)
                {
                    decimal dayFullOptical = 0m;
                    decimal dayScenarioOptical = 0m;

                    for (int i = 0; i < opticalCount; i++)
                    {
                        CustomerArchetype archetype = CustomerGenerator.RollArchetype(level, rng);
                        bool rolled = CustomerGenerator.TryRollOpticalSkus(
                            archetype.Type,
                            level,
                            rng,
                            catalog,
                            getOnHandStock: null,
                            out string frameId,
                            out string lensId);

                        Assert.IsTrue(rolled, $"Failed to roll optical SKUs at Lv{level} for archetype {archetype.Type}.");
                        Assert.IsTrue(catalog.TryGetItem(frameId, out ProductItem frame), $"Missing frame '{frameId}' in catalog.");
                        Assert.IsTrue(catalog.TryGetItem(lensId, out ProductItem lens), $"Missing lens '{lensId}' in catalog.");

                        decimal pSug = frame.SuggestedRetail + lens.SuggestedRetail;
                        decimal pConfigured = pricing.GetPrice(frameId) + pricing.GetPrice(lensId);
                        decimal pWholesale = frame.BaseCost + lens.BaseCost;

                        dayFullOptical += pConfigured;

                        if (rng.NextDouble() < ServedProbability)
                        {
                            bool isSloppy = rng.NextDouble() < SloppyFitProbability;
                            decimal opticalPaid = isSloppy
                                ? ApplySloppyFitDiscount(pConfigured, pSug, pWholesale)
                                : pConfigured;
                            dayScenarioOptical += opticalPaid;
                        }
                    }

                    decimal dayFullRepair = 0m;
                    decimal dayScenarioRepair = 0m;

                    for (int i = 0; i < repairCount; i++)
                    {
                        int repairIndex = CustomerGenerator.RollRepairTaskIndex(level, rng);
                        decimal fee = GetBaseRepairFee(repairIndex);

                        dayFullRepair += fee;
                        if (rng.NextDouble() < ServedProbability)
                        {
                            dayScenarioRepair += fee;
                        }
                    }

                    decimal dayFullCore = EconomicBalanceModel.CalculateCoreServiceRevenue(dayFullOptical, dayFullRepair);
                    decimal dayScenarioCore = EconomicBalanceModel.CalculateCoreServiceRevenue(dayScenarioOptical, dayScenarioRepair);

                    seedFullServedRevenue += dayFullCore;
                    seedScenarioRevenue += dayScenarioCore;

                    if (EconomicBalanceModel.MeetsTargetGrossRevenue(dayFullCore, targetGross))
                    {
                        seedFullServedHits++;
                    }

                    if (EconomicBalanceModel.MeetsTargetGrossRevenue(dayScenarioCore, targetGross))
                    {
                        seedScenarioHits++;
                    }
                }

                double seedTicketRatio = (double)(seedFullServedRevenue / (daysPerSeed * expectedGross));
                double seedFullServedHitRate = (double)seedFullServedHits / daysPerSeed;
                double seedScenarioHitRate = (double)seedScenarioHits / daysPerSeed;

                if (seedScenarioHitRate < minSeedScenarioHitRate) minSeedScenarioHitRate = seedScenarioHitRate;
                if (seedScenarioHitRate > maxSeedScenarioHitRate) maxSeedScenarioHitRate = seedScenarioHitRate;

                seedResults.Add(new SeedResult(
                    seed,
                    seedFullServedRevenue,
                    seedScenarioRevenue,
                    seedFullServedHits,
                    seedScenarioHits,
                    seedTicketRatio,
                    seedFullServedHitRate,
                    seedScenarioHitRate));

                totalFullServedRevenue += seedFullServedRevenue;
                totalScenarioRevenue += seedScenarioRevenue;
                totalFullServedHits += seedFullServedHits;
                totalScenarioHits += seedScenarioHits;
            }

            int totalDays = daysPerSeed * FixedSeeds.Length;
            double ticketRatio = (double)(totalFullServedRevenue / (totalDays * expectedGross));
            double fullServedHitRate = (double)totalFullServedHits / totalDays;
            double scenarioHitRate = (double)totalScenarioHits / totalDays;

            return new LevelSimulationResult(
                level,
                expectedGross,
                targetGross,
                totalFullServedRevenue,
                totalScenarioRevenue,
                totalFullServedHits,
                totalScenarioHits,
                ticketRatio,
                fullServedHitRate,
                scenarioHitRate,
                minSeedScenarioHitRate,
                maxSeedScenarioHitRate,
                seedResults);
        }

        private static decimal ApplySloppyFitDiscount(decimal pConfigured, decimal pSug, decimal pWholesale)
        {
            decimal discounted = pConfigured <= pSug
                ? pConfigured - (0.10m * pSug)
                : 0.90m * pConfigured;

            return Math.Max(pWholesale, discounted);
        }

        private static decimal GetBaseRepairFee(int repairIndex)
        {
            switch (repairIndex)
            {
                case 0: return EconomicBalanceModel.REPAIR_FEE_LOOSE_SCREW;
                case 1: return EconomicBalanceModel.REPAIR_FEE_BENT_FRAME;
                case 2: return EconomicBalanceModel.REPAIR_FEE_BROKEN_ARM;
                default: throw new ArgumentOutOfRangeException(nameof(repairIndex), repairIndex, "Invalid repair task index.");
            }
        }

        private static void LogSimulationSummary(string label, int daysPerSeed, IReadOnlyList<LevelSimulationResult> results)
        {
            TestContext.Out.WriteLine($"[IMP-008] {label} | Seeds: {{{string.Join(", ", FixedSeeds)}}} | daysPerSeed={daysPerSeed}");
            for (int i = 0; i < results.Count; i++)
            {
                LevelSimulationResult r = results[i];
                TestContext.Out.WriteLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "  Lv{0}: R_target=${1:0.00} | Ticket/Exp={2:0.000} | 100%-Served={3:P1} | 95%+20%Sloppy={4:P1} [{5:P1}–{6:P1}]",
                    r.Level,
                    r.TargetGross,
                    r.TicketRatio,
                    r.FullServedHitRate,
                    r.ScenarioHitRate,
                    r.ScenarioHitRateMin,
                    r.ScenarioHitRateMax));
            }
        }
    }
}
