using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.UI
{
    public class BuyoutEndingPresenterTests
    {
        [Test]
        public void Given_CareerHistoryAndIntradaySales_When_ShowVictorySequenceCalled_Then_ComputesAccurateCareerStatsAndShowsOnce()
        {
            var (presenter, view, dayCycle, wallet, rep, progression) = CreateHarness();

            // Advance to Day 4
            AdvanceDays(dayCycle, 3);
            Assert.AreEqual(4, dayCycle.CurrentDay);

            // Historical revenue across Days 1..3: (300 + 40) + (550 + 60) + (750 + 100) = 1800.00
            progression.AddFinancialReport(new DailyFinancialReportRecord(1, 300.00m, 40.00m, 290.25m, 100m, 0m, 0m, 240m, 4, 1, 80, 490m, 0m));
            progression.AddFinancialReport(new DailyFinancialReportRecord(2, 550.00m, 60.00m, 537.00m, 200m, 0m, 0m, 410m, 6, 1, 120, 900m, 0m));
            progression.AddFinancialReport(new DailyFinancialReportRecord(3, 750.00m, 100.00m, 725.25m, 250m, 0m, 0m, 600m, 7, 2, 160, 1500m, 0m));
            progression.SetLifetimePerfectFitCount(14);

            // Wallet already has earlier transactions before Day 4 baseline
            Assert.IsTrue(wallet.Credit(999.00m, TransactionType.SaleFrame, "Prior day tx already in report history").IsSuccess);
            presenter.SyncCurrentDayWalletBaseline();

            // Day 4 intraday revenue: +120.00 + 30.00 = +150.00 (debit for buyout should NOT subtract from revenue)
            Assert.IsTrue(wallet.Credit(120.00m, TransactionType.SaleFrame, "Day 4 sale").IsSuccess);
            Assert.IsTrue(wallet.Credit(30.00m, TransactionType.TipPerfectFit, "Day 4 tip").IsSuccess);
            wallet.LoadBalance(15000.00m, 0m);
            Assert.IsTrue(wallet.Debit(10000.00m, TransactionType.CommercialBuyoutDeed, "Buyout").IsSuccess);

            rep.LoadXP(ReputationEngine.Levels[ReputationEngine.MAX_LEVEL - 1].XPRequired);

            var vm = presenter.ShowVictorySequence();

            Assert.IsTrue(presenter.IsVisible);
            Assert.IsTrue(presenter.HasShownEnding);
            Assert.IsTrue(vm.IsVisible);
            Assert.AreEqual(4, vm.DaysPlayed);
            Assert.AreEqual("4 Days", vm.DaysPlayedText);
            Assert.AreEqual(1950.00m, vm.TotalRevenue);
            Assert.AreEqual("$1,950.00", vm.TotalRevenueText);
            Assert.AreEqual(14, vm.PerfectFitCount);
            Assert.AreEqual("14", vm.PerfectFitCountText);
            Assert.AreEqual(6, vm.ReputationLevel);
            Assert.AreEqual("Lv. 6 — Urban Flagship", vm.ReputationText);
            Assert.AreEqual(5000.00m, vm.FinalCashBalance);
            Assert.AreEqual("$5,000.00", vm.FinalCashText);
            Assert.AreEqual(UiStringKeys.BuyoutEndingTitle, vm.TitleText);
            Assert.AreEqual(UiStringKeys.BuyoutEndingContinueFreePlayButton, vm.ContinueFreePlayButtonText);
            Assert.AreEqual(UiStringKeys.BuyoutEndingReturnToMenuButton, vm.ReturnToMenuButtonText);

            // Dismiss and verify one-shot guard prevents automatic re-opening without force
            presenter.ContinueInFreePlay();
            Assert.IsFalse(presenter.IsVisible);

            int rendersBefore = view.RenderCount;
            presenter.ShowVictorySequence();
            Assert.IsFalse(presenter.IsVisible);
            Assert.AreEqual(rendersBefore, view.RenderCount);
        }

        [Test]
        public void Given_VisibleEnding_When_ContinueFreePlayOrEscapeTriggered_Then_HidesAndInvokesContinueCallback()
        {
            int continueCount = 0;
            int menuCount = 0;
            var (presenter, view, _, _, _, _) = CreateHarness(
                onContinueFreePlay: () => continueCount++,
                onReturnToMenu: () => menuCount++);

            Assert.IsFalse(presenter.HandleEscape());

            presenter.ShowVictorySequence();
            Assert.IsTrue(presenter.IsVisible);

            // [Esc] maps to default action: Continue in Free Play (GDD §20.13)
            Assert.IsTrue(presenter.HandleEscape());
            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastRendered.IsVisible);
            Assert.AreEqual(1, continueCount);
            Assert.AreEqual(0, menuCount);

            // Forced re-open + explicit Continue button
            presenter.ShowVictorySequence(force: true);
            Assert.IsTrue(presenter.IsVisible);
            presenter.ContinueInFreePlay();
            Assert.IsFalse(presenter.IsVisible);
            Assert.AreEqual(2, continueCount);
            Assert.AreEqual(0, menuCount);
        }

        [Test]
        public void Given_VisibleEnding_When_ReturnToMenuTriggered_Then_HidesAndInvokesMenuCallback()
        {
            int continueCount = 0;
            int menuCount = 0;
            var (presenter, view, _, _, _, _) = CreateHarness(
                onContinueFreePlay: () => continueCount++,
                onReturnToMenu: () => menuCount++);

            presenter.ShowVictorySequence();
            Assert.IsTrue(presenter.IsVisible);

            presenter.ReturnToMenu();

            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastRendered.IsVisible);
            Assert.AreEqual(0, continueCount);
            Assert.AreEqual(1, menuCount);
        }

        [Test]
        public void Given_BuyoutAlreadyCompleteSave_When_HandleGameLoadedCalled_Then_SuppressesVictorySequenceAndResetsIntradayBaseline()
        {
            var (presenter, view, _, wallet, _, _) = CreateHarness();

            Assert.IsTrue(wallet.Credit(200.00m, TransactionType.SaleFrame, "Restored history tx").IsSuccess);
            presenter.ShowVictorySequence();
            Assert.IsTrue(presenter.IsVisible);

            presenter.HandleGameLoaded(buyoutAlreadyComplete: true);

            Assert.IsFalse(presenter.IsVisible);
            Assert.IsTrue(presenter.HasShownEnding);
            Assert.IsFalse(view.LastRendered.IsVisible);

            // Calling ShowVictorySequence without force must stay hidden after loading a Free Play save
            presenter.ShowVictorySequence();
            Assert.IsFalse(presenter.IsVisible);

            // Forced preview should not double-count restored wallet history
            var vm = presenter.ShowVictorySequence(force: true);
            Assert.AreEqual(0m, vm.TotalRevenue);
        }

        [Test]
        public void Given_OpticalPerfectFitSale_When_ProcessSaleTransactionExecuted_Then_IncrementsLifetimePerfectFitCountIncludingAcceptedMarkup()
        {
            var walletRepo = new StubWalletRepo(new Wallet(250m));
            var repRepo = new StubReputationRepo(new ReputationEngine(0));
            var dcRepo = new StubDayCycleRepo(new DomainDayCycle());
            var progRepo = new StubProgressionRepo(new ShopProgressionState());
            var useCase = new ProcessSaleTransactionUseCase(
                walletRepo,
                repRepo,
                eventBus: null,
                audioPort: null,
                dayCycleRepository: dcRepo,
                progressionRepository: progRepo);

            // 1. Fair Price + Perfect Fit -> +1
            var res1 = useCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 80m,
                TipAmount = 40m,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = "Optical #1",
                IsPerfectFit = true,
                IsAcceptedMarkup = false,
                IsRepairSale = false,
                CurrentPhase = DayPhase.Open
            });
            Assert.IsTrue(res1.IsSuccess);
            Assert.AreEqual(1, progRepo.GetProgression().LifetimePerfectFitCount);

            // 2. Accepted Markup + Perfect Fit -> tip disabled, but Perfect Fit exam still counts (+1)
            var res2 = useCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 95m,
                TipAmount = 47.50m,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = "Optical #2",
                IsPerfectFit = true,
                IsAcceptedMarkup = true,
                IsRepairSale = false,
                CurrentPhase = DayPhase.Open
            });
            Assert.IsTrue(res2.IsSuccess);
            Assert.AreEqual(2, progRepo.GetProgression().LifetimePerfectFitCount);

            // 3. Sloppy Fit optical sale -> unchanged (2)
            var res3 = useCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 60m,
                TipAmount = 0m,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = "Optical #3",
                IsPerfectFit = false,
                IsRepairSale = false,
                CurrentPhase = DayPhase.Open
            });
            Assert.IsTrue(res3.IsSuccess);
            Assert.AreEqual(2, progRepo.GetProgression().LifetimePerfectFitCount);

            // 4. Perfect Repair -> unchanged (2, repairs are not eye exams)
            var res4 = useCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 20m,
                TipAmount = 5m,
                TransactionType = TransactionType.RepairFee,
                ItemDescription = "Repair #1",
                IsPerfectFit = true,
                IsRepairSale = true,
                RepairTaskType = RepairTaskType.LooseScrew,
                IsFirstAttemptPerfectRepair = true,
                CurrentPhase = DayPhase.Open
            });
            Assert.IsTrue(res4.IsSuccess);
            Assert.AreEqual(2, progRepo.GetProgression().LifetimePerfectFitCount);
        }

        private static (
            BuyoutEndingPresenter presenter,
            FakeBuyoutEndingView view,
            DomainDayCycle dayCycle,
            Wallet wallet,
            ReputationEngine rep,
            ShopProgressionState progression) CreateHarness(
            Action onContinueFreePlay = null,
            Action onReturnToMenu = null)
        {
            var view = new FakeBuyoutEndingView();
            var dayCycle = new DomainDayCycle();
            var wallet = new Wallet(250m);
            var rep = new ReputationEngine(0);
            var progression = new ShopProgressionState();

            var presenter = new BuyoutEndingPresenter(
                view,
                new StubDayCycleRepo(dayCycle),
                new StubWalletRepo(wallet),
                new StubReputationRepo(rep),
                new StubProgressionRepo(progression),
                onContinueFreePlay,
                onReturnToMenu);

            return (presenter, view, dayCycle, wallet, rep, progression);
        }

        private static void AdvanceDays(DomainDayCycle dayCycle, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
                Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
                Assert.IsTrue(dayCycle.AdvanceToNextDay().IsSuccess);
            }
        }

        private sealed class FakeBuyoutEndingView : IBuyoutEndingView
        {
            public BuyoutEndingViewModel LastRendered { get; private set; }
            public int RenderCount { get; private set; }

            public void Render(BuyoutEndingViewModel viewModel)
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
            public void SaveReputationEngine(ReputationEngine engine) => _rep = engine;
        }

        private sealed class StubProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _progression;
            public StubProgressionRepo(ShopProgressionState progression) => _progression = progression;
            public ShopProgressionState GetProgression() => _progression;
            public void SaveProgression(ShopProgressionState state) => _progression = state;
        }
    }
}
