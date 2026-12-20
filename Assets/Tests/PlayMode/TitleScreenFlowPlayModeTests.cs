using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blocks.Gameplay.Inventory;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class TitleScreenFlowPlayModeTests
    {
        private string _tempSaveDir;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "OpticalShop_UI001_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            if (!string.IsNullOrEmpty(_tempSaveDir) && Directory.Exists(_tempSaveDir))
            {
                try
                {
                    Directory.Delete(_tempSaveDir, recursive: true);
                }
                catch
                {
                    // Best-effort temp directory cleanup
                }
            }

            yield return null;
        }

        private IEnumerator LoadSceneAndWait(string sceneName)
        {
            var loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, $"Scene '{sceneName}' must be enabled in Build Settings.");
            while (!loadOp.isDone)
                yield return null;

            yield return null;
        }

        private IEnumerator WaitForActiveScene(string expectedSceneName, float timeoutSeconds = 5f)
        {
            float elapsed = 0f;
            while (SceneManager.GetActiveScene().name != expectedSceneName && elapsed < timeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(expectedSceneName, SceneManager.GetActiveScene().name,
                $"Expected active scene '{expectedSceneName}' within {timeoutSeconds}s.");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Given_TitleScreenScene_When_LoadedWithNoSave_Then_BindsUxmlCleanlyWithZeroErrorsAndContinueDisabled()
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
                yield return LoadSceneAndWait(SessionLaunchContext.TitleScreenSceneName);

                var adapter = UnityEngine.Object.FindAnyObjectByType<TitleScreenViewAdapter>();
                Assert.IsNotNull(adapter, "TitleScreenViewAdapter must be present in TitleScreen.unity.");

                var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDir);
                adapter.ConfigureDependencies(isolatedStorage);
                yield return null;

                var uiDoc = adapter.GetComponent<UIDocument>();
                Assert.IsNotNull(uiDoc);
                Assert.IsNotNull(uiDoc.rootVisualElement);

                var lblTitle = uiDoc.rootVisualElement.Q<Label>("lbl-title-game-name");
                var btnContinue = uiDoc.rootVisualElement.Q<Button>("btn-title-continue");
                var btnNewGame = uiDoc.rootVisualElement.Q<Button>("btn-title-new-game");
                var btnSettings = uiDoc.rootVisualElement.Q<Button>("btn-title-settings");
                var btnQuit = uiDoc.rootVisualElement.Q<Button>("btn-title-quit");
                var overwriteOverlay = uiDoc.rootVisualElement.Q<VisualElement>("title-overwrite-overlay");

                Assert.IsNotNull(lblTitle);
                Assert.IsNotNull(btnContinue);
                Assert.IsNotNull(btnNewGame);
                Assert.IsNotNull(btnSettings);
                Assert.IsNotNull(btnQuit);
                Assert.IsNotNull(overwriteOverlay);

                Assert.AreEqual(UiStringKeys.TitleGameName, lblTitle.text);
                Assert.IsFalse(btnContinue.enabledSelf, "Continue button must be disabled when no save exists.");
                Assert.IsTrue(btnSettings.enabledSelf, "Settings button must be enabled once SettingsUIDocument is wired (UI-002).");
                Assert.AreEqual(UiStringKeys.TitleSettingsButton, btnSettings.text);
                Assert.IsTrue(overwriteOverlay.ClassListContains(UIConstants.HiddenClass));
                Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
                Assert.IsTrue(UnityEngine.Cursor.visible);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsEmpty(errors, "Loading TitleScreen.unity must log zero errors or exceptions.");
            }
            finally
            {
                UnityEngine.Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator Given_TitleScreenNewGame_When_Started_Then_LoadsOpticalShopAndSpawnsDay1StarterBoxes()
        {
            yield return LoadSceneAndWait(SessionLaunchContext.TitleScreenSceneName);

            var adapter = UnityEngine.Object.FindAnyObjectByType<TitleScreenViewAdapter>();
            Assert.IsNotNull(adapter);

            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDir);
            adapter.ConfigureDependencies(isolatedStorage);
            yield return null;

            adapter.Presenter.RequestNewGame();
            yield return WaitForActiveScene(SessionLaunchContext.GameplaySceneName);

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must be initialized in OpticalShop.unity.");
            Assert.AreEqual(SessionLaunchMode.NewGame, gcr.ActiveLaunchMode);
            Assert.AreEqual(SessionLaunchMode.DirectEditorStart, SessionLaunchContext.PendingMode,
                "SessionLaunchContext must reset immediately after consumption.");

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            Assert.AreEqual(1, dayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Morning, dayCycle.CurrentPhase);

            Assert.AreEqual(InventoryPoolRules.DAY1_STARTER_FRAME_QTY,
                gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            Assert.AreEqual(InventoryPoolRules.DAY1_STARTER_LENS_QTY,
                gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_LENS_ID));
            Assert.AreEqual(InventoryPoolRules.DAY1_STARTER_ACCESSORY_QTY,
                gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID));

            var spawnedBoxes = UnityEngine.Object.FindObjectsByType<DeliveryBox>();
            Assert.IsTrue(spawnedBoxes.Any(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            Assert.IsTrue(spawnedBoxes.Any(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_LENS_ID));
            Assert.IsTrue(spawnedBoxes.Any(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID));
        }

        [UnityTest]
        public IEnumerator Given_ValidIsolatedSave_When_ContinueRequestedAndQuitFromPause_Then_RestoresStateAndReturnsToTitleScreen()
        {
            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDir);
            var serializer = new JsonSerializerAdapter();

            var saveData = GameStateSaveData.CreateDefault(SessionLaunchContext.DefaultSaveSlotKey);
            saveData.DayCycle.CurrentDay = 3;
            saveData.DayCycle.CurrentPhase = DayPhase.Morning.ToString();
            saveData.Wallet.Balance = "742.50";
            saveData.Wallet.OutstandingCreditDebt = "0.00";
            saveData.Reputation.CurrentLevel = 2;
            saveData.Reputation.CurrentXP = 150;
            saveData.Reputation.PendingLevel = 2;
            saveData.CutterHeads.InstalledHead = new TestinaHeadSaveData { HeadType = "Steel", UsesRemaining = 12 };
            saveData.RivalShop.Vitality = 85f;
            Assert.IsTrue(saveData.ValidateSchemaV1().IsSuccess);

            isolatedStorage.SaveAtomic(SessionLaunchContext.DefaultSaveSlotKey, serializer.Serialize(saveData));

            yield return LoadSceneAndWait(SessionLaunchContext.TitleScreenSceneName);

            var adapter = UnityEngine.Object.FindAnyObjectByType<TitleScreenViewAdapter>();
            Assert.IsNotNull(adapter);
            adapter.ConfigureDependencies(isolatedStorage, serializer);
            yield return null;

            Assert.IsTrue(adapter.IsContinueEnabled);
            StringAssert.Contains("Day 3", adapter.CurrentViewModel.SaveSummaryText);
            StringAssert.Contains("$742.50", adapter.CurrentViewModel.SaveSummaryText);

            // Verify overwrite prompt opens & cancels cleanly before Continue
            adapter.Presenter.RequestNewGame();
            Assert.IsTrue(adapter.IsOverwriteConfirmationVisible);
            Assert.IsTrue(adapter.Presenter.HandleEscape());
            Assert.IsFalse(adapter.IsOverwriteConfirmationVisible);

            // Continue into OpticalShop.unity and verify restored state
            adapter.Presenter.RequestContinue();
            yield return WaitForActiveScene(SessionLaunchContext.GameplaySceneName);

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.AreEqual(SessionLaunchMode.Continue, gcr.ActiveLaunchMode);
            Assert.IsNotNull(gcr.LastStartupLoadResult);
            Assert.IsTrue(gcr.LastStartupLoadResult.IsSuccess, gcr.LastStartupLoadResult.Error);
            Assert.AreEqual(3, gcr.DayCycleRepository.GetDayCycle().CurrentDay);
            Assert.AreEqual(742.50m, gcr.WalletRepository.GetWallet().Balance);
            Assert.AreEqual(2, gcr.ReputationRepository.GetReputationEngine().CurrentLevel);

            // Pause -> Quit Confirmation -> Return to Title Screen
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>();
            Assert.IsNotNull(hud);
            hud.QuitActionOverride = null;

            gcr.SetPaused(true);
            Assert.AreEqual(0f, Time.timeScale);
            hud.ShowQuitConfirmation();
            hud.ConfirmQuitWithoutSaving();

            yield return WaitForActiveScene(SessionLaunchContext.TitleScreenSceneName);

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(SessionLaunchMode.DirectEditorStart, SessionLaunchContext.PendingMode);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsTrue(UnityEngine.Cursor.visible);
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<TitleScreenViewAdapter>());
        }
    }
}