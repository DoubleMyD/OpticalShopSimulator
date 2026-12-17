using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.RepairWorkbench;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;

namespace OpticalShop.PlayMode.Tests
{
    public class CustomerRosterAndCapacityPlayModeTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";

        private float _previousTimeScale;
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;

        private sealed class RecordingAudioPort : IAudioPort
        {
            public readonly List<SoundCueId> PlayedCues = new List<SoundCueId>();

            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) { }

            public int CountOf(SoundCueId cueId)
            {
                int count = 0;
                for (int i = 0; i < PlayedCues.Count; i++)
                {
                    if (PlayedCues[i] == cueId) count++;
                }
                return count;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _previousTimeScale = Time.timeScale;
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;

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

            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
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

        private static CustomerStateMachine FindCustomerByScriptedSlot(CustomerManager cm, int slotNumber)
        {
            foreach (var fsm in cm.ActiveCustomers)
            {
                if (fsm?.DomainCustomer != null && fsm.DomainCustomer.OrderRequest.ScriptedSlotNumber == slotNumber)
                    return fsm;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator Given_Day1OpenShop_When_SimulatedClockTicks_Then_SpawnsScripted3Then2MoreWithin450s()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.IsInitialized);

            // Starter boxes must NOT auto-spawn on Awake/Start (IMP-013/IMP-020 save isolation boundary)
            Assert.AreEqual(0, gcr.Inventory.GetBoxedQuantity("frame_plastic_square"));
            Assert.AreEqual(0, gcr.Inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(0, gcr.Inventory.GetBoxedQuantity("acc_microfiber"));

            gcr.InitializeDay1StarterBoxes();
            Assert.AreEqual(5, gcr.Inventory.GetBoxedQuantity("frame_plastic_square"));
            Assert.AreEqual(5, gcr.Inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(1, gcr.Inventory.GetBoxedQuantity("acc_microfiber"));
            Assert.AreEqual(250.00m, gcr.WalletRepository.GetWallet().Balance);

            // SkipGuidedPrompts must NOT suppress scripted Day 1 customers
            gcr.ShopProgressionRepository.GetProgression().SetSkipGuidedPrompts(true);

            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm, "CustomerManager must exist in OpticalShop.unity.");
            cm.AutoTickInUpdate = false;

            var audioSpy = new RecordingAudioPort();
            gcr.SetAudioPort(audioSpy);
            cm.SetAudioPort(audioSpy);
            gcr.SetRandomProvider(new DefaultRandomProvider(42));

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;

            // Reset audio spy after OpenShop door bell chime so we isolate customer entry chimes
            audioSpy.PlayedCues.Clear();

            // Before 10s: zero customers
            cm.Tick(9.5f);
            Assert.AreEqual(0, cm.ActiveCustomerCount);

            // At 10s: C1 (Standard LooseScrew Repair, no impulse)
            cm.Tick(0.5f);
            Assert.AreEqual(1, cm.ActiveCustomerCount);
            Assert.AreEqual(1, audioSpy.CountOf(SoundCueId.DoorBellChime));

            var c1Fsm = FindCustomerByScriptedSlot(cm, 1);
            Assert.IsNotNull(c1Fsm);
            var c1 = c1Fsm.DomainCustomer;
            Assert.AreEqual(CustomerArchetypeType.Standard, c1.Archetype.Type);
            Assert.AreEqual(CustomerRequestType.GlassesRepair, c1.OrderRequest.RequestType);
            Assert.AreEqual(0, c1.OrderRequest.RepairTaskIndex);
            Assert.AreEqual(ImpulseOverrideMode.Disabled, c1.OrderRequest.ImpulseOverride);

            // Early trigger: C1 -> WaitingForRepair spawns C2 immediately before 90s
            c1Fsm.TransitionTo<RepairWorkbenchMinigameState>();
            cm.Tick(0.5f);
            Assert.AreEqual(2, cm.ActiveCustomerCount, "C2 must spawn immediately after C1 enters WaitingForRepair.");
            Assert.AreEqual(2, audioSpy.CountOf(SoundCueId.DoorBellChime));

            var c2Fsm = FindCustomerByScriptedSlot(cm, 2);
            Assert.IsNotNull(c2Fsm);
            var c2 = c2Fsm.DomainCustomer;
            Assert.AreEqual(CustomerArchetypeType.Standard, c2.Archetype.Type);
            Assert.AreEqual(CustomerRequestType.PrescriptionGlasses, c2.OrderRequest.RequestType);
            Assert.IsTrue(c2.OrderRequest.ForceFairPrice);
            Assert.IsTrue(c2.OrderRequest.ForceSphereOnlyExam);
            Assert.AreEqual(ForcedPaymentMethod.Cash, c2.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.Disabled, c2.OrderRequest.ImpulseOverride);

            // Early trigger: C2 -> WaitingForGlasses spawns C3 immediately before 180s
            c2Fsm.TransitionTo<WaitingForGlassesState>();
            cm.Tick(0.5f);
            Assert.AreEqual(3, cm.ActiveCustomerCount, "C3 must spawn immediately after C2 enters WaitingForGlasses.");
            Assert.AreEqual(3, audioSpy.CountOf(SoundCueId.DoorBellChime));

            var c3Fsm = FindCustomerByScriptedSlot(cm, 3);
            Assert.IsNotNull(c3Fsm);
            var c3 = c3Fsm.DomainCustomer;
            Assert.AreEqual(CustomerArchetypeType.Standard, c3.Archetype.Type);
            Assert.AreEqual(CustomerRequestType.PrescriptionGlasses, c3.OrderRequest.RequestType);
            Assert.IsTrue(c3.OrderRequest.ForceFairPrice);
            Assert.AreEqual(ForcedPaymentMethod.CardPos, c3.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.GuaranteedIfInStock, c3.OrderRequest.ImpulseOverride);

            // Before 240s, C4 and C5 have not spawned
            float elapsed = cm.ActiveRoster.ElapsedTime;
            if (elapsed < 239f)
            {
                cm.Tick(239f - elapsed);
            }
            Assert.AreEqual(3, cm.ActiveCustomerCount);

            // Advance from 239s through 450s -> C4 and C5 spawn
            for (int i = 0; i < 211; i++)
            {
                cm.Tick(1f);
            }
            Assert.AreEqual(5, cm.ActiveRoster.ActualSpawnedOpticalCount + cm.ActiveRoster.ActualSpawnedRepairCount);
            Assert.IsTrue(cm.ActiveRoster.IsRosterFullySpawned);
            Assert.AreEqual(5, cm.ActiveCustomerCount);

            // Further ticks past 450s do not spawn beyond 5
            cm.Tick(20f);
            Assert.AreEqual(5, cm.ActiveCustomerCount);

            // Clear all 5 customers and verify [T] Early Close becomes live in OpticalShop.unity
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(hud);
            hud.EnsureInitialized();

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            desk?.ResetState();
            var bench = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            bench?.ReleaseStation();

            var activeSnapshot = cm.ActiveCustomers.ToList();
            for (int i = 0; i < activeSnapshot.Count; i++)
            {
                activeSnapshot[i].TransitionTo<ExitSatisfiedState>();
            }
            yield return null;

            Assert.AreEqual(0, cm.ActiveCustomerCount);
            Assert.IsTrue(gcr.IsEarlyCloseEligible(), "[T] Early Close must become eligible once all Day 1 customers exit.");

            hud.Presenter.RefreshView();
            Assert.IsTrue(hud.IsEarlyClosePromptVisible);

            var closeRes = gcr.TryTriggerEarlyClose();
            Assert.IsTrue(closeRes.IsSuccess, closeRes.Error);
            Assert.AreEqual(DayPhase.Night, gcr.DayCycleRepository.GetDayCycle().CurrentPhase);
        }

        [UnityTest]
        public IEnumerator Given_StoreCap4_When_5CustomersArrive_Then_5thWaitsInExteriorQueueUntilSlotOpens()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm);
            cm.AutoTickInUpdate = false;

            var audioSpy = new RecordingAudioPort();
            gcr.SetAudioPort(audioSpy);
            cm.SetAudioPort(audioSpy);
            gcr.SetRandomProvider(new DefaultRandomProvider(77));

            Assert.AreEqual(4, cm.StoreCap);
            Assert.AreEqual(2, cm.ActiveWaitingSeatCount, "OpticalShop.unity must start with 2 active waiting seats.");

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;
            audioSpy.PlayedCues.Clear();

            // Advance Day 1 roster to 450s without exiting customers so all 5 arrive
            cm.Tick(10f);
            cm.Tick(80f);
            cm.Tick(90f);
            cm.Tick(270f);

            Assert.AreEqual(5, cm.ActiveCustomerCount);
            Assert.AreEqual(4, cm.InteriorCustomerCount);
            Assert.AreEqual(1, cm.ExteriorQueueCount);
            Assert.AreEqual(4, audioSpy.CountOf(SoundCueId.DoorBellChime), "Only 4 admitted customers should chime the door bell.");

            var exteriorCustomer = cm.ActiveCustomers.FirstOrDefault(c => c.CurrentState is ExteriorQueueState);
            Assert.IsNotNull(exteriorCustomer, "5th customer must wait in ExteriorQueueState when StoreCap=4.");
            Assert.AreEqual(CustomerLifecycleStage.ExteriorWaiting, exteriorCustomer.LifecycleStage);

            // Exit an interior customer -> 5th promotes FIFO into interior and chimes DoorBellChime
            var interiorCustomer = cm.ActiveCustomers.First(c => !(c.CurrentState is ExteriorQueueState));
            interiorCustomer.TransitionTo<ExitSatisfiedState>();
            yield return null;

            Assert.AreEqual(4, cm.InteriorCustomerCount);
            Assert.AreEqual(0, cm.ExteriorQueueCount);
            Assert.IsFalse(exteriorCustomer.CurrentState is ExteriorQueueState, "5th customer must enter shop when interior slot opens.");
            Assert.AreEqual(5, audioSpy.CountOf(SoundCueId.DoorBellChime));
        }

        [UnityTest]
        public IEnumerator Given_LoungePurchased_When_OpenShopStarts_Then_InteriorCapacityIncreasesTo6()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm);
            cm.AutoTickInUpdate = false;
            gcr.SetRandomProvider(new DefaultRandomProvider(108));

            Assert.AreEqual(4, cm.StoreCap);
            Assert.AreEqual(2, cm.ActiveWaitingSeatCount);

            // Seed Rep Lv 3 and purchase Lounge (+2 seats -> 6-Cap)
            gcr.ReputationRepository.GetReputationEngine().LoadXP(900);
            var progression = gcr.ShopProgressionRepository.GetProgression();
            progression.UnlockUpgrade(ShopUpgradeCatalog.SeatingLoungeId);
            progression.SetSeatingExpansions(1);

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;

            Assert.AreEqual(6, cm.StoreCap);
            Assert.AreEqual(4, cm.ActiveWaitingSeatCount, "Lounge purchase must enable +2 seats (total 4).");

            // Spawn 7 customers (Lv3 has 9) -> 6 admitted inside, 7th in exterior queue
            for (int t = 0; t < 450 && cm.ActiveCustomerCount < 7; t += 5)
            {
                cm.Tick(5f);
            }

            Assert.GreaterOrEqual(cm.ActiveCustomerCount, 7);
            Assert.AreEqual(6, cm.InteriorCustomerCount);
            Assert.AreEqual(cm.ActiveCustomerCount - 6, cm.ExteriorQueueCount);

            var seventhInExterior = cm.ActiveCustomers.FirstOrDefault(c => c.CurrentState is ExteriorQueueState);
            Assert.IsNotNull(seventhInExterior);

            // Purchase Luxury Sofa (+2 seats -> 8-Cap) -> seats expand to 6 and 7th promotes inside
            progression.UnlockUpgrade(ShopUpgradeCatalog.SeatingLuxurySofaId);
            progression.SetSeatingExpansions(2);
            gcr.SyncSeatingCapacityFromProgression();

            Assert.AreEqual(8, cm.StoreCap);
            Assert.AreEqual(6, cm.ActiveWaitingSeatCount, "Luxury Sofa purchase must enable +2 seats (total 6).");
            Assert.AreEqual(0, cm.ExteriorQueueCount);
            Assert.IsFalse(seventhInExterior.CurrentState is ExteriorQueueState);
        }

        [UnityTest]
        public IEnumerator Given_OutOfStockFrames_When_CustomerEntersFrontDesk_Then_TransitionsToExitNeutralWithZeroXp()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var cm = gcr.CustomerManager;
            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(cm);
            Assert.IsNotNull(desk);
            desk.ResetState();
            cm.AutoTickInUpdate = false;

            var audioSpy = new RecordingAudioPort();
            gcr.SetAudioPort(audioSpy);
            cm.SetAudioPort(audioSpy);
            gcr.SetRandomProvider(new DefaultRandomProvider(55));

            // Stock lenses ONLY; leave all frame SKUs at 0 on-hand
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("lens_clear", 5));
            Assert.AreEqual(0, gcr.Inventory.GetOnHandQuantity("frame_plastic_square"));

            var rep = gcr.ReputationRepository.GetReputationEngine();
            int xpBefore = rep.CurrentXP;

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;
            audioSpy.PlayedCues.Clear();

            // Spawn C1 (Repair) then trigger C2 (Optical)
            cm.Tick(10f);
            var c1Fsm = FindCustomerByScriptedSlot(cm, 1);
            c1Fsm.TransitionTo<RepairWorkbenchMinigameState>();
            cm.Tick(0.5f);

            var c2Fsm = FindCustomerByScriptedSlot(cm, 2);
            Assert.IsNotNull(c2Fsm);
            var c2Domain = c2Fsm.DomainCustomer;
            Assert.IsFalse(c2Domain.OrderRequest.HasGeneratedOpticalOrder);

            desk.ResetState();
            desk.NotifyCustomerArrived(c2Fsm.gameObject);
            yield return null;

            Assert.AreEqual(CustomerStateId.ExitNeutral, c2Domain.CurrentState);
            Assert.IsInstanceOf<ExitNeutralState>(c2Fsm.CurrentState);
            Assert.AreEqual(xpBefore, rep.CurrentXP, "ExitNeutral out-of-stock must apply 0 XP.");
            Assert.AreEqual(0, audioSpy.CountOf(SoundCueId.CustomerWalkout), "Out-of-stock ExitNeutral must not play walkout SFX.");
            Assert.IsFalse(desk.IsDeskBusy, "Desk must release immediately on ExitNeutral.");
        }

        [UnityTest]
        public IEnumerator Given_ActiveRepairCustomer_When_SecondRepairDuePast480s_Then_HeldAndDroppedAtWindowCloseExcludedFromRTarget()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm);
            cm.AutoTickInUpdate = false;
            gcr.SetRandomProvider(new DefaultRandomProvider(88));

            // Advance to Day 2 at Rep Lv 3 (N_base = 9, N_repair = 2)
            gcr.ReputationRepository.GetReputationEngine().LoadXP(900);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);
            Assert.IsTrue(gcr.AdvanceDayUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;

            var roster = cm.ActiveRoster;
            Assert.IsNotNull(roster);
            Assert.AreEqual(2, roster.DayNumber);
            Assert.AreEqual(3, roster.SnapshottedRepLevel);
            Assert.AreEqual(2, roster.BaselineRepairCount);

            // Tick across [0, 460s] while keeping the 1st repair customer active (never completing it)
            for (int sec = 0; sec < 460; sec++)
            {
                cm.Tick(1f);
            }

            Assert.AreEqual(1, roster.ActualSpawnedRepairCount, "D18 1-active-repair cap must prevent spawning 2nd repair while 1st is active.");
            Assert.IsTrue(
                roster.Entries.Any(e => e.Status == RosterEntryStatus.HeldForRepairCap),
                "2nd repair must be held in HeldForRepairCap.");

            // Cross 480s window close -> held repair drops without penalty and is excluded from R_target
            cm.Tick(20f);
            Assert.IsTrue(roster.IsServiceWindowClosed);
            Assert.AreEqual(1, roster.ActualSpawnedRepairCount);
            Assert.AreEqual(1, roster.DroppedRepairCount);

            decimal baselineTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(3, gcr.CatalogProvider);
            decimal actualTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(
                3,
                roster.ActualSpawnedOpticalCount,
                roster.ActualSpawnedRepairCount,
                gcr.CatalogProvider);

            Assert.Less(actualTarget, baselineTarget, "R_target must exclude dropped repair entries.");
        }

        [UnityTest]
        public IEnumerator Given_UnifiedPatienceModifiersAndDepletion_When_TickedInOpticalShopScene_Then_Enforces125xGraffiti120xBlocked200xGraceCutterFreezeAndWalkoutAudioOnce()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm);
            cm.AutoTickInUpdate = false;

            var audioSpy = new RecordingAudioPort();
            gcr.SetAudioPort(audioSpy);
            cm.SetAudioPort(audioSpy);
            gcr.SetRandomProvider(new DefaultRandomProvider(42));

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            yield return null;
            audioSpy.PlayedCues.Clear();

            // Spawn C1 (Standard Repair) -> WaitingForRepair, and C2 (Standard Optical) -> WaitingForGlasses
            cm.Tick(10f);
            var c1Fsm = FindCustomerByScriptedSlot(cm, 1);
            Assert.IsNotNull(c1Fsm);
            var c1Domain = c1Fsm.DomainCustomer;
            var c1Patience = c1Fsm.Patience;

            // Standing decay rate with graffiti (1.25x), blocked lanes (1.20x), closing grace (2.00x):
            // 2.0 * 1.25 * 1.20 * 2.00 = 6.0 u/s
            c1Patience.SetBlockedLanesPenalty(true);
            c1Patience.SetGraffitiPenalty(true);
            c1Patience.SetClosingAccelerated(true);
            Assert.AreEqual(6.0f, c1Patience.EffectiveDecayRate, 0.001f);

            // C1 enters Repair bench (seated 1.0 u/s, NOT frozen by Lens Cutter)
            c1Fsm.TransitionTo<RepairWorkbenchMinigameState>();
            cm.Tick(0.5f); // Spawns C2
            var c2Fsm = FindCustomerByScriptedSlot(cm, 2);
            Assert.IsNotNull(c2Fsm);
            c2Fsm.TransitionTo<WaitingForGlassesState>();

            c1Patience.SetBlockedLanesPenalty(false);
            c1Patience.SetGraffitiPenalty(false);
            c1Patience.SetClosingAccelerated(false);
            Assert.AreEqual(1.0f, c1Patience.EffectiveDecayRate, 0.001f);

            // Activate graffiti (1.25x) and Lens Cutter freeze -> C2 freezes (0.0), C1 stays 1.25 u/s
            gcr.RivalRepository.GetRivalShop().Attacks.ApplyGraffiti(2);
            gcr.SetLensCutterOperating(true);
            Assert.AreEqual(0f, c2Fsm.Patience.EffectiveDecayRate, 0.001f, "Cutter freeze must override WaitingForGlassesState to 0 u/s.");
            Assert.AreEqual(1.25f, c1Patience.EffectiveDecayRate, 0.001f, "WaitingForRepairState must NOT freeze during Lens Cutter.");

            // Checkout pauses decay to 0
            c2Fsm.TransitionTo<CheckoutCashRegisterState>();
            Assert.AreEqual(0f, c2Fsm.Patience.EffectiveDecayRate, 0.001f);

            // Deplete C1 patience to 0 -> ExitWalkoutState, -15 XP once, CustomerWalkout audio once
            var rep = gcr.ReputationRepository.GetReputationEngine();
            rep.LoadXP(100);
            int xpBeforeWalkout = rep.CurrentXP;

            gcr.TickDomainCustomerPatience(120f, hasActiveGraffiti: true, hasBoxClutterInLane: false);
            yield return null;

            Assert.AreEqual(CustomerStateId.ExitWalkout, c1Domain.CurrentState);
            Assert.IsInstanceOf<ExitWalkoutState>(c1Fsm.CurrentState);
            Assert.AreEqual(xpBeforeWalkout - 15, rep.CurrentXP, "Walkout must apply -15 XP once.");
            Assert.AreEqual(1, audioSpy.CountOf(SoundCueId.CustomerWalkout), "CustomerWalkout cue must play once.");

            // Additional patience ticks must not double-charge XP or replay walkout cue
            gcr.TickDomainCustomerPatience(20f, hasActiveGraffiti: true, hasBoxClutterInLane: false);
            yield return null;

            Assert.AreEqual(xpBeforeWalkout - 15, rep.CurrentXP);
            Assert.AreEqual(1, audioSpy.CountOf(SoundCueId.CustomerWalkout));
        }
    }
}
