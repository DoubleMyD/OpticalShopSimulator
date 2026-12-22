using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class BuyoutEndingPlayModeTests
    {
        private string _tempSaveDirectory;
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;
        private float _previousTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            _tempSaveDirectory = Path.Combine(Path.GetTempPath(), "OpticalShop_UI005_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            SessionLaunchContext.Reset();

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }

            var ending = UnityEngine.Object.FindAnyObjectByType<BuyoutEndingViewAdapter>(FindObjectsInactive.Include);
            if (ending != null && ending.IsVisible)
            {
                ending.ContinueInFreePlay();
            }

            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;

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

            yield return null;
        }

        private static IEnumerator LoadOpticalShopSceneAsync()
        {
            var loadOp = SceneManager.LoadSceneAsync(SessionLaunchContext.GameplaySceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "OpticalShop.unity must be enabled in Build Settings.");
            while (!loadOp.isDone)
                yield return null;

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_Loaded_Then_BuyoutEndingDocumentHasSortOrder60AndStartsHidden()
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

                var ending = gcr.BuyoutEndingView;
                Assert.IsNotNull(ending, "BuyoutEndingViewAdapter must be wired in OpticalShop.unity.");
                ending.EnsureInitialized();

                var doc = ending.GetComponent<UIDocument>();
                Assert.IsNotNull(doc);
                Assert.AreEqual(60f, doc.sortingOrder, 0.01f, "BuyoutEndingUIDocument Sort Order must be 60 (above EndOfDaySummary=50, below PauseMenu=100).");
                Assert.IsFalse(ending.IsVisible);

                var overlay = doc.rootVisualElement?.Q<VisualElement>("buyout-ending-overlay");
                Assert.IsNotNull(overlay);
                Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
                Assert.AreEqual(0, errors.Count, string.Join("\n", errors));
            }
            finally
            {
                UnityEngine.Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator Given_BuyoutConditionsMetAndLaptopOpen_When_BuyoutDeedPurchased_Then_ClosesLaptopShowsVictoryStatsAndEscapeEntersFreePlay()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var ending = gcr.BuyoutEndingView;
            var laptop = gcr.LaptopHubView;
            Assert.IsNotNull(ending);
            Assert.IsNotNull(laptop);
            ending.EnsureInitialized();

            // Seed career history + 1 live Perfect Fit sale via ProcessSaleUseCase + buyout eligibility
            var progression = gcr.ShopProgressionRepository.GetProgression();
            progression.AddFinancialReport(new DailyFinancialReportRecord(1, 500.00m, 50.00m, 290.25m, 100m, 0m, 0m, 450m, 4, 1, 90, 700m, 0m));

            var wallet = gcr.WalletRepository.GetWallet();
            wallet.LoadBalance(12500.00m, 0m);
            ending.Presenter.SyncCurrentDayWalletBaseline();

            var saleRes = gcr.ProcessSaleUseCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 90.00m,
                TipAmount = 45.00m,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = "PlayMode Perfect Fit Sale",
                IsPerfectFit = true,
                IsRepairSale = false,
                CurrentPhase = DayPhase.Night
            });
            Assert.IsTrue(saleRes.IsSuccess, saleRes.Error);
            Assert.AreEqual(1, progression.LifetimePerfectFitCount);

            var rep = gcr.ReputationRepository.GetReputationEngine();
            rep.LoadXP(ReputationEngine.Levels[ReputationEngine.MAX_LEVEL - 1].XPRequired);

            var rival = gcr.RivalRepository.GetRivalShop();
            rival.LoadState(vitality: 0f, buyoutComplete: false, hasGraffiti: false, graffitiCount: 0, hasSidewalkPromoter: false);

            // Open Laptop Hub and purchase the Commercial Buyout Deed
            laptop.OpenHub();
            yield return null;
            Assert.IsTrue(laptop.IsVisible);

            var buyoutRes = gcr.PurchaseBuyoutDeedUseCase.Execute();
            Assert.IsTrue(buyoutRes.IsSuccess, buyoutRes.Error);
            yield return null;

            Assert.IsFalse(laptop.IsVisible, "Laptop Hub must close automatically when Buyout Victory screen surfaces.");
            Assert.IsTrue(ending.IsVisible, "RivalAcquiredDomainEvent must surface BuyoutEndingViewAdapter.");
            Assert.IsTrue(rival.BuyoutComplete);
            Assert.IsTrue(progression.BuyoutComplete);
            Assert.AreEqual(1, ending.CurrentViewModel.PerfectFitCount);
            Assert.AreEqual(685.00m, ending.CurrentViewModel.TotalRevenue);
            Assert.AreEqual(6, ending.CurrentViewModel.ReputationLevel);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsTrue(UnityEngine.Cursor.visible);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // [Esc] triggers default Free Play dismissal via UiFocusService LIFO without opening Pause
            gcr.HandleEscapePressed();
            yield return null;

            Assert.IsFalse(ending.IsVisible);
            Assert.AreEqual(1, ending.ContinueFreePlayCount);
            Assert.IsFalse(gcr.IsPaused);
            Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
        }

        [UnityTest]
        public IEnumerator Given_BuyoutCompleteSavedAtBed_When_Reloaded_Then_PreservesPerfectFitCountFreePlayStateAndSuppressesEndingOverlay()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);

            var ending = gcr.BuyoutEndingView;
            Assert.IsNotNull(ending);
            ending.EnsureInitialized();

            // Set up Lv 6 + 0% rival + $12,000 + 7 lifetime Perfect Fit exams, then buy out
            var rep = gcr.ReputationRepository.GetReputationEngine();
            rep.LoadXP(ReputationEngine.Levels[ReputationEngine.MAX_LEVEL - 1].XPRequired);

            var wallet = gcr.WalletRepository.GetWallet();
            wallet.LoadBalance(12000.00m, 0m);

            var rival = gcr.RivalRepository.GetRivalShop();
            rival.LoadState(vitality: 0f, buyoutComplete: false, hasGraffiti: false, graffitiCount: 0, hasSidewalkPromoter: false);

            var progression = gcr.ShopProgressionRepository.GetProgression();
            progression.SetLifetimePerfectFitCount(7);

            var buyoutRes = gcr.PurchaseBuyoutDeedUseCase.Execute();
            Assert.IsTrue(buyoutRes.IsSuccess, buyoutRes.Error);
            yield return null;

            Assert.IsTrue(ending.IsVisible);
            ending.ContinueInFreePlay();
            yield return null;
            Assert.IsFalse(ending.IsVisible);

            // Advance to Night and sleep in Office Bed -> Free Play skips rival resolution and persists state
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToOpen().IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);

            var sleepRes = gcr.SleepInOfficeBed("save_slot_01");
            Assert.IsTrue(sleepRes.IsSuccess, sleepRes.Error);
            Assert.IsTrue(sleepRes.Value.RivalResolution.Skipped, "Free Play must permanently skip rival resolution.");
            yield return null;

            // Reload Free Play save -> preserves BuyoutComplete & LifetimePerfectFitCount, never re-opens ending overlay
            var loadRes = gcr.LoadGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);
            yield return null;

            Assert.IsTrue(gcr.RivalRepository.GetRivalShop().BuyoutComplete);
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().BuyoutComplete);
            Assert.AreEqual(7, gcr.ShopProgressionRepository.GetProgression().LifetimePerfectFitCount);
            Assert.IsFalse(ending.IsVisible, "Reloading a Free Play save must not re-open the Buyout Victory overlay.");

            // Verify Return to Menu action path cleanly resets timeScale & invokes override
            bool menuInvoked = false;
            ending.ReturnToMenuOverride = () => menuInvoked = true;
            ending.ShowVictorySequence(force: true);
            Assert.IsTrue(ending.IsVisible);

            ending.ReturnToMenu();
            yield return null;

            Assert.IsTrue(menuInvoked);
            Assert.AreEqual(1, ending.ReturnToMenuCount);
            Assert.IsFalse(ending.IsVisible);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }
    }
}
