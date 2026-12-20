using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class EndOfDaySummaryViewAdapterTests
    {
        private const string EndOfDayUxmlPath = "Assets/UI/UXML/Summary/EndOfDaySummary.uxml";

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
        public void Given_EndOfDaySummaryUxml_When_BoundToAdapter_Then_AppliesUiStringKeysAndRendersBothModesDeclaratively()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(EndOfDayUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {EndOfDayUxmlPath}");

            var root = visualTree.CloneTree();
            var go = new GameObject("TestEndOfDaySummaryAdapter");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<EndOfDaySummaryViewAdapter>();
            adapter.BindVisualTree(root);

            var overlay = root.Q<VisualElement>("eod-summary-overlay");
            var lblTitle = root.Q<Label>("lbl-eod-title");
            var lblStatusBadge = root.Q<Label>("lbl-eod-status-badge");
            var lblSavedBadge = root.Q<Label>("lbl-eod-saved-badge");
            var levelUpBanner = root.Q<VisualElement>("eod-levelup-banner");
            var lblLevelUp = root.Q<Label>("lbl-eod-levelup");
            var lblSectionFinances = root.Q<Label>("lbl-eod-section-finances");
            var lblSectionOperations = root.Q<Label>("lbl-eod-section-operations");
            var lblSectionRival = root.Q<Label>("lbl-eod-section-rival");
            var lblSectionLogistics = root.Q<Label>("lbl-eod-section-logistics");
            var sectionLogistics = root.Q<VisualElement>("eod-section-logistics");
            var rivalAlertBox = root.Q<VisualElement>("eod-rival-alert-box");
            var lblRivalAlert = root.Q<Label>("lbl-eod-rival-alert");
            var rowDebt = root.Q<VisualElement>("eod-row-debt");
            var btnContinue = root.Q<Button>("btn-eod-continue");

            Assert.IsNotNull(overlay);
            Assert.IsNotNull(lblTitle);
            Assert.IsNotNull(lblStatusBadge);
            Assert.IsNotNull(lblSavedBadge);
            Assert.IsNotNull(levelUpBanner);
            Assert.IsNotNull(sectionLogistics);
            Assert.IsNotNull(rivalAlertBox);
            Assert.IsNotNull(rowDebt);
            Assert.IsNotNull(btnContinue);

            Assert.AreEqual(UiStringKeys.EndOfDaySectionFinances, lblSectionFinances.text);
            Assert.AreEqual(UiStringKeys.EndOfDaySectionOperations, lblSectionOperations.text);
            Assert.AreEqual(UiStringKeys.EndOfDaySectionRival, lblSectionRival.text);
            Assert.AreEqual(UiStringKeys.EndOfDaySectionLogistics, lblSectionLogistics.text);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));

            // Wire standalone presenter using in-memory adapter repos
            CatalogRegistry.ResetToDefaults();
            var dcRepo = new InMemoryDayCycleRepository();
            var walletRepo = new InMemoryWalletRepository();
            var repRepo = new InMemoryReputationRepository();
            var rivalRepo = new InMemoryRivalShopRepository();
            var progRepo = new InMemoryShopProgressionRepository();

            var presenter = new EndOfDaySummaryPresenter(adapter, dcRepo, walletRepo, repRepo, rivalRepo, progRepo);
            adapter.InitializeForTests(presenter);

            // 1. ShiftSummary mode
            var dayCycle = dcRepo.GetDayCycle();
            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            Assert.IsTrue(walletRepo.GetWallet().Credit(320.00m, TransactionType.SaleFrame, "Sale").IsSuccess);
            repRepo.GetReputationEngine().LoadXP(310);
            Assert.IsTrue(dayCycle.TryEarlyClose(true, 0, 0, false).IsSuccess);

            presenter.ShowShiftSummary();

            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(lblStatusBadge.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(lblStatusBadge.ClassListContains("eod-badge--success"));
            Assert.IsTrue(lblSavedBadge.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(levelUpBanner.ClassListContains(UIConstants.HiddenClass));
            StringAssert.Contains("Lv. 1 -> Lv. 2", lblLevelUp.text);
            Assert.IsTrue(sectionLogistics.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.EndOfDayContinueToNight, btnContinue.text);

            // 2. OvernightReport mode
            progRepo.GetProgression().AddFinancialReport(new DailyFinancialReportRecord(
                day: 1,
                coreServiceRevenue: 320.00m,
                ancillaryRevenue: 0m,
                targetGrossRevenue: 290.25m,
                stockProcurementExpenses: 50.00m,
                upgradeAndFixtureExpenses: 0m,
                sabotageAndFineExpenses: 0m,
                netProfit: 270.00m,
                completedSalesCount: 2,
                completedRepairsCount: 0,
                xpEarned: 310,
                endingBalance: 520.00m,
                endingCreditDebt: 30.00m));

            var rivalRes = rivalRepo.GetRivalShop().ResolveDailyPerformance(320.00m, 290.25m);
            var sleepResult = new SleepAndAdvanceDayResult(
                completedDay: 1,
                newDay: 2,
                newPhase: DayPhase.Morning,
                safetyEjectionResult: new WorkbenchSafetyResetResult(0, 0),
                bedtimeSweepResult: new WorkbenchSafetyResetResult(0, 0, sweptBoxCount: 1, sweptBoxUnits: 4),
                rivalResolution: rivalRes,
                morningInventoryResult: new MorningTransitionResult(1, 3, 2, new List<DeliveryBoxManifest>()),
                morningAttackResult: new MorningAttackTurnResult(IncomingAttackType.SidewalkPromoter, 2),
                saveMetadata: new SaveSlotMetadata("save_slot_01", "Day 2", 2, 520.00m, 2, 310, DateTime.UtcNow),
                dailyTargetRevenue: 290.25m,
                dailyCoreServiceRevenue: 320.00m);

            presenter.ShowOvernightReport(sleepResult);

            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(lblSavedBadge.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.EndOfDayBadgeSaved, lblSavedBadge.text);
            Assert.IsFalse(sectionLogistics.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(rowDebt.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(rivalAlertBox.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.EndOfDayAlertPromoter, lblRivalAlert.text);
            StringAssert.Contains("Start Day 2", btnContinue.text);

            // 3. Dismiss hides overlay
            adapter.Dismiss();
            Assert.IsFalse(adapter.IsVisible);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
        }
    }
}