using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class OnboardingTipsPlayModeTests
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

            _tempSaveDirectory = Path.Combine(Path.GetTempPath(), "OpticalShop_UI006_" + Guid.NewGuid().ToString("N"));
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
        public IEnumerator Given_OpticalShopScene_When_Loaded_Then_OnboardingTipsDocumentHasSortOrder12IgnorePickingAndStartsHidden()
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

                var tips = gcr.OnboardingTipsView;
                Assert.IsNotNull(tips, "OnboardingTipsViewAdapter must be wired in OpticalShop.unity.");
                tips.EnsureInitialized();

                var doc = tips.GetComponent<UIDocument>();
                Assert.IsNotNull(doc);
                Assert.AreEqual(12f, doc.sortingOrder, 0.01f, "OnboardingTipsUIDocument must have Sort Order = 12.");

                var root = doc.rootVisualElement;
                Assert.IsNotNull(root);
                var tipsRoot = root.Q<VisualElement>("onboarding-tips-root");
                var card = root.Q<VisualElement>("onboarding-tip-card");
                Assert.IsNotNull(tipsRoot);
                Assert.IsNotNull(card);
                Assert.AreEqual(PickingMode.Ignore, tipsRoot.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, card.pickingMode);

                Assert.IsFalse(tips.IsTipVisible);
                Assert.IsTrue(card.ClassListContains(UIConstants.HiddenClass));
                Assert.AreEqual(1f, Time.timeScale, 0.01f);
                Assert.IsEmpty(errors, $"Unexpected Console errors on scene load: {string.Join(" | ", errors)}");
            }
            finally
            {
                UnityEngine.Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_DomainTriggersFireAndPauseHelpOrSkipUsed_Then_ShowsNonBlockingToastSupportsEscapeLifoAndHonorsSkipToggle()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var tips = gcr.OnboardingTipsView;
            var pause = gcr.PauseMenuView;
            Assert.IsNotNull(tips);
            Assert.IsNotNull(pause);
            tips.EnsureInitialized();
            pause.EnsureInitialized();

            // 1. Trigger Graffiti + Tier 2 Cut via EventBus -> non-blocking HUD toast + FIFO queue
            gcr.EventBus.Publish(new IncomingAttackTriggeredDomainEvent(IncomingAttackType.Graffiti, "Graffiti test"));
            gcr.EventBus.Publish(new LensCutStartedDomainEvent(materialTier: 2, hasStressBar: true));
            yield return null;

            Assert.IsTrue(tips.IsTipVisible);
            Assert.AreEqual(OnboardingTipIds.FirstGraffiti, tips.ActiveTipId);
            Assert.AreEqual(1, tips.Presenter.PendingQueueCount);
            Assert.IsFalse(gcr.IsPaused, "Onboarding tips must never pause gameplay.");
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.AreEqual(12f, tips.GetComponent<UIDocument>().sortingOrder, 0.01f);

            // 2. Open Pause > Help -> verify 11 tips + LIFO [Esc] closes Help before resuming
            gcr.SetPaused(true);
            yield return null;
            Assert.IsTrue(pause.IsPauseMenuVisible);
            Assert.AreEqual(100f, pause.GetComponent<UIDocument>().sortingOrder, 0.01f);

            pause.OpenHelp();
            yield return null;
            Assert.IsTrue(pause.IsHelpOpen);
            Assert.AreEqual(11, pause.CurrentViewModel.HelpTips.Count);
            Assert.IsTrue(pause.CurrentViewModel.HelpTips[3].IsSeen, "FirstGraffiti must show as seen in Pause > Help.");
            Assert.IsTrue(pause.CurrentViewModel.HelpTips[1].IsSeen, "FirstTier2Cut must show as seen in Pause > Help.");

            Assert.IsTrue(pause.Presenter.HandleEscape());
            yield return null;
            Assert.IsFalse(pause.IsHelpOpen, "First [Esc] must close Help and return to Pause main panel.");
            Assert.IsTrue(pause.IsPauseMenuVisible);
            Assert.IsTrue(gcr.IsPaused);

            Assert.IsTrue(pause.Presenter.HandleEscape());
            yield return null;
            Assert.IsFalse(pause.IsPauseMenuVisible, "Second [Esc] must close Pause and resume gameplay.");
            Assert.IsFalse(gcr.IsPaused);

            // 3. Toggle SkipGuidedPrompts live -> hides active toast and suppresses further automatic popups
            gcr.SetSkipGuidedPrompts(true);
            yield return null;
            Assert.IsFalse(tips.IsTipVisible, "Enabling SkipGuidedPrompts must immediately hide active onboarding toast.");

            gcr.EventBus.Publish(new CustomerPriceEvaluatedDomainEvent(Guid.NewGuid(), PriceSensitivityCategory.AcceptedMarkup, 85m, 95m));
            yield return null;
            Assert.IsFalse(tips.IsTipVisible, "Automatic onboarding tips must stay suppressed while SkipGuidedPrompts is enabled.");
            Assert.IsFalse(gcr.ShopProgressionRepository.GetProgression().HasSeenOnboardingTip(OnboardingTipIds.FirstAcceptedMarkup));

            // Pause > Help remains accessible with all 11 tips even when SkipGuidedPrompts is on
            gcr.SetPaused(true);
            pause.OpenHelp();
            yield return null;
            Assert.IsTrue(pause.IsHelpOpen);
            Assert.AreEqual(11, pause.CurrentViewModel.HelpTips.Count);
            gcr.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator Given_SeenOnboardingTipsInOpticalShopScene_When_SavedAndReloaded_Then_PersistsSeenTipsAndPreventsRetrigger()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var tips = gcr.OnboardingTipsView;
            Assert.IsNotNull(tips);
            tips.EnsureInitialized();

            gcr.ConfigureSaveStorage(new LocalLowSaveStorageAdapter(_tempSaveDirectory));

            // Trigger Rep 2 (+ First Sabotage) and Emergency Credit Purchase
            gcr.EventBus.Publish(new ReputationChangedDomainEvent(1, 2, 300, 300, "Rep 2"));
            gcr.EventBus.Publish(new ItemOrderedDomainEvent("lens_clear", 2, 20m, isOnCredit: true));
            yield return null;

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsTrue(progression.HasSeenOnboardingTip(OnboardingTipIds.ReachRep2));
            Assert.IsTrue(progression.HasSeenOnboardingTip(OnboardingTipIds.FirstSabotageUnlocked));
            Assert.IsTrue(progression.HasSeenOnboardingTip(OnboardingTipIds.FirstCreditPurchase));
            Assert.IsTrue(tips.IsTipVisible);

            var saveRes = gcr.SaveGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveRes.IsSuccess, saveRes.Error);

            // Reset in-memory state and trigger a different transient toast, then reload save
            progression.ClearSeenOnboardingTips();
            tips.TryTriggerTip(OnboardingTipIds.FirstOutOfStock);
            Assert.IsTrue(tips.IsTipVisible);

            var loadRes = gcr.LoadGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);
            yield return null;

            var restored = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsFalse(tips.IsTipVisible, "Loading a save must clear any transient toast.");
            Assert.IsTrue(restored.HasSeenOnboardingTip(OnboardingTipIds.ReachRep2));
            Assert.IsTrue(restored.HasSeenOnboardingTip(OnboardingTipIds.FirstSabotageUnlocked));
            Assert.IsTrue(restored.HasSeenOnboardingTip(OnboardingTipIds.FirstCreditPurchase));
            Assert.IsFalse(restored.HasSeenOnboardingTip(OnboardingTipIds.FirstOutOfStock));

            // Re-firing already-seen credit event must not re-show popup
            gcr.EventBus.Publish(new ItemOrderedDomainEvent("lens_clear", 1, 10m, isOnCredit: true));
            yield return null;
            Assert.IsFalse(tips.IsTipVisible);
        }
    }
}
