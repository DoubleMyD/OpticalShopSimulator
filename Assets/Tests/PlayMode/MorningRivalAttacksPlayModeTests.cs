using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Rival;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Rival;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class MorningRivalAttacksPlayModeTests
    {
        private string _tempSaveDirectory;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            _tempSaveDirectory = Path.Combine(Path.GetTempPath(), "OpticalShop_Riv001_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(_tempSaveDirectory) && Directory.Exists(_tempSaveDirectory))
            {
                try
                {
                    Directory.Delete(_tempSaveDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort temp cleanup
                }
            }
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_Loaded_Then_MorningRivalAttacksHierarchyWiredAndLiveAttacksEnabled()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must be initialized in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);
            Assert.IsTrue(gcr.EnableLiveIncomingRivalAttacks,
                "RIV-001: _enableLiveIncomingRivalAttacks must be enabled on /GameManager in OpticalShop.unity.");

            var controller = gcr.MorningRivalAttackController;
            Assert.IsNotNull(controller, "MorningRivalAttackController must be wired on /MorningRivalAttacks.");
            Assert.IsNotNull(controller.GraffitiDecals);
            Assert.AreEqual(4, controller.GraffitiDecals.Length, "Expected 4 storefront graffiti decal slots.");
            for (int i = 0; i < controller.GraffitiDecals.Length; i++)
            {
                Assert.IsNotNull(controller.GraffitiDecals[i], $"Graffiti decal slot {i} must not be null.");
                Assert.IsFalse(controller.GraffitiDecals[i].IsDecalActive, "Day 1 Morning must start with zero active graffiti decals.");
            }

            Assert.IsNotNull(controller.CleaningSponge, "CleaningSpongeTool must be wired.");
            Assert.IsNotNull(controller.SpongeBucket, "SpongeBucketStation must be wired.");
            Assert.IsNotNull(controller.SidewalkPromoter, "SidewalkPromoterController must be wired.");
            Assert.IsFalse(controller.SidewalkPromoter.IsPromoterVisible, "Day 1 Morning must start with Sidewalk Promoter hidden.");
            Assert.IsFalse(controller.SpongeBucket.IsHighlightActive, "Sponge bucket highlight must start inactive.");

            // Sidewalk Promoter must never carve the baked customer NavMesh
            Assert.IsNull(
                controller.SidewalkPromoter.GetComponentInChildren<NavMeshObstacle>(includeInactive: true),
                "SidewalkPromoter must not attach a NavMeshObstacle that could block customer paths.");
        }

        [UnityTest]
        public IEnumerator Given_GraffitiAttackTriggeredInScene_When_SpongeScrubsAllFourDecals_Then_FiresTipClearsDecalsAndPersistsState()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            gcr.ConfigureSaveStorage(new LocalLowSaveStorageAdapter(_tempSaveDirectory));

            var controller = gcr.MorningRivalAttackController;
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(controller);
            Assert.IsNotNull(hud);

            controller.ReadHardwareMouseInput = false;
            hud.EnsureInitialized();

            // 1. Trigger a 4-decal graffiti attack (emulating Day 2 Morning attack)
            var rival = gcr.RivalRepository.GetRivalShop();
            rival.Attacks.CleanAllGraffiti();
            rival.Attacks.ApplyGraffiti(4);
            gcr.RivalRepository.SaveRivalShop(rival);
            gcr.EventBus.Publish(new IncomingAttackTriggeredDomainEvent(
                IncomingAttackType.Graffiti,
                "Test: LuxOptic vandals tagged 4 storefront decals."));
            yield return null;

            Assert.AreEqual(4, controller.ActiveVisibleDecalCount, "All 4 storefront graffiti decals must activate.");
            Assert.IsTrue(controller.SpongeBucket.IsHighlightActive, "Bucket alert ring must highlight while graffiti is cleanable.");

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsTrue(
                progression.HasSeenOnboardingTip(OnboardingTipIds.FirstGraffiti),
                "Triggering Exterior Graffiti must fire Onboarding Tip #4 (FirstGraffiti).");

            var hudRoot = hud.GetComponent<UIDocument>()?.rootVisualElement;
            var graffitiAlert = hudRoot?.Q<VisualElement>("graffiti-alert");
            Assert.IsNotNull(graffitiAlert);
            Assert.IsFalse(graffitiAlert.ClassListContains(UIConstants.HiddenClass), "HUD graffiti alert must be visible while graffiti is active.");

            // 2. Scrub 2 decals (1.25s each -> 2.5s total) with sponge held and verify partial persistence across save/load
            var scrub0 = controller.TickScrub(1.30f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true);
            Assert.IsTrue(scrub0.CompletedDecal);
            Assert.AreEqual(3, scrub0.RemainingGraffitiCount);
            Assert.IsFalse(controller.GraffitiDecals[0].IsDecalActive);

            var scrub1 = controller.TickScrub(1.30f, targetDecalIndex: 1, isHoldingPrimaryMouse: true, isHoldingSponge: true);
            Assert.IsTrue(scrub1.CompletedDecal);
            Assert.AreEqual(2, scrub1.RemainingGraffitiCount);
            Assert.AreEqual(2, controller.ActiveVisibleDecalCount);

            var savePartial = gcr.SaveGameUseCase.Execute("save_slot_01", runBedtimeSafetySweep: false);
            Assert.IsTrue(savePartial.IsSuccess, $"Partial graffiti save failed: {savePartial.Error}");

            // Mutate in-memory rival to verify load restores exact 2 remaining decals
            rival.Attacks.CleanAllGraffiti();
            gcr.RivalRepository.SaveRivalShop(rival);
            controller.RefreshVisualState();
            Assert.AreEqual(0, controller.ActiveVisibleDecalCount);

            var loadPartial = gcr.LoadGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadPartial.IsSuccess, $"Partial graffiti reload failed: {loadPartial.Error}");
            yield return null;

            Assert.AreEqual(2, gcr.RivalRepository.GetRivalShop().Attacks.GraffitiCount);
            Assert.AreEqual(2, controller.ActiveVisibleDecalCount, "Reloading save must restore exact remaining graffiti decal count.");

            // 3. Scrub the remaining 2 active decals to completion
            int scrubbedRemaining = 0;
            for (int i = 0; i < controller.GraffitiDecals.Length; i++)
            {
                if (!controller.GraffitiDecals[i].IsDecalActive)
                    continue;

                var done = controller.TickScrub(GraffitiScrubSession.MAX_PER_DECAL_SECONDS + 0.1f, i, isHoldingPrimaryMouse: true, isHoldingSponge: true);
                Assert.IsTrue(done.CompletedDecal, $"Expected active decal slot {i} to complete scrub.");
                scrubbedRemaining++;
            }

            yield return null;

            Assert.AreEqual(2, scrubbedRemaining);
            Assert.AreEqual(0, controller.ActiveVisibleDecalCount);
            Assert.IsFalse(gcr.RivalRepository.GetRivalShop().Attacks.HasGraffiti);
            Assert.IsFalse(controller.SpongeBucket.IsHighlightActive);
            Assert.IsTrue(graffitiAlert.ClassListContains(UIConstants.HiddenClass), "HUD graffiti alert must hide once all decals are scrubbed.");
        }

        [UnityTest]
        public IEnumerator Given_SidewalkPromoterTriggeredInScene_When_DismissedByShadyContactSuperDealsOrNight_Then_Syncs3DVisualRosterAndTip()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var controller = gcr.MorningRivalAttackController;
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(controller);
            Assert.IsNotNull(hud);

            if (gcr.CustomerManager != null)
            {
                gcr.CustomerManager.AutoTickInUpdate = false;
            }

            controller.ReadHardwareMouseInput = false;
            hud.EnsureInitialized();

            // 1. Deploy Sidewalk Promoter in Morning -> fires Tip #5, activates 3D NPC and HUD banner
            var rival = gcr.RivalRepository.GetRivalShop();
            rival.Attacks.DeployPromoter();
            gcr.RivalRepository.SaveRivalShop(rival);
            gcr.EventBus.Publish(new IncomingAttackTriggeredDomainEvent(
                IncomingAttackType.SidewalkPromoter,
                "Test: LuxOptic Sidewalk Promoter deployed outside storefront."));
            yield return null;

            Assert.IsTrue(controller.SidewalkPromoter.IsPromoterVisible, "Sidewalk Promoter 3D NPC must be visible in Morning.");
            Assert.IsTrue(
                gcr.ShopProgressionRepository.GetProgression().HasSeenOnboardingTip(OnboardingTipIds.FirstSidewalkPromoter),
                "Deploying Sidewalk Promoter must fire Onboarding Tip #5 (FirstSidewalkPromoter).");

            var hudRoot = hud.GetComponent<UIDocument>()?.rootVisualElement;
            var promoterAlert = hudRoot?.Q<VisualElement>("bouncer-alert");
            Assert.IsNotNull(promoterAlert);
            Assert.IsFalse(promoterAlert.ClassListContains(UIConstants.HiddenClass), "HUD promoter alert must be visible while promoter is active.");

            // 2. Open Shop -> Promoter stays visible and suppresses optical roster entries
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;

            Assert.IsTrue(controller.SidewalkPromoter.IsPromoterVisible);
            Assert.IsNotNull(gcr.ActiveDailyRoster);
            Assert.IsTrue(gcr.ActiveDailyRoster.IsPromoterActive);
            Assert.Greater(gcr.ActiveDailyRoster.SuppressedOpticalCount, 0,
                "Active Sidewalk Promoter must suppress scheduled optical entries.");

            // 3. Dismiss via Shady Contact ($100) -> hides 3D NPC, restores roster, hides HUD banner
            decimal cashBefore = gcr.WalletRepository.GetWallet().Balance;
            var shadyRes = gcr.DismissBouncerUseCase.Execute();
            Assert.IsTrue(shadyRes.IsSuccess, $"Shady Contact dismissal failed: {shadyRes.Error}");
            yield return null;

            Assert.AreEqual(cashBefore - IncomingAttackStatus.SHADY_CONTACT_PROMOTER_FEE, gcr.WalletRepository.GetWallet().Balance);
            Assert.IsFalse(controller.SidewalkPromoter.IsPromoterVisible, "Shady Contact dismissal must hide 3D Sidewalk Promoter.");
            Assert.IsFalse(gcr.ActiveDailyRoster.IsPromoterActive, "Dismissing Promoter must restore future optical roster entries.");
            Assert.IsTrue(promoterAlert.ClassListContains(UIConstants.HiddenClass), "HUD promoter alert must hide once promoter is dismissed.");

            // 4. Re-deploy Promoter and dismiss via 3 Super Deals (zero cash fee)
            rival.Attacks.DeployPromoter();
            gcr.RivalRepository.SaveRivalShop(rival);
            controller.RefreshVisualState();
            Assert.IsTrue(controller.SidewalkPromoter.IsPromoterVisible);

            Assert.IsFalse(gcr.DismissBouncerUseCase.RecordSuperDealCheckout().Value);
            Assert.IsFalse(gcr.DismissBouncerUseCase.RecordSuperDealCheckout().Value);
            controller.RefreshVisualState();
            Assert.IsTrue(controller.SidewalkPromoter.IsPromoterVisible);
            Assert.AreEqual(2, controller.SidewalkPromoter.CurrentSuperDealCount);
            StringAssert.Contains("2/3", controller.SidewalkPromoter.InteractionPromptText);

            var thirdDeal = gcr.DismissBouncerUseCase.RecordSuperDealCheckout();
            Assert.IsTrue(thirdDeal.IsSuccess && thirdDeal.Value);
            yield return null;

            Assert.IsFalse(controller.SidewalkPromoter.IsPromoterVisible, "3rd Super Deal must dismiss and hide 3D Sidewalk Promoter.");

            // 5. Re-deploy Promoter and close shift to Night -> Night phase hides Promoter cleanly
            rival.Attacks.DeployPromoter();
            gcr.RivalRepository.SaveRivalShop(rival);
            controller.RefreshVisualState();
            Assert.IsTrue(controller.SidewalkPromoter.IsPromoterVisible);

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            float deltaToClose = dayCycle.OperationalTimerRemaining + 1f;
            gcr.TickClockUseCase.Execute(deltaToClose, activeCustomerCount: 0);
            yield return null;

            Assert.AreEqual(DayPhase.Night, gcr.DayCycleRepository.GetDayCycle().CurrentPhase);
            Assert.IsFalse(controller.SidewalkPromoter.IsPromoterVisible, "Transitioning to Night Phase must dismiss/hide Sidewalk Promoter.");
        }

        private static IEnumerator LoadOpticalShopSceneAsync()
        {
            var op = SceneManager.LoadSceneAsync("OpticalShop", LoadSceneMode.Single);
            Assert.IsNotNull(op, "OpticalShop scene must be present in EditorBuildSettings.");
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
        }
    }
}
