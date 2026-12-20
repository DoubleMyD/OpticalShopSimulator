using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.OfficeBed;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class EndOfDaySummaryPlayModeTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";

        private string _tempSaveDirectory;
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;
        private float _previousTimeScale;
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;
            _previousTimeScale = Time.timeScale;

            _tempSaveDirectory = Path.Combine(
                Path.GetTempPath(),
                "OpticalShopEodSummaryPlayMode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }

            var summary = UnityEngine.Object.FindAnyObjectByType<EndOfDaySummaryViewAdapter>(FindObjectsInactive.Include);
            if (summary != null && summary.IsVisible)
            {
                summary.Dismiss();
            }

            for (int i = 0; i < _spawnedObjects.Count; i++)
            {
                if (_spawnedObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_spawnedObjects[i]);
                }
            }
            _spawnedObjects.Clear();

            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }

            if (!string.IsNullOrEmpty(_tempSaveDirectory) && Directory.Exists(_tempSaveDirectory))
            {
                try
                {
                    Directory.Delete(_tempSaveDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort temp folder cleanup
                }
            }
        }

        private static IEnumerator LoadOpticalShopSceneAsync()
        {
#if UNITY_EDITOR
            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(OpticalShopScenePath, parameters);
            Assert.IsNotNull(op, "EditorSceneManager.LoadSceneAsyncInPlayMode returned null.");
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(OpticalShopScenePath), LoadSceneMode.Single);
            yield return null;
#endif
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_Loaded_Then_EndOfDaySummaryDocumentHasSortOrder50AndStartsHidden()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var summary = gcr.EndOfDaySummaryView;
            Assert.IsNotNull(summary, "EndOfDaySummaryViewAdapter must be wired in OpticalShop.unity.");
            summary.EnsureInitialized();

            var doc = summary.GetComponent<UIDocument>();
            Assert.IsNotNull(doc);
            Assert.AreEqual(50f, doc.sortingOrder, 0.01f, "EndOfDaySummaryUIDocument Sort Order must be 50 (above HUD=10/stations=20, below Pause=100/Settings=110).");
            Assert.IsFalse(summary.IsVisible);

            var overlay = doc.rootVisualElement?.Q<VisualElement>("eod-summary-overlay");
            Assert.IsNotNull(overlay);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
        }

        [UnityTest]
        public IEnumerator Given_OpenPhaseWithDeferredLevelUp_When_EarlyCloseTriggered_Then_ShowsShiftSummaryAndEscapeDismissesBeforePause()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var summary = gcr.EndOfDaySummaryView;
            Assert.IsNotNull(summary);
            summary.EnsureInitialized();

            var rep = gcr.ReputationRepository.GetReputationEngine();
            rep.LoadXP(285);
            summary.Presenter.ResetDayTracking(gcr.WalletRepository.GetWallet().History.Count, rep.CurrentXP, rep.CurrentLevel);

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.WalletRepository.GetWallet().Credit(310.00m, TransactionType.SaleFrame, "Day 1 core revenue").IsSuccess);
            rep.AddXP(25, "Open sale crossing Lv 2", DayPhase.Open);

            var roster = new DailyRosterScheduler(1, 1, new DefaultRandomProvider(42));
            gcr.SetActiveDailyRoster(roster);
            roster.Tick(460f, hasActiveRepairCustomer: false);

            var closeResult = gcr.TryTriggerEarlyClose();
            Assert.IsTrue(closeResult.IsSuccess, closeResult.Error);
            yield return null;

            Assert.IsTrue(summary.IsVisible, "Transitioning Open -> Night via EventBus must surface ShiftSummary.");
            Assert.AreEqual(EndOfDaySummaryMode.ShiftSummary, summary.CurrentMode);
            Assert.IsTrue(summary.CurrentViewModel.DidLevelUp);
            Assert.IsTrue(summary.CurrentViewModel.IsTargetMet);
            Assert.IsFalse(gcr.IsPaused, "End-of-Day summary must not pause Time.timeScale.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsTrue(UnityEngine.Cursor.visible);

            // First [Esc] dismisses ShiftSummary without opening Pause
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsFalse(summary.IsVisible);
            Assert.IsFalse(gcr.IsPaused);
            Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);

            // Second [Esc] opens Pause Menu cleanly
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Given_NightPhase_When_OfficeBedInteracted_Then_ShowsOvernightReportWithSweepDeliveriesAndSaveBadgeAndClearsOnLoad()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);

            var summary = gcr.EndOfDaySummaryView;
            Assert.IsNotNull(summary);
            summary.EnsureInitialized();

            var bed = UnityEngine.Object.FindAnyObjectByType<OfficeBedStation>(FindObjectsInactive.Include);
            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(bed);
            Assert.IsNotNull(player);

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.WalletRepository.GetWallet().Credit(310.00m, TransactionType.SaleFrame, "Day 1 core revenue").IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);

            var boxGo = new GameObject("PlayModeEodTestBox");
            _spawnedObjects.Add(boxGo);
            var deliveryBox = boxGo.AddComponent<DeliveryBox>();
            deliveryBox.AssignContents("frame_plastic_square", 2, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: false);

            gcr.Inventory.AddToBackroom("acc_microfiber", 3);
            Assert.IsTrue(gcr.Inventory.OrderItems("lens_clear", 4));

            bed.Interact(player);
            yield return null;

            Assert.IsTrue(summary.IsVisible, "OfficeBed sleep must surface OvernightReport.");
            Assert.AreEqual(EndOfDaySummaryMode.OvernightReport, summary.CurrentMode);
            Assert.AreEqual(1, summary.CurrentViewModel.CompletedDay);
            Assert.AreEqual(2, summary.CurrentViewModel.NextDay);
            Assert.IsTrue(summary.CurrentViewModel.ShowSavedBadge);
            Assert.IsTrue(summary.CurrentViewModel.ShowLogisticsSection);
            StringAssert.Contains("95%", summary.CurrentViewModel.RivalSummaryText);
            StringAssert.Contains("1 floor box(es) (2 units)", summary.CurrentViewModel.LogisticsSummaryText);
            StringAssert.Contains("1 box(es) (4 units)", summary.CurrentViewModel.LogisticsSummaryText);
            StringAssert.Contains("3 unit(s)", summary.CurrentViewModel.LogisticsSummaryText);

            // Loading a save while overlay is visible cleanly hides it and releases focus
            var loadResult = gcr.LoadGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadResult.IsSuccess, loadResult.Error);
            yield return null;

            Assert.IsFalse(summary.IsVisible, "GameLoadedDomainEvent must hide any open EndOfDaySummary overlay.");
            Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
        }
    }
}