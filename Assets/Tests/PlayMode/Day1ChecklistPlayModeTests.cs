using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Stations.OfficeBed;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class Day1ChecklistPlayModeTests
    {
        private string _tempSaveDirectory;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();
            _tempSaveDirectory = Path.Combine(Path.GetTempPath(), "OpticalShop_UI004_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            if (!string.IsNullOrEmpty(_tempSaveDirectory) && Directory.Exists(_tempSaveDirectory))
            {
                try
                {
                    Directory.Delete(_tempSaveDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort cleanup
                }
            }

            yield return null;
        }

        private IEnumerator LoadOpticalShopSceneAsync()
        {
            var loadOp = SceneManager.LoadSceneAsync(SessionLaunchContext.GameplaySceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "OpticalShop.unity must be enabled in Build Settings.");
            while (!loadOp.isDone)
                yield return null;

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_Loaded_Then_Day1ChecklistDocumentHasSortOrder11NonModalAndShowsMorningSteps()
        {
            var errors = new List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    errors.Add($"{type}: {condition}");
                }
            }

            UnityEngine.Application.logMessageReceived += OnLog;
            try
            {
                yield return LoadOpticalShopSceneAsync();

                var gcr = GameCompositionRoot.Instance;
                Assert.IsNotNull(gcr);

                var checklist = gcr.Day1ChecklistView;
                Assert.IsNotNull(checklist, "Day1ChecklistViewAdapter must be wired in OpticalShop.unity.");
                checklist.EnsureInitialized();

                var doc = checklist.GetComponent<UIDocument>();
                Assert.IsNotNull(doc);
                Assert.AreEqual(11f, doc.sortingOrder, 0.01f, "Day1ChecklistUIDocument Sort Order must be 11 (above HUD=10, below Stations=20).");
                Assert.IsTrue(checklist.IsChecklistVisible);

                var card = doc.rootVisualElement?.Q<VisualElement>("day1-checklist-card");
                var rootEl = doc.rootVisualElement?.Q<VisualElement>("day1-checklist-root");
                Assert.IsNotNull(card);
                Assert.IsNotNull(rootEl);
                Assert.IsFalse(card.ClassListContains(UIConstants.HiddenClass));
                Assert.AreEqual(PickingMode.Ignore, rootEl.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, card.pickingMode);
                Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseMorning, checklist.CurrentViewModel.PhaseBadgeText);
                Assert.AreEqual(4, checklist.CurrentViewModel.Items.Count);
                Assert.AreEqual(0, errors.Count, $"Unexpected errors on scene load: {string.Join("; ", errors)}");
            }
            finally
            {
                UnityEngine.Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator Given_Day1MorningInScene_When_StockPlacedLaptopOpenedAndShopOpened_Then_UpdatesChecklistLiveAndHonorsPauseSkipToggle()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var checklist = gcr.Day1ChecklistView;
            var laptop = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            var pauseMenu = UnityEngine.Object.FindAnyObjectByType<PauseMenuViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(checklist);
            Assert.IsNotNull(laptop);
            Assert.IsNotNull(pauseMenu);

            checklist.EnsureInitialized();
            laptop.EnsureInitialized();
            pauseMenu.EnsureInitialized();

            // 1. Place starter frames, lenses & microfiber cloth -> checks steps 1 & 2 via ItemPlacedOnShelfDomainEvent
            Assert.IsTrue(gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_FRAME_ID, 2));
            Assert.IsTrue(gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_LENS_ID, 2));
            Assert.IsTrue(gcr.Inventory.TryStockImpulseRack(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, 1, consumeFromBoxed: false));
            yield return null;

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.StockShelves));
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.StockImpulse));

            // 2. Open Laptop Hub -> checks step 3
            laptop.OpenHub();
            yield return null;
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.InspectLaptop));
            laptop.CloseHub();
            yield return null;

            // 3. Toggle Skip Guided Prompts from Pause Menu -> hides and restores live
            gcr.SetPaused(true);
            yield return null;

            pauseMenu.Presenter.SetSkipGuidedPrompts(true);
            yield return null;
            Assert.IsTrue(progression.SkipGuidedPrompts);
            Assert.IsFalse(checklist.IsChecklistVisible);

            pauseMenu.Presenter.SetSkipGuidedPrompts(false);
            yield return null;
            Assert.IsFalse(progression.SkipGuidedPrompts);
            Assert.IsTrue(checklist.IsChecklistVisible);

            gcr.SetPaused(false);
            yield return null;

            // 4. Open shop -> checks step 4 and switches to OPEN SHOP checklist
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.OpenShop));
            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseOpen, checklist.CurrentViewModel.PhaseBadgeText);
        }

        [UnityTest]
        public IEnumerator Given_Day1NightInScene_When_FinancialReportOpenedAndOfficeBedSlept_Then_HidesChecklistOnDay2AndPersistsFlags()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            gcr.ConfigureSaveStorage(new LocalLowSaveStorageAdapter(_tempSaveDirectory));

            var checklist = gcr.Day1ChecklistView;
            var laptop = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            var summary = gcr.EndOfDaySummaryView;
            var bed = UnityEngine.Object.FindAnyObjectByType<OfficeBedStation>(FindObjectsInactive.Include);
            var player = GameObject.Find("CPlayerCapsule");

            Assert.IsNotNull(checklist);
            Assert.IsNotNull(laptop);
            Assert.IsNotNull(summary);
            Assert.IsNotNull(bed);
            Assert.IsNotNull(player);

            checklist.EnsureInitialized();
            laptop.EnsureInitialized();
            summary.EnsureInitialized();

            // Open -> Early Close -> Night
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            var roster = new DailyRosterScheduler(1, 1, new DefaultRandomProvider(42));
            gcr.SetActiveDailyRoster(roster);
            roster.Tick(460f, hasActiveRepairCustomer: false);

            var closeResult = gcr.TryTriggerEarlyClose();
            Assert.IsTrue(closeResult.IsSuccess, closeResult.Error);
            yield return null;

            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseNight, checklist.CurrentViewModel.PhaseBadgeText);
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().GetTutorialFlag(Day1TutorialFlagKeys.FinishShift));

            // Dismiss ShiftSummary, open Laptop Financial Reports tab -> checks day1_review_report
            if (summary.IsVisible)
            {
                summary.Dismiss();
                yield return null;
            }

            laptop.OpenHub();
            laptop.Presenter.SwitchTab(LaptopTab.FinancialReports);
            yield return null;
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().GetTutorialFlag(Day1TutorialFlagKeys.ReviewReport));
            laptop.CloseHub();
            yield return null;

            // Sleep in Office Bed -> Day 2 Morning, checklist hides and flags persist through reload
            bed.Interact(player);
            yield return null;

            Assert.AreEqual(2, gcr.DayCycleRepository.GetDayCycle().CurrentDay);
            Assert.IsFalse(checklist.IsChecklistVisible);
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().GetTutorialFlag(Day1TutorialFlagKeys.SleepSave));

            var loadResult = gcr.LoadGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadResult.IsSuccess, loadResult.Error);
            yield return null;

            Assert.IsFalse(checklist.IsChecklistVisible);
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().GetTutorialFlag(Day1TutorialFlagKeys.ReviewReport));
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().GetTutorialFlag(Day1TutorialFlagKeys.SleepSave));
        }
    }
}