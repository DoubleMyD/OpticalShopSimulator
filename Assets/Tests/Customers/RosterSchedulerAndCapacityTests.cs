using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Customers
{
    public class RosterSchedulerAndCapacityTests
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
        public void Given_RepLevel1To6_When_RosterGenerated_Then_TotalAndRepairCountsMatchGddWithin450s()
        {
            int[] expectedTotal = { 5, 7, 9, 11, 13, 16 };
            int[] expectedRepair = { 1, 1, 2, 2, 3, 3 };

            for (int level = 1; level <= ReputationEngine.MAX_LEVEL; level++)
            {
                var schedulerA = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: level, new DefaultRandomProvider(500 + level));
                var schedulerB = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: level, new DefaultRandomProvider(500 + level));

                Assert.AreEqual(expectedTotal[level - 1], schedulerA.BaselineTotalCount, $"Level {level} N_base mismatch.");
                Assert.AreEqual(expectedRepair[level - 1], schedulerA.BaselineRepairCount, $"Level {level} N_repair_base mismatch.");
                Assert.AreEqual(expectedTotal[level - 1] - expectedRepair[level - 1], schedulerA.BaselineOpticalCount, $"Level {level} N_optical_base mismatch.");
                Assert.AreEqual(expectedTotal[level - 1], schedulerA.Entries.Count);

                int repairCount = 0;
                for (int i = 0; i < schedulerA.Entries.Count; i++)
                {
                    var entry = schedulerA.Entries[i];
                    Assert.AreEqual(schedulerB.Entries[i].ScheduledTimeSeconds, entry.ScheduledTimeSeconds, 0.0001f);
                    Assert.AreEqual(schedulerB.Entries[i].RequestType, entry.RequestType);
                    Assert.GreaterOrEqual(entry.ScheduledTimeSeconds, 0f);
                    Assert.LessOrEqual(entry.ScheduledTimeSeconds, DailyRosterScheduler.MAX_SPAWN_WINDOW_SECONDS + 0.0001f);

                    if (i > 0)
                    {
                        float gap = entry.ScheduledTimeSeconds - schedulerA.Entries[i - 1].ScheduledTimeSeconds;
                        Assert.GreaterOrEqual(gap, DailyRosterScheduler.MIN_SPAWN_GAP_SECONDS - 0.001f, $"Level {level} gap < 6s at index {i}.");
                    }

                    if (entry.RequestType == CustomerRequestType.GlassesRepair)
                        repairCount++;
                }

                Assert.AreEqual(expectedRepair[level - 1], repairCount, $"Level {level} actual repair entry count mismatch.");
            }
        }

        [Test]
        public void Given_Day1_When_ClockAdvances_Then_ScriptedFirst3CustomersFollowTriggers()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var rng = new DefaultRandomProvider(42);

            // Part A: Fallback timestamps (10s / 90s / 180s) + C4-C5 in [240s, 450s]
            var fallbackScheduler = new DailyRosterScheduler(dayNumber: 1, snapshottedRepLevel: 1, rng);
            Assert.AreEqual(5, fallbackScheduler.Entries.Count);
            Assert.GreaterOrEqual(fallbackScheduler.Entries[3].ScheduledTimeSeconds, 240f);
            Assert.LessOrEqual(fallbackScheduler.Entries[4].ScheduledTimeSeconds, 450f);

            // Before 10s -> nothing spawns
            Assert.AreEqual(0, fallbackScheduler.Tick(9.5f, hasActiveRepairCustomer: false).Count);

            // At 10s -> C1 (Standard Repair LooseScrew, no impulse)
            var due1 = fallbackScheduler.Tick(0.5f, hasActiveRepairCustomer: false);
            Assert.AreEqual(1, due1.Count);
            Assert.AreEqual(1, due1[0].ScriptedSlotNumber);
            var c1 = CustomerGenerator.GenerateFromRosterEntry(due1[0], 1, rng, catalog);
            Assert.AreEqual(CustomerArchetypeType.Standard, c1.Archetype.Type);
            Assert.AreEqual(CustomerRequestType.GlassesRepair, c1.OrderRequest.RequestType);
            Assert.AreEqual(0, c1.OrderRequest.RepairTaskIndex);
            Assert.AreEqual(ImpulseOverrideMode.Disabled, c1.OrderRequest.ImpulseOverride);
            Assert.IsFalse(c1.IsImpulseEligible);
            Assert.AreEqual(0f, c1.GetImpulsePurchaseChance(isPerfectFit: false));

            // Advance to 89.5s without WaitingForRepair -> C2 has not spawned yet
            Assert.AreEqual(0, fallbackScheduler.Tick(79.5f, hasActiveRepairCustomer: true).Count);

            // At 90s -> C2 (Standard Optical, Sphere-only, forced Fair Price & Cash, no impulse)
            var due2 = fallbackScheduler.Tick(0.5f, hasActiveRepairCustomer: true);
            Assert.AreEqual(1, due2.Count);
            Assert.AreEqual(2, due2[0].ScriptedSlotNumber);
            var c2 = CustomerGenerator.GenerateFromRosterEntry(due2[0], 1, rng, catalog, deferOrderUntilFrontDesk: false);
            Assert.AreEqual(CustomerArchetypeType.Standard, c2.Archetype.Type);
            Assert.AreEqual(CustomerRequestType.PrescriptionGlasses, c2.OrderRequest.RequestType);
            Assert.IsTrue(c2.OrderRequest.ForceFairPrice);
            Assert.AreEqual(ForcedPaymentMethod.Cash, c2.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.Disabled, c2.OrderRequest.ImpulseOverride);
            Assert.AreEqual(0f, c2.Prescription.CylinderOD);
            Assert.AreEqual(0f, c2.Prescription.CylinderOS);
            Assert.IsFalse(c2.IsImpulseEligible);
            Assert.AreEqual(0f, c2.GetImpulsePurchaseChance(isPerfectFit: true));
            // Even if player hiked prices above BudgetMax, C2 is forced to FairPrice
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, c2.EvaluatePriceAtDesk(500m, 500m, 0m, catalog));

            // At 180s -> C3 (Standard Optical, forced Fair Price, guaranteed impulse, forced Card/POS)
            Assert.AreEqual(0, fallbackScheduler.Tick(89.5f, hasActiveRepairCustomer: false).Count);
            var due3 = fallbackScheduler.Tick(0.5f, hasActiveRepairCustomer: false);
            Assert.AreEqual(1, due3.Count);
            Assert.AreEqual(3, due3[0].ScriptedSlotNumber);
            var c3 = CustomerGenerator.GenerateFromRosterEntry(due3[0], 1, rng, catalog, deferOrderUntilFrontDesk: false);
            Assert.AreEqual(CustomerArchetypeType.Standard, c3.Archetype.Type);
            Assert.IsTrue(c3.OrderRequest.ForceFairPrice);
            Assert.AreEqual(ForcedPaymentMethod.CardPos, c3.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.GuaranteedIfInStock, c3.OrderRequest.ImpulseOverride);
            Assert.AreEqual(1.0f, c3.GetImpulsePurchaseChance(isPerfectFit: false));
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, c3.EvaluatePriceAtDesk(500m, 500m, 0m, catalog));

            // C4-C5 spawn within [240s, 450s]
            var spawnedTail = new List<ScheduledCustomerEntry>();
            for (int sec = 181; sec <= 450; sec++)
            {
                var due = fallbackScheduler.Tick(1f, hasActiveRepairCustomer: false);
                for (int i = 0; i < due.Count; i++)
                {
                    spawnedTail.Add(due[i]);
                }
            }
            Assert.AreEqual(2, spawnedTail.Count);
            Assert.AreEqual(3, spawnedTail[0].Index);
            Assert.AreEqual(4, spawnedTail[1].Index);

            // Part B: Early trigger progression (C1 -> WaitingForRepair triggers C2; C2 -> WaitingForGlasses triggers C3)
            var earlyScheduler = new DailyRosterScheduler(dayNumber: 1, snapshottedRepLevel: 1, new DefaultRandomProvider(77));
            var earlyC1Due = earlyScheduler.Tick(10f, hasActiveRepairCustomer: false);
            Assert.AreEqual(1, earlyC1Due.Count);
            var earlyC1 = CustomerGenerator.GenerateFromRosterEntry(earlyC1Due[0], 1, new DefaultRandomProvider(78), catalog);
            earlyC1.TransitionTo(CustomerStateId.WaitingForRepair);
            earlyScheduler.NotifyCustomerStateChanged(earlyC1);

            var earlyC2Due = earlyScheduler.Tick(1f, hasActiveRepairCustomer: true); // t = 11s (< 90s)
            Assert.AreEqual(1, earlyC2Due.Count, "C2 must spawn early when C1 enters WaitingForRepairState.");
            Assert.AreEqual(2, earlyC2Due[0].ScriptedSlotNumber);

            var earlyC2 = CustomerGenerator.GenerateFromRosterEntry(earlyC2Due[0], 1, new DefaultRandomProvider(79), catalog, deferOrderUntilFrontDesk: false);
            earlyC2.TransitionTo(CustomerStateId.WaitingForGlasses);
            earlyScheduler.NotifyCustomerStateChanged(earlyC2);

            var earlyC3Due = earlyScheduler.Tick(1f, hasActiveRepairCustomer: false); // t = 12s (< 180s)
            Assert.AreEqual(1, earlyC3Due.Count, "C3 must spawn early when C2 enters WaitingForGlassesState.");
            Assert.AreEqual(3, earlyC3Due[0].ScriptedSlotNumber);
        }

        [Test]
        public void Given_PromoterActive_When_RosterTicked_Then_Keeps70PercentOpticalAndAllRepairs()
        {
            for (int level = 1; level <= ReputationEngine.MAX_LEVEL; level++)
            {
                var scheduler = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: level, new DefaultRandomProvider(1000 + level), promoterInitiallyActive: true);
                int expectedOpticalKept = (int)Math.Round(scheduler.BaselineOpticalCount * 0.70, MidpointRounding.AwayFromZero);

                for (int sec = 0; sec < 460; sec++)
                {
                    scheduler.Tick(1f, hasActiveRepairCustomer: false);
                }

                Assert.AreEqual(expectedOpticalKept, scheduler.ActualSpawnedOpticalCount, $"Level {level} optical count with Promoter active must be round(0.70 * {scheduler.BaselineOpticalCount}).");
                Assert.AreEqual(scheduler.BaselineRepairCount, scheduler.ActualSpawnedRepairCount, $"Level {level} repairs must never be suppressed by Promoter.");
            }

            // Mid-day dismissal restores remaining future optical entries without removing already-spawned customers
            var midDayScheduler = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: 4, new DefaultRandomProvider(333), promoterInitiallyActive: true);
            int suppressedBeforeDismissal = midDayScheduler.SuppressedOpticalCount;
            Assert.AreEqual(3, suppressedBeforeDismissal); // Lv4: 9 optical -> keep 6, suppress 3

            // Advance to 150s while promoter is active
            for (int sec = 0; sec < 150; sec++)
            {
                midDayScheduler.Tick(1f, hasActiveRepairCustomer: false);
            }
            int spawnedAt150 = midDayScheduler.ActualSpawnedOpticalCount + midDayScheduler.ActualSpawnedRepairCount;
            Assert.Greater(spawnedAt150, 0);

            // Dismiss promoter (e.g. 3 Super Deals or $100 Shady Contact)
            midDayScheduler.SetPromoterActive(false);

            // Finish spawning up to 460s
            for (int sec = 150; sec < 460; sec++)
            {
                midDayScheduler.Tick(1f, hasActiveRepairCustomer: false);
            }

            // Future suppressed optical entries (>150s) were restored, so more than 6 optical customers spawned
            Assert.Greater(midDayScheduler.ActualSpawnedOpticalCount, 6);
            Assert.AreEqual(midDayScheduler.BaselineRepairCount, midDayScheduler.ActualSpawnedRepairCount);
        }

        [Test]
        public void Given_ActiveRepairCustomer_When_NextRepairDue_Then_HeldUntilCompleteOrDroppedAt480s()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();

            // Case 1: 2nd repair held while 1st repair is active, then spawns once 1st completes before 480s
            var heldScheduler = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: 3, new DefaultRandomProvider(88));
            Assert.AreEqual(2, heldScheduler.BaselineRepairCount);

            bool firstRepairActive = false;
            int repairsSpawned = 0;
            float secondRepairHeldAt = -1f;

            for (int sec = 0; sec < 460; sec++)
            {
                var due = heldScheduler.Tick(1f, hasActiveRepairCustomer: firstRepairActive);
                for (int i = 0; i < due.Count; i++)
                {
                    if (due[i].RequestType == CustomerRequestType.GlassesRepair)
                    {
                        repairsSpawned++;
                        if (repairsSpawned == 1)
                        {
                            firstRepairActive = true; // Keep active across 2nd repair due time
                        }
                    }
                }

                if (firstRepairActive && secondRepairHeldAt < 0f)
                {
                    for (int i = 0; i < heldScheduler.Entries.Count; i++)
                    {
                        if (heldScheduler.Entries[i].Status == RosterEntryStatus.HeldForRepairCap)
                        {
                            secondRepairHeldAt = heldScheduler.ElapsedTime;
                            break;
                        }
                    }
                }
            }

            Assert.Greater(secondRepairHeldAt, 0f, "2nd due repair must transition to HeldForRepairCap while 1st repair is active.");
            Assert.AreEqual(1, heldScheduler.ActualSpawnedRepairCount);

            // Release 1st repair at t = 461s (still < 480s) -> 2nd repair spawns immediately
            var releasedDue = heldScheduler.Tick(1f, hasActiveRepairCustomer: false);
            Assert.AreEqual(1, releasedDue.Count);
            Assert.AreEqual(CustomerRequestType.GlassesRepair, releasedDue[0].RequestType);
            Assert.AreEqual(2, heldScheduler.ActualSpawnedRepairCount);

            // Case 2: 2nd repair stays blocked past 480s -> dropped with 0 penalty and reflected in R_target
            var droppedScheduler = new DailyRosterScheduler(dayNumber: 2, snapshottedRepLevel: 3, new DefaultRandomProvider(88));
            bool activeForever = false;
            for (int sec = 0; sec < 480; sec++)
            {
                var due = droppedScheduler.Tick(1f, hasActiveRepairCustomer: activeForever);
                for (int i = 0; i < due.Count; i++)
                {
                    if (due[i].RequestType == CustomerRequestType.GlassesRepair)
                    {
                        activeForever = true;
                    }
                }
            }

            Assert.IsTrue(droppedScheduler.IsServiceWindowClosed);
            Assert.AreEqual(1, droppedScheduler.ActualSpawnedRepairCount);
            Assert.AreEqual(1, droppedScheduler.DroppedRepairCount);

            decimal baselineRTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(3, catalog);
            decimal actualRTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(
                3,
                droppedScheduler.ActualSpawnedOpticalCount,
                droppedScheduler.ActualSpawnedRepairCount,
                catalog);
            Assert.Less(actualRTarget, baselineRTarget, "R_target must exclude dropped repair entries at 480s.");
            Assert.AreEqual(
                Math.Round(0.90m * ((7m * EconomicBalanceModel.CalculateMeanOpticalRetail(3, catalog)) + (1m * EconomicBalanceModel.CalculateMeanRepairFee(3))), 2, MidpointRounding.AwayFromZero),
                actualRTarget);
        }

        [Test]
        public void Given_SeatingExpansions0To2_When_ShopCapacityTracked_Then_Enforces4To6To8CapFifoOverflowAndStandAside()
        {
            var tracker = new ShopCapacityTracker(purchasedSeatingExpansions: 0);
            Assert.AreEqual(4, tracker.StoreCap);
            Assert.AreEqual(2, tracker.WaitingSeatCapacity);

            var c1 = Guid.NewGuid();
            var c2 = Guid.NewGuid();
            var c3 = Guid.NewGuid();
            var c4 = Guid.NewGuid();
            var c5 = Guid.NewGuid();
            var c6 = Guid.NewGuid();

            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.RegisterArrival(c1));
            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.RegisterArrival(c2));
            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.RegisterArrival(c3));
            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.RegisterArrival(c4));
            Assert.AreEqual(CustomerOccupancyLocation.ExteriorQueue, tracker.RegisterArrival(c5));
            Assert.AreEqual(CustomerOccupancyLocation.ExteriorQueue, tracker.RegisterArrival(c6));

            Assert.AreEqual(4, tracker.InteriorCount);
            Assert.AreEqual(2, tracker.ExteriorQueueCount);

            // Exclusive resources: 1 Counter, 1 ExamChair, 2 WaitingSeats
            Assert.IsTrue(tracker.TryAcquireResource(c1, ShopResourceType.Counter));
            Assert.IsFalse(tracker.TryAcquireResource(c2, ShopResourceType.Counter, CustomerStateId.AtFrontDesk), "Second customer must stand aside in interior lobby when Counter is occupied.");
            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.GetCustomerLocation(c2));
            Assert.IsTrue(tracker.TryGetStandAsideTarget(c2, out var target) && target == CustomerStateId.AtFrontDesk);

            Assert.IsTrue(tracker.TryAcquireResource(c1, ShopResourceType.ExamChair), "Moving c1 to ExamChair must release Counter.");
            Assert.IsNull(tracker.CounterOccupantId);
            Assert.IsTrue(tracker.TryAcquireResource(c2, ShopResourceType.Counter), "c2 can now take freed Counter.");

            // Waiting seats at base (2 seats)
            Assert.IsTrue(tracker.TryAcquireResource(c3, ShopResourceType.WaitingSeat));
            Assert.IsTrue(tracker.TryAcquireResource(c4, ShopResourceType.WaitingSeat));
            Assert.IsFalse(tracker.TryAcquireResource(c1, ShopResourceType.WaitingSeat, CustomerStateId.WaitingForGlasses), "3rd waiting customer must stand aside inside until a seat opens.");

            // Departing c3 promotes c5 (FIFO head) into interior
            Guid? promoted = tracker.ReleaseCustomer(c3);
            Assert.AreEqual(c5, promoted);
            Assert.AreEqual(4, tracker.InteriorCount);
            Assert.AreEqual(1, tracker.ExteriorQueueCount);
            Assert.AreEqual(CustomerOccupancyLocation.InteriorStandAside, tracker.GetCustomerLocation(c5));

            // Lounge expansion (+2 seats -> StoreCap 6) promotes c6 immediately
            var promotedOnExpansion1 = tracker.SetPurchasedSeatingExpansions(1);
            Assert.AreEqual(6, tracker.StoreCap);
            Assert.AreEqual(4, tracker.WaitingSeatCapacity);
            Assert.AreEqual(1, promotedOnExpansion1.Count);
            Assert.AreEqual(c6, promotedOnExpansion1[0]);
            Assert.AreEqual(5, tracker.InteriorCount);
            Assert.AreEqual(0, tracker.ExteriorQueueCount);

            // Luxury Sofa expansion (+2 seats -> StoreCap 8) and clamping > 2
            tracker.SetPurchasedSeatingExpansions(2);
            Assert.AreEqual(8, tracker.StoreCap);
            Assert.AreEqual(6, tracker.WaitingSeatCapacity);

            tracker.SetPurchasedSeatingExpansions(5);
            Assert.AreEqual(8, tracker.StoreCap);
            Assert.AreEqual(2, tracker.PurchasedSeatingExpansions);
        }
    }
}
