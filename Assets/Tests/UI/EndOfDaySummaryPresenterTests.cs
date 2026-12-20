using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.UI
{
    public class EndOfDaySummaryPresenterTests
    {
        private sealed class FakeEndOfDaySummaryView : IEndOfDaySummaryView
        {
            public EndOfDaySummaryViewModel LastRendered { get; private set; }
            public int RenderCount { get; private set; }

            public void Render(EndOfDaySummaryViewModel viewModel)
            {
                LastRendered = viewModel;
                RenderCount++;
            }
        }

        private sealed class StubDayCycleRepo : IDayCycleRepository
        {
            private DomainDayCycle _dayCycle;
            public StubDayCycleRepo(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
            public DomainDayCycle GetDayCycle() => _dayCycle;
            public void SaveDayCycle(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
        }

        private sealed class StubWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public StubWalletRepo(Wallet wallet) => _wallet = wallet;
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class StubReputationRepo : IReputationRepository
        {
            private ReputationEngine _rep;
            public StubReputationRepo(ReputationEngine rep) => _rep = rep;
            public ReputationEngine GetReputationEngine() => _rep;
            public void SaveReputationEngine(ReputationEngine rep) => _rep = rep;
        }

        private sealed class StubRivalRepo : IRivalShopRepository
        {
            private RivalShop _rival;
            public StubRivalRepo(RivalShop rival) => _rival = rival;
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rival) => _rival = rival;
        }

        private sealed class StubProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _progression;
            public StubProgressionRepo(ShopProgressionState progression) => _progression = progression;
            public ShopProgressionState GetProgression() => _progression;
            public void SaveProgression(ShopProgressionState state) => _progression = state;
        }

        private static (
            EndOfDaySummaryPresenter presenter,
            FakeEndOfDaySummaryView view,
            DomainDayCycle dayCycle,
            Wallet wallet,
            ReputationEngine rep,
            RivalShop rival,
            ShopProgressionState progression) CreateHarness(Action onDismissed = null)
        {
            CatalogRegistry.ResetToDefaults();
            var dayCycle = new DomainDayCycle(initialDay: 1);
            var wallet = new Wallet();
            var rep = new ReputationEngine();
            var rival = new RivalShop();
            var progression = new ShopProgressionState();
            var view = new FakeEndOfDaySummaryView();

            var presenter = new EndOfDaySummaryPresenter(
                view,
                new StubDayCycleRepo(dayCycle),
                new StubWalletRepo(wallet),
                new StubReputationRepo(rep),
                new StubRivalRepo(rival),
                new StubProgressionRepo(progression),
                onDismissed: onDismissed);

            return (presenter, view, dayCycle, wallet, rep, rival, progression);
        }

        [Test]
        public void Given_EarlyCloseWithTargetMetAndDeferredLevelUp_When_ShowShiftSummaryCalled_Then_PopulatesFinancialsLevelUpAndProjectedRivalStatus()
        {
            var (presenter, view, dayCycle, wallet, rep, _, _) = CreateHarness();

            rep.LoadXP(285);
            presenter.ResetDayTracking(wallet.History.Count, rep.CurrentXP, rep.CurrentLevel);

            dayCycle.SnapshotOpenReputationLevel(rep.CurrentLevel);
            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);

            Assert.IsTrue(wallet.Credit(300.00m, TransactionType.SaleFrame, "Optical sale").IsSuccess);
            Assert.IsTrue(wallet.Credit(25.00m, TransactionType.RepairFee, "Repair fee").IsSuccess);
            Assert.IsTrue(wallet.Credit(15.00m, TransactionType.SaleAccessory, "Impulse cloth").IsSuccess);
            rep.LoadXP(315); // Simulates deferred Lv 2 applied on Night transition

            Assert.IsTrue(dayCycle.TryEarlyClose(
                isRosterFullySpawned: true,
                activeCustomerCount: 0,
                exteriorQueueCount: 0,
                isStationInteractionActive: false).IsSuccess);

            presenter.ShowShiftSummary();

            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(EndOfDaySummaryMode.ShiftSummary, presenter.CurrentMode);
            var vm = view.LastRendered;
            Assert.IsNotNull(vm);
            Assert.IsTrue(vm.IsVisible);
            Assert.AreEqual(UiStringKeys.EndOfDayBadgeEarlyClose, vm.StatusBadgeText);
            Assert.IsTrue(vm.IsSuccessBadge);
            Assert.IsFalse(vm.IsWarningBadge);
            Assert.IsFalse(vm.ShowSavedBadge);
            Assert.IsFalse(vm.ShowLogisticsSection);

            Assert.AreEqual(325.00m, vm.CoreServiceRevenue);
            Assert.AreEqual(15.00m, vm.AncillaryRevenue);
            Assert.IsTrue(vm.IsTargetMet);
            Assert.AreEqual(1, vm.CompletedSalesCount);
            Assert.AreEqual(1, vm.CompletedRepairsCount);
            Assert.AreEqual(30, vm.XpEarned);
            Assert.IsTrue(vm.DidLevelUp);
            StringAssert.Contains("Lv. 1 -> Lv. 2", vm.LevelUpBannerText);
            Assert.AreEqual(UiStringKeys.EndOfDayTargetProjectedMet, vm.RivalSecondaryText);
            Assert.AreEqual(UiStringKeys.EndOfDayContinueToNight, vm.ContinueButtonText);
        }

        [Test]
        public void Given_ForcedClosingCutoffWithWalkouts_When_ShowShiftSummaryCalled_Then_ShowsWarningBadgeWalkoutCountAndBelowTargetProjection()
        {
            var (presenter, view, dayCycle, _, _, _, _) = CreateHarness();

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            presenter.RecordCustomerWalkout();
            presenter.RecordCustomerWalkout();
            presenter.RecordForcedCloseRemainingCustomers(2);

            dayCycle.Tick(DomainDayCycle.TOTAL_OPEN_CUTOFF_SECONDS + 1f, activeCustomerCount: 2);
            Assert.IsTrue(dayCycle.LastCloseWasForcedCutoff);

            presenter.ShowShiftSummary();

            var vm = view.LastRendered;
            Assert.AreEqual(UiStringKeys.EndOfDayBadgeForcedCutoff, vm.StatusBadgeText);
            Assert.IsTrue(vm.IsWarningBadge);
            Assert.IsFalse(vm.IsSuccessBadge);
            Assert.IsFalse(vm.IsTargetMet);
            Assert.AreEqual(2, vm.WalkoutCount);
            Assert.AreEqual("2", vm.WalkoutsText);
            Assert.AreEqual(UiStringKeys.EndOfDayTargetProjectedMissed, vm.RivalSecondaryText);
        }

        [Test]
        public void Given_OvernightSleepResultWithReportLogisticsAndGraffitiAlert_When_ShowOvernightReportCalled_Then_RendersCompleteOvernightSummaryAndResetsDayTracking()
        {
            var (presenter, view, _, wallet, rep, rival, progression) = CreateHarness();

            progression.AddFinancialReport(new DailyFinancialReportRecord(
                day: 1,
                coreServiceRevenue: 310.00m,
                ancillaryRevenue: 20.00m,
                targetGrossRevenue: 290.25m,
                stockProcurementExpenses: 100.00m,
                upgradeAndFixtureExpenses: 50.00m,
                sabotageAndFineExpenses: 0m,
                netProfit: 180.00m,
                completedSalesCount: 3,
                completedRepairsCount: 1,
                xpEarned: 110,
                endingBalance: 430.00m,
                endingCreditDebt: 45.00m));

            var rivalRes = rival.ResolveDailyPerformance(310.00m, 290.25m);
            var sleepResult = new SleepAndAdvanceDayResult(
                completedDay: 1,
                newDay: 2,
                newPhase: DayPhase.Morning,
                safetyEjectionResult: new WorkbenchSafetyResetResult(clearedLenses: 1, clearedFrames: 1),
                bedtimeSweepResult: new WorkbenchSafetyResetResult(0, 0, sweptBoxCount: 2, sweptBoxUnits: 7),
                rivalResolution: rivalRes,
                morningInventoryResult: new MorningTransitionResult(
                    deliveredBoxCount: 1,
                    deliveredTotalUnits: 5,
                    impulseUnitsRefilled: 3,
                    deliveredBoxes: new List<DeliveryBoxManifest>()),
                morningAttackResult: new MorningAttackTurnResult(IncomingAttackType.Graffiti, lastIncomingAttackDay: 2),
                saveMetadata: new SaveSlotMetadata("save_slot_01", "Day 2 - Level 1", 2, 430.00m, 1, 110, DateTime.UtcNow),
                dailyTargetRevenue: 290.25m,
                dailyCoreServiceRevenue: 310.00m);

            presenter.RecordCustomerWalkout();
            presenter.ShowOvernightReport(sleepResult);

            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(EndOfDaySummaryMode.OvernightReport, presenter.CurrentMode);
            var vm = view.LastRendered;
            Assert.AreEqual(1, vm.CompletedDay);
            Assert.AreEqual(2, vm.NextDay);
            Assert.IsTrue(vm.ShowSavedBadge);
            Assert.AreEqual(UiStringKeys.EndOfDayBadgeSaved, vm.SavedBadgeText);
            Assert.AreEqual(310.00m, vm.CoreServiceRevenue);
            Assert.AreEqual(150.00m, vm.TotalExpenses);
            Assert.AreEqual(180.00m, vm.NetProfit);
            Assert.IsTrue(vm.ShowCreditDebtRow);
            Assert.AreEqual("$45.00", vm.CreditDebtText);
            Assert.AreEqual(1, vm.WalkoutCount);
            Assert.IsTrue(vm.ShowLogisticsSection);
            StringAssert.Contains("1 frame(s) & 1 lens(es)", vm.LogisticsSummaryText);
            StringAssert.Contains("2 floor box(es) (7 units)", vm.LogisticsSummaryText);
            StringAssert.Contains("1 box(es) (5 units)", vm.LogisticsSummaryText);
            StringAssert.Contains("3 unit(s)", vm.LogisticsSummaryText);
            Assert.IsTrue(vm.HasRivalAlert);
            Assert.AreEqual(UiStringKeys.EndOfDayAlertGraffiti, vm.RivalAlertText);
            StringAssert.Contains("95%", vm.RivalSummaryText);
            StringAssert.Contains("Start Day 2", vm.ContinueButtonText);

            // Walkout baseline was reset for Day 2
            presenter.ShowShiftSummary();
            Assert.AreEqual(0, view.LastRendered.WalkoutCount);
        }

        [Test]
        public void Given_VisibleSummary_When_HandleEscapeOrDismissCalled_Then_HidesViewAndInvokesDismissCallbackOnce()
        {
            int dismissCount = 0;
            var (presenter, view, dayCycle, _, _, _, _) = CreateHarness(onDismissed: () => dismissCount++);

            Assert.IsFalse(presenter.HandleEscape());

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            presenter.ShowShiftSummary();
            Assert.IsTrue(presenter.IsVisible);

            Assert.IsTrue(presenter.HandleEscape());
            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastRendered.IsVisible);
            Assert.AreEqual(1, dismissCount);

            // Second dismiss is a safe no-op
            presenter.Dismiss();
            Assert.AreEqual(1, dismissCount);
        }
    }
}