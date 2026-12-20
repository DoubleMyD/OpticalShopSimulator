using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.OfficeBed;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class DayCycleAndBedSavePlayModeTests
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
                "OpticalShopBedPlayMode_" + Guid.NewGuid().ToString("N"));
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

            var hub = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (hub != null && hub.IsVisible)
            {
                hub.CloseHub();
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
        public IEnumerator Given_NightPhase_When_OfficeBedInteracted_Then_RivalResolvedDayAdvancedAndSaveFileWrittenAtomically()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);

            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);

            var bed = UnityEngine.Object.FindAnyObjectByType<OfficeBedStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(bed, "OfficeBedStation must exist in OpticalShop.unity.");

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);

            // Transition Day 1 Morning -> Open -> Night (earning >= Lv1 R_target $290.25)
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            var wallet = gcr.WalletRepository.GetWallet();
            Assert.IsTrue(wallet.Credit(310.00m, TransactionType.SaleFrame, "Day 1 core service sales").IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);

            // Seed floor DeliveryBox + Backroom accessory + InTransit order + transient D26 sabotage flag
            var boxGo = new GameObject("PlayModeBedTestBox");
            _spawnedObjects.Add(boxGo);
            var deliveryBox = boxGo.AddComponent<DeliveryBox>();
            deliveryBox.AssignContents("frame_plastic_square", 2, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: false);

            gcr.Inventory.AddToBackroom("acc_microfiber", 4);
            Assert.IsTrue(gcr.Inventory.OrderItems("lens_clear", 3));

            var rival = gcr.RivalRepository.GetRivalShop();
            rival.AuthorizeSabotageTonight(SabotageType.SprayPaintFacade, currentRepLevel: 2);
            Assert.IsTrue(rival.IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));

            // Interact with OfficeBedStation
            Assert.IsTrue(bed.CanInteract(player), "OfficeBedStation must be interactable in Night phase.");
            bed.Interact(player);
            yield return null;

            Assert.IsNotNull(bed.LastSleepResult);
            Assert.IsTrue(bed.LastSleepResult.IsSuccess, bed.LastSleepResult.Error);

            // 1. Floor box swept into Backroom
            Assert.AreEqual(2, gcr.Inventory.GetBackroomQuantity("frame_plastic_square"), "Floor box units must sweep to Backroom.");

            // 2. Rival resolved (-5% vitality because $310 >= $290.25) & transient D26 auth cleared
            Assert.AreEqual(95f, rival.Vitality, 0.01f);
            Assert.IsFalse(rival.IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));

            // 3. Day advanced to Day 2 Morning, InTransit promoted -> Boxed, ImpulseRack auto-refilled from Backroom
            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            Assert.AreEqual(2, dayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Morning, dayCycle.CurrentPhase);
            Assert.AreEqual(0, gcr.Inventory.GetInTransitQuantity("lens_clear"));
            Assert.AreEqual(3, gcr.Inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(4, gcr.Inventory.GetImpulseRackQuantity("acc_microfiber"));
            Assert.AreEqual(0, gcr.Inventory.GetBackroomQuantity("acc_microfiber"));

            // 4. Atomic save written directly to tempDir/save_slot_01.json with zero .tmp left behind
            string primaryPath = isolatedStorage.GetPrimaryFilePath("save_slot_01");
            string tempPath = isolatedStorage.GetTempFilePath("save_slot_01");
            string backupPath = isolatedStorage.GetBackupFilePath("save_slot_01");

            Assert.IsTrue(File.Exists(primaryPath), "Atomic save must create save_slot_01.json.");
            Assert.IsFalse(File.Exists(tempPath), "No .tmp file may remain after atomic save.");
            Assert.AreEqual(560.00m, wallet.Balance);

            // Second Bed sleep creates .bak via File.Replace
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);
            bed.Interact(player);
            yield return null;

            Assert.IsTrue(bed.LastSleepResult.IsSuccess, bed.LastSleepResult.Error);
            Assert.AreEqual(3, dayCycle.CurrentDay);
            Assert.IsTrue(File.Exists(backupPath), "Second atomic save must rotate prior save to .bak.");
            Assert.IsFalse(File.Exists(tempPath));

            // Verify reload into fresh repositories restores Day 3 Morning state cleanly
            var freshDcRepo = new InMemoryDayCycleRepository();
            var freshWalletRepo = new InMemoryWalletRepository();
            var freshRivalRepo = new InMemoryRivalShopRepository();
            var loadUseCase = new LoadGameUseCase(
                freshDcRepo,
                freshWalletRepo,
                new InMemoryReputationRepository(),
                new InMemoryPricingRepository(),
                freshRivalRepo,
                isolatedStorage,
                new JsonSerializerAdapter(),
                null,
                new InMemoryShopProgressionRepository());

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);
            Assert.AreEqual(3, freshDcRepo.GetDayCycle().CurrentDay);
            Assert.AreEqual(DayPhase.Morning, freshDcRepo.GetDayCycle().CurrentPhase);
            Assert.AreEqual(560.00m, freshWalletRepo.GetWallet().Balance);
            Assert.AreEqual(100f, freshRivalRepo.GetRivalShop().Vitality, 0.01f, "Unmet Day 2 target recovered +5% back to 100%.");
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_EscapePressedWithLaptopOpenThenClosed_Then_ClosesLaptopFirstThenTogglesPauseFreezingClockInAllPhases()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            var laptop = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(hud, "FpsHudViewAdapter must exist in OpticalShop.unity.");
            Assert.IsNotNull(laptop, "LaptopHubViewAdapter must exist in OpticalShop.unity.");

            hud.EnsureInitialized();

            // Morning Pause works
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused, "Pause must work during Morning phase.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(hud.IsPauseMenuVisible);

            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsFalse(gcr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(hud.IsPauseMenuVisible);

            // Transition to Open phase and open Laptop Hub (clock keeps running!)
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            laptop.OpenHub();
            yield return null;
            Assert.IsTrue(laptop.IsVisible);
            Assert.IsFalse(gcr.IsPaused);

            // First [Esc] closes Laptop Hub WITHOUT pausing
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsFalse(laptop.IsVisible, "First [Esc] with Laptop Hub open must close Laptop Hub.");
            Assert.IsFalse(gcr.IsPaused, "Closing Laptop Hub via [Esc] must not simultaneously trigger Pause.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // Second [Esc] opens Pause menu and freezes operational clock
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused);
            Assert.IsTrue(hud.IsPauseMenuVisible);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsTrue(UnityEngine.Cursor.visible);

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            float timerBefore = dayCycle.OperationalTimerRemaining;
            float realDeadline = Time.realtimeSinceStartup + 0.20f;
            while (Time.realtimeSinceStartup < realDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(timerBefore, dayCycle.OperationalTimerRemaining, 0.0001f, "Operational clock must remain frozen while paused.");

            // Quit button opens unsaved-day confirmation, Cancel returns to Pause panel, Resume restores Time.timeScale & cursor lock
            hud.ShowQuitConfirmation();
            Assert.IsTrue(hud.IsQuitConfirmationVisible);
            hud.CancelQuitConfirmation();
            Assert.IsFalse(hud.IsQuitConfirmationVisible);
            Assert.IsTrue(hud.IsPauseMenuVisible);

            hud.ResumeFromPause();
            yield return null;
            Assert.IsFalse(gcr.IsPaused);
            Assert.IsFalse(hud.IsPauseMenuVisible);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
            Assert.IsFalse(UnityEngine.Cursor.visible);

            // Night Pause also works cleanly
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused, "Pause must work during Night phase.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            bool quitInvoked = false;
            hud.QuitActionOverride = () => quitInvoked = true;
            hud.ShowQuitConfirmation();
            hud.ConfirmQuitWithoutSaving();
            Assert.IsTrue(quitInvoked);
            Assert.AreEqual(1, hud.QuitConfirmedCount);
            Assert.IsFalse(gcr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopSceneInOpenPhase_When_RosterClearedAndEarlyCloseTriggered_Then_ShowsPromptSkipsToNightAndAppliesDeferredLevelUp()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(hud);
            hud.EnsureInitialized();

            // Seed deferred Lv 2 crossing during Open phase
            var rep = gcr.ReputationRepository.GetReputationEngine();
            rep.LoadXP(285);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            rep.AddXP(25, "Open sale crossing 300 XP", DayPhase.Open);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);

            var roster = new DailyRosterScheduler(1, 1, new DefaultRandomProvider(42));
            gcr.SetActiveDailyRoster(roster);

            // Initially not eligible (roster not yet spawned)
            hud.Presenter.RefreshView();
            Assert.IsFalse(gcr.IsEarlyCloseEligible());
            Assert.IsFalse(hud.IsEarlyClosePromptVisible);

            // Advance scheduler until all Day 1 entries have spawned
            roster.Tick(460f, hasActiveRepairCustomer: false);
            Assert.IsTrue(roster.IsRosterFullySpawned);
            Assert.IsTrue(gcr.IsEarlyCloseEligible());

            hud.Presenter.RefreshView();
            yield return null;
            Assert.IsTrue(hud.IsEarlyClosePromptVisible, "HUD must show [T] Early Close prompt once all daily customers are cleared.");

            var closeResult = gcr.TryTriggerEarlyClose();
            Assert.IsTrue(closeResult.IsSuccess, closeResult.Error);

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            Assert.AreEqual(DayPhase.Night, dayCycle.CurrentPhase);
            Assert.AreEqual(2, rep.CurrentLevel, "Deferred level-up must apply upon Night entry.");
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_PauseOverlayQueriedAndInteractionFocusRaised_Then_UsesDeclarativeUxmlAndUpdatesHudPrompt()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(hud, "FpsHudViewAdapter must exist in OpticalShop.unity.");
            hud.EnsureInitialized();

            var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(pause, "PauseMenuViewAdapter must exist in OpticalShop.unity after UI-002 Pause Split.");
            pause.EnsureInitialized();

            var hudDoc = hud.GetComponent<UIDocument>();
            Assert.IsNotNull(hudDoc);
            var hudRoot = hudDoc.rootVisualElement;
            Assert.IsNotNull(hudRoot);

            var pauseDoc = pause.GetComponent<UIDocument>();
            Assert.IsNotNull(pauseDoc);
            var pauseRoot = pauseDoc.rootVisualElement;
            Assert.IsNotNull(pauseRoot);

            var pauseOverlay = pauseRoot.Q<VisualElement>("pause-menu-overlay");
            var pausePanel = pauseRoot.Q<VisualElement>("pause-panel");
            var quitConfirmPanel = pauseRoot.Q<VisualElement>("pause-quit-confirm-panel");
            var skipToggle = pauseRoot.Q<Toggle>("toggle-pause-skip-guided-prompts");
            var lblPauseTitle = pauseRoot.Q<Label>("lbl-pause-title");

            var earlyCloseBanner = hudRoot.Q<VisualElement>("early-close-banner");
            var lblEarlyClose = hudRoot.Q<Label>("lbl-early-close");
            var lblPrompt = hudRoot.Q<Label>("lbl-prompt");

            Assert.IsNotNull(pauseOverlay);
            Assert.IsNotNull(pausePanel);
            Assert.IsNotNull(quitConfirmPanel);
            Assert.IsNotNull(skipToggle);
            Assert.IsNotNull(lblPauseTitle);
            Assert.IsNotNull(earlyCloseBanner);
            Assert.IsNotNull(lblEarlyClose);
            Assert.IsNotNull(lblPrompt);

            Assert.AreEqual(UiStringKeys.PauseTitle, lblPauseTitle.text);
            Assert.AreEqual(UiStringKeys.HudEarlyClosePrompt, lblEarlyClose.text);
            Assert.AreEqual(UiStringKeys.PauseSkipGuidedPrompts, skipToggle.label);
            Assert.IsTrue(pauseOverlay.ClassListContains(UIConstants.HiddenClass));

            // Open Pause via [Esc]
            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused);
            Assert.IsTrue(pause.IsPauseMenuVisible);
            Assert.IsTrue(hud.IsPauseMenuVisible);
            Assert.IsFalse(pauseOverlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(pausePanel.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

            // Toggle SkipGuidedPrompts from UXML Toggle
            skipToggle.value = true;
            Assert.IsTrue(gcr.ShopProgressionRepository.GetProgression().SkipGuidedPrompts);
            skipToggle.value = false;
            Assert.IsFalse(gcr.ShopProgressionRepository.GetProgression().SkipGuidedPrompts);

            // Quit Confirmation panel swaps with Pause panel and [Esc] returns to Pause first
            hud.ShowQuitConfirmation();
            Assert.IsTrue(hud.IsQuitConfirmationVisible);
            Assert.IsTrue(pausePanel.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsTrue(gcr.IsPaused);
            Assert.IsTrue(hud.IsPauseMenuVisible);
            Assert.IsFalse(hud.IsQuitConfirmationVisible);
            Assert.IsFalse(pausePanel.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

            gcr.HandleEscapePressed();
            yield return null;
            Assert.IsFalse(gcr.IsPaused);
            Assert.IsFalse(hud.IsPauseMenuVisible);
            Assert.IsTrue(pauseOverlay.ClassListContains(UIConstants.HiddenClass));

            // InteractionAddon focus events update HUD prompt directly without static bridge
            var interactionAddon = UnityEngine.Object.FindAnyObjectByType<InteractionAddon>(FindObjectsInactive.Include);
            Assert.IsNotNull(interactionAddon, "InteractionAddon must exist in OpticalShop.unity.");
            Assert.IsNotNull(interactionAddon.OnFocusEnter);
            Assert.IsNotNull(interactionAddon.OnFocusExit);

            interactionAddon.OnFocusEnter.Raise("Test Interact [E]");
            Assert.IsTrue(hud.IsInteractionPromptVisible);
            Assert.AreEqual("Test Interact [E]", hud.CurrentInteractionPromptText);
            Assert.AreEqual("Test Interact [E]", lblPrompt.text);

            interactionAddon.OnFocusExit.Raise();
            Assert.IsFalse(hud.IsInteractionPromptVisible);

            // Disabling adapter unsubscribes in OnDisable and re-enabling restores subscription
            hud.enabled = false;
            interactionAddon.OnFocusEnter.Raise("Ignored While Disabled");
            Assert.IsFalse(hud.IsInteractionPromptVisible);
            hud.enabled = true;
        }
    }
}