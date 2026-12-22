using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class BuyoutEndingViewAdapterTests
    {
        private const string BuyoutEndingUxmlPath = "Assets/UI/UXML/Ending/BuyoutEnding.uxml";

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        [Test]
        public void Given_BuyoutEndingUxml_When_BoundToAdapter_Then_AppliesUiStringKeysAndRendersCareerStatsDeclaratively()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(BuyoutEndingUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {BuyoutEndingUxmlPath}");

            var root = visualTree.CloneTree();
            var go = new GameObject("TestBuyoutEndingAdapter");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<BuyoutEndingViewAdapter>();
            adapter.BindVisualTree(root);

            var overlay = root.Q<VisualElement>("buyout-ending-overlay");
            var lblBadge = root.Q<Label>("lbl-buyout-badge");
            var lblTitle = root.Q<Label>("lbl-buyout-title");
            var lblSequence = root.Q<Label>("lbl-buyout-sequence");
            var lblStatsTitle = root.Q<Label>("lbl-buyout-stats-title");
            var lblDaysLabel = root.Q<Label>("lbl-buyout-days-label");
            var lblDaysValue = root.Q<Label>("lbl-buyout-days-value");
            var lblRevenueLabel = root.Q<Label>("lbl-buyout-revenue-label");
            var lblRevenueValue = root.Q<Label>("lbl-buyout-revenue-value");
            var lblPerfectFitLabel = root.Q<Label>("lbl-buyout-perfectfit-label");
            var lblPerfectFitValue = root.Q<Label>("lbl-buyout-perfectfit-value");
            var lblReputationLabel = root.Q<Label>("lbl-buyout-reputation-label");
            var lblReputationValue = root.Q<Label>("lbl-buyout-reputation-value");
            var lblCashLabel = root.Q<Label>("lbl-buyout-cash-label");
            var lblCashValue = root.Q<Label>("lbl-buyout-cash-value");
            var lblFreePlayNotice = root.Q<Label>("lbl-buyout-freeplay-notice");
            var btnContinue = root.Q<Button>("btn-buyout-continue-freeplay");
            var btnReturnMenu = root.Q<Button>("btn-buyout-return-menu");
            var lblDismissHint = root.Q<Label>("lbl-buyout-dismiss-hint");

            Assert.IsNotNull(overlay);
            Assert.IsNotNull(lblBadge);
            Assert.IsNotNull(lblTitle);
            Assert.IsNotNull(lblSequence);
            Assert.IsNotNull(lblStatsTitle);
            Assert.IsNotNull(lblDaysValue);
            Assert.IsNotNull(lblRevenueValue);
            Assert.IsNotNull(lblPerfectFitValue);
            Assert.IsNotNull(lblReputationValue);
            Assert.IsNotNull(lblCashValue);
            Assert.IsNotNull(lblFreePlayNotice);
            Assert.IsNotNull(btnContinue);
            Assert.IsNotNull(btnReturnMenu);
            Assert.IsNotNull(lblDismissHint);

            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatDaysLabel, lblDaysLabel.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatRevenueLabel, lblRevenueLabel.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatPerfectFitLabel, lblPerfectFitLabel.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatReputationLabel, lblReputationLabel.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatCashLabel, lblCashLabel.text);

            var dcRepo = new InMemoryDayCycleRepository();
            var walletRepo = new InMemoryWalletRepository();
            var repRepo = new InMemoryReputationRepository();
            var progRepo = new InMemoryShopProgressionRepository();

            repRepo.GetReputationEngine().LoadXP(ReputationEngine.Levels[ReputationEngine.MAX_LEVEL - 1].XPRequired);
            walletRepo.GetWallet().LoadBalance(4250.50m, 0m);
            progRepo.GetProgression().AddFinancialReport(new DailyFinancialReportRecord(1, 800m, 125m, 290.25m, 150m, 0m, 0m, 775m, 5, 1, 100, 4250.50m, 0m));
            progRepo.GetProgression().SetLifetimePerfectFitCount(9);

            var presenter = new BuyoutEndingPresenter(adapter, dcRepo, walletRepo, repRepo, progRepo);
            adapter.InitializeStandalone(presenter);

            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));

            adapter.ShowVictorySequence();

            Assert.IsTrue(adapter.IsVisible);
            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.BuyoutEndingBadge, lblBadge.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingTitle, lblTitle.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingSequenceText, lblSequence.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingStatsTitle, lblStatsTitle.text);
            Assert.AreEqual("1 Day", lblDaysValue.text);
            Assert.AreEqual("$925.00", lblRevenueValue.text);
            Assert.AreEqual("9", lblPerfectFitValue.text);
            Assert.AreEqual("Lv. 6 — Urban Flagship", lblReputationValue.text);
            Assert.AreEqual("$4,250.50", lblCashValue.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingFreePlayNotice, lblFreePlayNotice.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingContinueFreePlayButton, btnContinue.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingReturnToMenuButton, btnReturnMenu.text);
            Assert.AreEqual(UiStringKeys.BuyoutEndingDismissHint, lblDismissHint.text);
        }

        [Test]
        public void Given_VisibleBuyoutEndingAdapter_When_ContinueFreePlayOrReturnToMenuInvoked_Then_TogglesVisibilityAndInvokesCallbacks()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(BuyoutEndingUxmlPath);
            Assert.IsNotNull(visualTree);

            var root = visualTree.CloneTree();
            var go = new GameObject("TestBuyoutEndingActions");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<BuyoutEndingViewAdapter>();
            adapter.BindVisualTree(root);

            var overlay = root.Q<VisualElement>("buyout-ending-overlay");

            int continueCalls = 0;
            int returnMenuCalls = 0;
            var presenter = new BuyoutEndingPresenter(
                adapter,
                new InMemoryDayCycleRepository(),
                new InMemoryWalletRepository(),
                new InMemoryReputationRepository(),
                new InMemoryShopProgressionRepository(),
                onContinueFreePlay: () => continueCalls++,
                onReturnToMenu: () => returnMenuCalls++);

            adapter.InitializeStandalone(presenter);

            adapter.ShowVictorySequence();
            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));

            adapter.ContinueInFreePlay();
            Assert.IsFalse(adapter.IsVisible);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(1, continueCalls);
            Assert.AreEqual(0, returnMenuCalls);

            adapter.ShowVictorySequence(force: true);
            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));

            adapter.ReturnToMenu();
            Assert.IsFalse(adapter.IsVisible);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(1, continueCalls);
            Assert.AreEqual(1, returnMenuCalls);
        }
    }
}
