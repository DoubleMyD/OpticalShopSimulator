using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Tests.UI
{
    public class OnboardingTipsPresenterTests
    {
        [Test]
        public void Given_All11GddTriggers_When_FiredOnceAndRepeated_Then_EachTipTriggersExactlyOnceAndPersistsSeenState()
        {
            Assert.AreEqual(11, OnboardingTipCatalog.AllTips.Count, "GDD §20.12 specifies exactly 11 progressive onboarding tips.");

            var view = new FakeOnboardingTipsView();
            var progression = new ShopProgressionState();
            var repo = new StubProgressionRepo(progression);
            var presenter = new OnboardingTipsPresenter(view, repo, displayDurationSeconds: 5f);

            Assert.IsFalse(presenter.IsVisible);

            // Non-qualifying events must not trigger tips
            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(1, 1, 120, 20, "XP gain without level-up"));
            presenter.HandleLensCutStarted(new LensCutStartedDomainEvent(materialTier: 1, hasStressBar: false));
            presenter.HandleItemOrdered(new ItemOrderedDomainEvent("lens_clear", 2, 20m, isOnCredit: false));
            presenter.HandleCustomerPriceEvaluated(new CustomerPriceEvaluatedDomainEvent(Guid.NewGuid(), PriceSensitivityCategory.FairPrice, 75m, 90m));
            presenter.HandleCustomerExited(new CustomerExitedDomainEvent(Guid.NewGuid(), CustomerStateId.ExitSatisfied, "Served"));
            Assert.IsFalse(presenter.IsVisible);
            Assert.AreEqual(0, progression.SeenOnboardingTips.Count);

            // Fire all 11 canonical GDD §20.12 triggers
            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(1, 2, 300, 300, "Reached Rep 2")); // #1 ReachRep2 + #10 FirstSabotageUnlocked
            presenter.HandleLensCutStarted(new LensCutStartedDomainEvent(materialTier: 2, hasStressBar: true));    // #2 FirstTier2Cut
            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(2, 3, 800, 500, "Reached Rep 3")); // #3 ReachRep3
            presenter.HandleIncomingAttackTriggered(new IncomingAttackTriggeredDomainEvent(IncomingAttackType.Graffiti, "Graffiti")); // #4 FirstGraffiti
            presenter.HandleIncomingAttackTriggered(new IncomingAttackTriggeredDomainEvent(IncomingAttackType.SidewalkPromoter, "Promoter")); // #5 FirstSidewalkPromoter
            presenter.HandleCustomerExited(new CustomerExitedDomainEvent(Guid.NewGuid(), CustomerStateId.ExitWalkout, "Walkout")); // #6 FirstWalkout
            presenter.HandleCustomerExited(new CustomerExitedDomainEvent(Guid.NewGuid(), CustomerStateId.ExitNeutral, "Out of stock")); // #7 FirstOutOfStock
            presenter.HandleItemOrdered(new ItemOrderedDomainEvent("lens_clear", 2, 20m, isOnCredit: true)); // #8 FirstCreditPurchase
            presenter.HandleCustomerPriceEvaluated(new CustomerPriceEvaluatedDomainEvent(Guid.NewGuid(), PriceSensitivityCategory.AcceptedMarkup, 85m, 95m)); // #9 FirstAcceptedMarkup
            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(3, 4, 1600, 800, "Reached Rep 4")); // #11 ReachRep4

            Assert.AreEqual(11, progression.SeenOnboardingTips.Count);

            var shownIds = new List<string>();
            while (presenter.IsVisible)
            {
                shownIds.Add(presenter.ActiveTipId);
                presenter.DismissCurrentTip();
            }

            Assert.AreEqual(11, shownIds.Count);
            Assert.AreEqual(OnboardingTipIds.ReachRep2, shownIds[0]);
            Assert.AreEqual(OnboardingTipIds.FirstSabotageUnlocked, shownIds[1]);
            Assert.AreEqual(OnboardingTipIds.ReachRep4, shownIds[10]);

            // Repeat all triggers -> zero duplicates
            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(1, 4, 1600, 1600, "Repeat"));
            presenter.HandleLensCutStarted(new LensCutStartedDomainEvent(3, true));
            presenter.HandleIncomingAttackTriggered(new IncomingAttackTriggeredDomainEvent(IncomingAttackType.Graffiti, "Repeat"));
            presenter.HandleIncomingAttackTriggered(new IncomingAttackTriggeredDomainEvent(IncomingAttackType.SidewalkPromoter, "Repeat"));
            presenter.HandleCustomerPatienceDepleted(new CustomerPatienceDepletedDomainEvent(Guid.NewGuid(), CustomerStateId.LobbyQueuing));
            presenter.HandleCustomerExited(new CustomerExitedDomainEvent(Guid.NewGuid(), CustomerStateId.ExitNeutral, "Repeat"));
            presenter.HandleItemOrdered(new ItemOrderedDomainEvent("frame_plastic_square", 1, 15m, isOnCredit: true));
            presenter.HandleCustomerPriceEvaluated(new CustomerPriceEvaluatedDomainEvent(Guid.NewGuid(), PriceSensitivityCategory.AcceptedMarkup, 85m, 95m));
            presenter.HandleSabotageAuthorized(new SabotageAuthorizedDomainEvent(SabotageType.SprayPaintFacade));

            Assert.IsFalse(presenter.IsVisible, "Already-seen onboarding tips must never re-trigger.");

            var helpCatalog = presenter.BuildHelpCatalog();
            Assert.AreEqual(11, helpCatalog.Count);
            for (int i = 0; i < helpCatalog.Count; i++)
            {
                Assert.IsTrue(helpCatalog[i].IsSeen);
                Assert.AreEqual(UiStringKeys.PauseHelpStatusSeen, helpCatalog[i].StatusBadgeText);
                Assert.IsFalse(string.IsNullOrWhiteSpace(helpCatalog[i].TitleText));
                Assert.IsFalse(string.IsNullOrWhiteSpace(helpCatalog[i].BodyText));
            }
        }

        [Test]
        public void Given_MultipleTipsTriggeredInBurst_When_TickedDeterministically_Then_DrainsFifoQueueWithBadgeAndAutoDismisses()
        {
            var view = new FakeOnboardingTipsView();
            var repo = new StubProgressionRepo(new ShopProgressionState());
            var presenter = new OnboardingTipsPresenter(view, repo, displayDurationSeconds: 8.0f);

            presenter.HandleReputationChanged(new ReputationChangedDomainEvent(1, 2, 300, 300, "Rep 2"));

            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(OnboardingTipIds.ReachRep2, presenter.ActiveTipId);
            Assert.AreEqual(1, presenter.PendingQueueCount);
            Assert.AreEqual("1/2", view.LastViewModel.QueueBadgeText);
            Assert.AreEqual(UiStringKeys.OnboardingTipFooterHint, view.LastViewModel.FooterHintText);

            presenter.Tick(4.0f);
            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(OnboardingTipIds.ReachRep2, presenter.ActiveTipId);

            presenter.Tick(4.1f);
            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(OnboardingTipIds.FirstSabotageUnlocked, presenter.ActiveTipId);
            Assert.AreEqual(0, presenter.PendingQueueCount);
            Assert.AreEqual("2/2", view.LastViewModel.QueueBadgeText);

            presenter.Tick(8.1f);
            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastViewModel.IsVisible);
        }

        [Test]
        public void Given_SkipGuidedPromptsEnabled_When_ToggledLiveOrTriggered_Then_HidesToastSuppressesPopupsWhileKeepingHelpCatalogAvailable()
        {
            var view = new FakeOnboardingTipsView();
            var progression = new ShopProgressionState();
            var repo = new StubProgressionRepo(progression);
            var presenter = new OnboardingTipsPresenter(view, repo);

            Assert.IsTrue(presenter.TryTriggerTip(OnboardingTipIds.FirstWalkout));
            Assert.IsTrue(presenter.TryTriggerTip(OnboardingTipIds.FirstOutOfStock));
            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(1, presenter.PendingQueueCount);

            progression.SetSkipGuidedPrompts(true);
            presenter.HandleGuidedPromptsToggled(true);

            Assert.IsFalse(presenter.IsVisible);
            Assert.AreEqual(0, presenter.PendingQueueCount);

            Assert.IsFalse(presenter.TryTriggerTip(OnboardingTipIds.FirstCreditPurchase));
            Assert.IsFalse(progression.HasSeenOnboardingTip(OnboardingTipIds.FirstCreditPurchase));
            Assert.IsFalse(presenter.IsVisible);

            // Pause > Help catalog remains fully readable even when SkipGuidedPrompts is enabled
            var helpCatalog = presenter.BuildHelpCatalog();
            Assert.AreEqual(11, helpCatalog.Count);
            Assert.IsTrue(helpCatalog[5].IsSeen);  // FirstWalkout
            Assert.IsTrue(helpCatalog[6].IsSeen);  // FirstOutOfStock
            Assert.IsFalse(helpCatalog[7].IsSeen); // FirstCreditPurchase
            Assert.AreEqual(UiStringKeys.PauseHelpStatusGuide, helpCatalog[7].StatusBadgeText);
        }

        [Test]
        public void Given_PauseMenuWithHelpOpen_When_EscapePressedSequentially_Then_ClosesHelpFirstThenResumesGame()
        {
            var pauseView = new FakePauseMenuView();
            int resumeCount = 0;
            int quitCount = 0;
            var progression = new ShopProgressionState();
            progression.MarkOnboardingTipSeen(OnboardingTipIds.ReachRep2);

            var pausePresenter = new PauseMenuPresenter(
                pauseView,
                onResumeRequested: () => resumeCount++,
                onQuitConfirmed: () => quitCount++,
                onOpenSettingsRequested: () => { },
                getSkipGuidedPrompts: () => progression.SkipGuidedPrompts,
                setSkipGuidedPrompts: progression.SetSkipGuidedPrompts,
                getHelpTips: () => OnboardingTipCatalog.BuildHelpEntries(progression));

            pausePresenter.SetVisible(true);
            Assert.IsTrue(pauseView.LastViewModel.IsMainPanelVisible);
            Assert.IsFalse(pauseView.LastViewModel.IsHelpPanelVisible);

            pausePresenter.RequestOpenHelp();
            Assert.IsTrue(pausePresenter.IsHelpOpen);
            Assert.IsTrue(pauseView.LastViewModel.IsHelpPanelVisible);
            Assert.IsFalse(pauseView.LastViewModel.IsMainPanelVisible);
            Assert.AreEqual(11, pauseView.LastViewModel.HelpTips.Count);
            Assert.IsTrue(pauseView.LastViewModel.HelpTips[0].IsSeen);

            // First [Esc] closes Help -> returns to Pause main panel
            Assert.IsTrue(pausePresenter.HandleEscape());
            Assert.IsFalse(pausePresenter.IsHelpOpen);
            Assert.IsTrue(pauseView.LastViewModel.IsMainPanelVisible);
            Assert.AreEqual(0, resumeCount);

            // Second [Esc] resumes gameplay
            Assert.IsTrue(pausePresenter.HandleEscape());
            Assert.AreEqual(1, resumeCount);
            Assert.AreEqual(0, quitCount);
        }

        [Test]
        public void Given_GameLoaded_When_SeenTipsRestored_Then_ClearsTransientToastAndSuppressesAlreadySeenTips()
        {
            var view = new FakeOnboardingTipsView();
            var progression = new ShopProgressionState();
            var repo = new StubProgressionRepo(progression);
            var presenter = new OnboardingTipsPresenter(view, repo);

            Assert.IsTrue(presenter.TryTriggerTip(OnboardingTipIds.FirstGraffiti));
            Assert.IsTrue(presenter.IsVisible);

            progression.LoadState(
                unlockedUpgrades: null,
                seatingExpansions: 0,
                buyoutComplete: false,
                skipGuidedPrompts: false,
                day1TutorialFlags: null,
                installedCutterHead: new TestinaHead(TestinaType.Steel),
                spareCutterHeads: null,
                shelfSlots: null,
                backroomCounts: null,
                impulseRackSlots: null,
                pendingOrders: null,
                financialReportHistory: null,
                placedFurnitureLayout: null,
                lifetimePerfectFitCount: 0,
                seenOnboardingTips: new[] { OnboardingTipIds.FirstWalkout });

            presenter.HandleGameLoaded();

            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(presenter.TryTriggerTip(OnboardingTipIds.FirstWalkout));
            Assert.IsTrue(presenter.TryTriggerTip(OnboardingTipIds.FirstOutOfStock));
            Assert.AreEqual(OnboardingTipIds.FirstOutOfStock, presenter.ActiveTipId);
        }

        [Test]
        public void Given_BackwardCompatibleSaveWithoutSeenTips_When_ProgressionLoadedWithNullSeenTips_Then_DefaultsEmptyWithoutBreakingExistingFlags()
        {
            var progression = new ShopProgressionState();
            progression.MarkOnboardingTipSeen(OnboardingTipIds.ReachRep2);

            progression.LoadState(
                unlockedUpgrades: null,
                seatingExpansions: 1,
                buyoutComplete: false,
                skipGuidedPrompts: false,
                day1TutorialFlags: new Dictionary<string, bool> { { Day1TutorialFlagKeys.OpenShop, true } },
                installedCutterHead: new TestinaHead(TestinaType.Steel),
                spareCutterHeads: null,
                shelfSlots: null,
                backroomCounts: null,
                impulseRackSlots: null,
                pendingOrders: null,
                financialReportHistory: null,
                placedFurnitureLayout: null,
                lifetimePerfectFitCount: 4,
                seenOnboardingTips: null);

            Assert.AreEqual(0, progression.SeenOnboardingTips.Count);
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.OpenShop));
            Assert.AreEqual(4, progression.LifetimePerfectFitCount);
            Assert.AreEqual(1, progression.SeatingExpansions);
        }

        private sealed class FakeOnboardingTipsView : IOnboardingTipsView
        {
            public OnboardingTipToastViewModel LastViewModel { get; private set; }
            public void Render(OnboardingTipToastViewModel viewModel) => LastViewModel = viewModel;
        }

        private sealed class FakePauseMenuView : IPauseMenuView
        {
            public PauseMenuViewModel LastViewModel { get; private set; }
            public void Render(PauseMenuViewModel viewModel) => LastViewModel = viewModel;
        }

        private sealed class StubProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _state;
            public StubProgressionRepo(ShopProgressionState state) => _state = state;
            public ShopProgressionState GetProgression() => _state;
            public void SaveProgression(ShopProgressionState state) => _state = state;
        }
    }
}
