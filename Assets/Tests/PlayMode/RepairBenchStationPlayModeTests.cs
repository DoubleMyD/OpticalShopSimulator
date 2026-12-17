using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.RepairWorkbench.UI;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Services;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace OpticalShop.PlayMode.Tests
{
    public class RepairBenchStationPlayModeTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";

        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;
        private float _previousTimeScale;

        private sealed class RecordingAudioPort : IAudioPort
        {
            public readonly List<SoundCueId> PlayedCues = new List<SoundCueId>();
            public readonly List<SoundCueId> StoppedCues = new List<SoundCueId>();

            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) => StoppedCues.Add(cueId);
        }

        private sealed class ScriptedRandomProvider : IRandomProvider
        {
            private readonly Queue<int> _ints = new Queue<int>();
            private readonly int _fallbackInt;

            public ScriptedRandomProvider(params int[] ints)
            {
                if (ints != null && ints.Length > 0)
                {
                    foreach (int v in ints) _ints.Enqueue(v);
                    _fallbackInt = ints[ints.Length - 1];
                }
                else
                {
                    _fallbackInt = 0;
                }
            }

            public int Next(int minInclusive, int maxExclusive)
            {
                int raw = _ints.Count > 0 ? _ints.Dequeue() : _fallbackInt;
                return Math.Clamp(raw, minInclusive, Math.Max(minInclusive, maxExclusive - 1));
            }

            public double NextDouble() => 0.5;
            public float Range(float minInclusive, float maxInclusive) => minInclusive;
        }

        [SetUp]
        public void SetUp()
        {
            _previousLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            _previousTimeScale = Time.timeScale;

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;

            var station = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            if (station != null)
            {
                station.SetAudioPort(null);
                station.SetRandomProvider(null);
                station.SetProgressionRepository(null);
                station.SetCustomerRepository(null);
                station.SetStationTier(1);
                station.ResetState();
            }

            for (int i = 0; i < _spawnedObjects.Count; i++)
            {
                if (_spawnedObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_spawnedObjects[i]);
                }
            }
            _spawnedObjects.Clear();

            var hub = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (hub != null && hub.IsVisible)
            {
                hub.CloseHub();
            }

            Cursor.lockState = _previousLockState;
            Cursor.visible = _previousCursorVisible;

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetLensCutterOperating(false);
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

        private (GameObject customerGo, CustomerStateMachine fsm, DomainCustomer domainCustomer) CreateWaitingForRepairCustomer(
            GameCompositionRoot gcr,
            DomainRepairTaskType taskType)
        {
            var customerGo = new GameObject($"PlayModeRepairCustomer_{taskType}");
            _spawnedObjects.Add(customerGo);

            var fsm = customerGo.AddComponent<CustomerStateMachine>();
            var order = new CustomerOrderRequest(
                CustomerRequestType.GlassesRepair,
                frameItemId: null,
                lensItemId: null,
                repairTaskIndex: (int)taskType);
            var domainCustomer = new DomainCustomer(fsm.CustomerId, CustomerArchetype.Standard, order);
            domainCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            domainCustomer.TransitionTo(CustomerStateId.WaitingForRepair);
            gcr.CustomerRepository.AddCustomer(domainCustomer);

            fsm.SetRequest(CustomerRequest.CreateRepairJob(taskType));
            return (customerGo, fsm, domainCustomer);
        }

        [UnityTest]
        public IEnumerator Given_RepairCustomer_When_FirstMissesAndSecondSucceeds_Then_RoutesToCheckoutWithBaseFee()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station, "RepairWorkbenchStation must exist in OpticalShop.unity.");
            Assert.AreEqual(StationType.RepairWorkbench, station.Type, "RepairWorkbenchStation._type must be StationType.RepairWorkbench.");
            var presenter = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchPresenter>(FindObjectsInactive.Include);
            Assert.IsNotNull(presenter, "RepairWorkbenchPresenter must exist in OpticalShop.unity.");
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var wallet = gcr.WalletRepository.GetWallet();
            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            decimal cashBefore = wallet.Balance;
            int xpBefore = repEngine.CurrentXP;

            var (customerGo, fsm, domainCustomer) = CreateWaitingForRepairCustomer(gcr, DomainRepairTaskType.LooseScrew);

            // Repair jobs bypass the optical Pre-Service Price Sensitivity Gate (GDD §6)
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, domainCustomer.EvaluatePriceAtDesk(999m, 999m));

            station.NotifyCustomerArrived(customerGo);
            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);
            Assert.IsTrue(station.CanInteract(player));
            Assert.AreEqual(UiStringKeys.PromptRepairStart, station.InteractionPromptText);

            station.Interact(player);
            yield return null;

            Assert.IsTrue(station.HasActiveSession);
            var session = station.ActiveSession;
            Assert.IsNotNull(session);
            Assert.AreEqual(DomainRepairTaskType.LooseScrew, session.TaskType);
            Assert.AreEqual(2, session.AttemptsRemaining);

            // 1st attempt: hold [E] past 85% over-torque -> RepairSlip, session stays active with 1 attempt left, 0 XP penalty
            session.SetHoldingScrew(true);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairScrewDriver);
            session.Tick(2.3f); // 0.92 torque (> 0.85 over-torque)
            var strike1 = session.ReleaseLooseScrew();
            Assert.IsFalse(strike1.IsSuccess);
            Assert.IsTrue(session.IsActive, "Two-Strike Tolerance must allow 2nd attempt after 1st miss.");
            Assert.AreEqual(1, session.AttemptsRemaining);
            CollectionAssert.Contains(audioSpy.StoppedCues, SoundCueId.RepairScrewDriver);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairSlip);
            Assert.AreEqual(xpBefore, repEngine.CurrentXP);
            Assert.AreEqual(cashBefore, wallet.Balance);

            // 2nd attempt: release inside green non-bullseye zone (0.65 within 0.60..0.85, outside 0.70..0.80)
            session.SetHoldingScrew(true);
            session.Tick(1.625f); // 1.625 / 2.5 = 0.65 torque
            var hit2 = session.ReleaseLooseScrew();
            yield return null;

            Assert.IsTrue(hit2.IsSuccess);
            Assert.IsFalse(station.HasActiveSession);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairComplete);

            // Critical WF-004 rule: zero direct cash/XP payout at bench; customer routes to Checkout Register
            Assert.AreEqual(cashBefore, wallet.Balance, "Repair bench must not credit Wallet directly.");
            Assert.AreEqual(xpBefore, repEngine.CurrentXP, "Repair bench must not award XP directly.");

            var ticket = station.LastCompletedRepairTicket;
            Assert.IsNotNull(ticket);
            Assert.AreEqual(DomainRepairTaskType.LooseScrew, ticket.TaskType);
            Assert.IsFalse(ticket.IsFirstAttemptBullseye);
            Assert.IsFalse(ticket.HasUltrasonicDeepClean);
            Assert.AreEqual(20.00m, ticket.BaseFee);
            Assert.AreEqual(0m, ticket.PerfectTip);
            Assert.AreEqual(0m, ticket.UltrasonicSurcharge);

            Assert.AreEqual(CustomerStateId.AtCheckoutRegister, domainCustomer.CurrentState);
            Assert.IsNotNull(domainCustomer.CompletedRepair);
            Assert.AreEqual(20.00m, domainCustomer.CompletedRepair.BaseFee);
            Assert.IsInstanceOf<CheckoutCashRegisterState>(fsm.CurrentState);
            Assert.IsTrue(fsm.Request.RepairCompleted);
            Assert.AreEqual(20f, fsm.Request.RepairBaseFee, 0.001f);
        }

        [UnityTest]
        public IEnumerator Given_RepairCustomer_When_SecondAttemptMisses_Then_TransitionsToExitAngryWithMinus5Xp()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var wallet = gcr.WalletRepository.GetWallet();
            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            repEngine.AddXP(100, "Test XP floor buffer", DayPhase.Open);
            decimal cashBefore = wallet.Balance;
            int xpBefore = repEngine.CurrentXP;

            var (customerGo, fsm, domainCustomer) = CreateWaitingForRepairCustomer(gcr, DomainRepairTaskType.BentFrame);
            station.NotifyCustomerArrived(customerGo);

            var session = station.StartRepairSession(DomainRepairTaskType.BentFrame);
            Assert.IsNotNull(session);

            // 1st attempt miss (outside ±8° green zone) -> RepairBendCreak + RepairSlip, 0 XP change
            var strike1 = session.SubmitBentFrameAngle(25.0f);
            Assert.IsFalse(strike1.IsSuccess);
            Assert.IsTrue(session.IsActive);
            Assert.AreEqual(1, session.AttemptsRemaining);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairBendCreak);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairSlip);
            Assert.AreEqual(xpBefore, repEngine.CurrentXP, "1st strike must not charge -5 XP.");

            // 2nd attempt miss -> ExitAngryState, $0, exact -5 XP once (no duplicate -10 XP)
            var strike2 = session.SubmitBentFrameAngle(-25.0f);
            yield return null;

            Assert.IsFalse(strike2.IsSuccess);
            Assert.IsFalse(station.HasActiveSession);
            Assert.IsNull(station.LastCompletedRepairTicket);
            Assert.AreEqual(cashBefore, wallet.Balance, "Failed repair must pay $0.");
            Assert.AreEqual(xpBefore - 5, repEngine.CurrentXP, "2nd-strike repair failure must deduct -5 XP exactly once.");
            Assert.AreEqual(CustomerStateId.ExitAngry, domainCustomer.CurrentState);
            Assert.IsInstanceOf<ExitAngryState>(fsm.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_RepairBenchT1AndT2_When_BentFrameAndBrokenArmCompletedOnFirstAttempt_Then_EnforcesTieredFeesRep2GatingBullseyeTipAndUltrasonicAncillarySplit()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var wallet = gcr.WalletRepository.GetWallet();
            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            var progression = gcr.ShopProgressionRepository.GetProgression();

            // 1. Rep Level 1: Broken Arm is locked; T1 Bent Frame 2-pass 1st-attempt bullseye yields $25 + $6.25 tip, $0 Ultrasonic
            Assert.IsTrue(station.IsTaskUnlockedAtCurrentLevel(DomainRepairTaskType.LooseScrew));
            Assert.IsTrue(station.IsTaskUnlockedAtCurrentLevel(DomainRepairTaskType.BentFrame));
            Assert.IsFalse(station.IsTaskUnlockedAtCurrentLevel(DomainRepairTaskType.BrokenArm), "Broken Arm requires Rep Level 2+.");
            Assert.IsFalse(station.HasRepairBenchT2);

            var (cust1Go, _, cust1Domain) = CreateWaitingForRepairCustomer(gcr, DomainRepairTaskType.BentFrame);
            station.NotifyCustomerArrived(cust1Go);
            var bentSession = station.StartRepairSession(DomainRepairTaskType.BentFrame);

            Assert.AreEqual(1.0f, bentSession.DomainSession.CurrentPassSpeedMultiplier, 0.001f);
            var pass1 = bentSession.SubmitBentFrameAngle(1.5f); // Inside ±3° bullseye
            Assert.IsTrue(pass1.IsSuccess);
            Assert.IsTrue(bentSession.IsActive);
            Assert.AreEqual(2, bentSession.CurrentBentFramePass);
            Assert.AreEqual(1.15f, bentSession.DomainSession.CurrentPassSpeedMultiplier, 0.001f, "Bent Frame pass 2 must be 15% faster.");

            var pass2 = bentSession.SubmitBentFrameAngle(-2.0f); // Both passes bullseye on 1st attempt
            yield return null;

            Assert.IsTrue(pass2.IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairBendCreak);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairComplete);
            Assert.IsNotNull(cust1Domain.CompletedRepair);
            Assert.AreEqual(25.00m, cust1Domain.CompletedRepair.BaseFee);
            Assert.AreEqual(6.25m, cust1Domain.CompletedRepair.PerfectTip);
            Assert.AreEqual(0m, cust1Domain.CompletedRepair.UltrasonicSurcharge, "T1 bench must never add Ultrasonic surcharge.");
            station.ResetState();

            // 2. Advance to Rep Level 2+ & unlock Repair Bench T2 ($1,000, Rep 4+)
            repEngine.AddXP(1700, "Reach Rep 4 for T2 test", DayPhase.Night);
            Assert.GreaterOrEqual(repEngine.CurrentLevel, 4);
            Assert.IsTrue(station.IsTaskUnlockedAtCurrentLevel(DomainRepairTaskType.BrokenArm), "Broken Arm must unlock at Rep Level 2+.");

            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.RepairBenchT2Id));
            Assert.IsTrue(station.HasRepairBenchT2);
            Assert.AreEqual(2, station.EffectiveStationTier);

            // Verify T2 +30% wider zones on Loose Screw
            var t2ZoneCheck = station.StartRepairSession(DomainRepairTaskType.LooseScrew);
            Assert.AreEqual(0.325f, t2ZoneCheck.DomainSession.LooseScrewGreenWidth, 0.0001f);
            Assert.AreEqual(0.130f, t2ZoneCheck.DomainSession.LooseScrewBullseyeWidth, 0.0001f);
            station.ResetState();

            // 3. T2 Broken Arm (6-arm caddy) 1st-attempt match -> $35 base + $8.75 tip (excluding $10 Ultrasonic) + $10 Ultrasonic
            decimal cashBeforeArm = wallet.Balance;
            int xpBeforeArm = repEngine.CurrentXP;

            var (cust2Go, fsm2, cust2Domain) = CreateWaitingForRepairCustomer(gcr, DomainRepairTaskType.BrokenArm);
            station.NotifyCustomerArrived(cust2Go);
            var armSession = station.StartRepairSession(
                DomainRepairTaskType.BrokenArm,
                includeUltrasonicIfT2: true,
                forcedArmSide: TempleArmSide.Right,
                forcedArmColor: TempleArmColor.Silver);

            Assert.AreEqual(6, armSession.ArmCaddyOptions.Length, "Broken Arm caddy must contain all 6 arms (2 sides x 3 colors).");
            armSession.SelectCaddyArm(TempleArmSide.Right, TempleArmColor.Silver);
            var armOutcome = armSession.PinSelectedArm();
            yield return null;

            Assert.IsTrue(armOutcome.IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairPartSnap);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairComplete);
            Assert.AreEqual(cashBeforeArm, wallet.Balance, "Broken Arm T2 must still settle at Checkout, not at the bench.");
            Assert.AreEqual(xpBeforeArm, repEngine.CurrentXP);

            var armTicket = cust2Domain.CompletedRepair;
            Assert.IsNotNull(armTicket);
            Assert.AreEqual(DomainRepairTaskType.BrokenArm, armTicket.TaskType);
            Assert.IsTrue(armTicket.IsFirstAttemptBullseye);
            Assert.IsTrue(armTicket.HasUltrasonicDeepClean);
            Assert.AreEqual(35.00m, armTicket.BaseFee);
            Assert.AreEqual(8.75m, armTicket.PerfectTip, "+25% tip must apply only to $35 base fee, excluding $10 Ultrasonic.");
            Assert.AreEqual(10.00m, armTicket.UltrasonicSurcharge);
            Assert.AreEqual(45.00m, armTicket.TotalCheckoutSubtotal);
            Assert.AreEqual(53.75m, armTicket.TotalCheckoutWithTip);
            Assert.IsInstanceOf<CheckoutCashRegisterState>(fsm2.CurrentState);

            // Verify downstream Cash Register settlement splits Core ($35) vs Ancillary ($18.75) and grants +13 XP (+8 +5)
            var register = CashRegisterSession.CreateForRepairCheckout(
                armTicket,
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.CardPos,
                Array.Empty<ProductItem>(),
                new ScriptedRandomProvider(0));
            var checkoutRes = gcr.CheckoutUseCase.Execute(register, cust2Domain.Id, hasActiveGraffiti: false, currentPhase: DayPhase.Night);
            Assert.IsTrue(checkoutRes.IsSuccess);
            Assert.AreEqual(53.75m, checkoutRes.Value.TotalCollected);
            Assert.AreEqual(35.00m, checkoutRes.Value.CoreServiceRevenue);
            Assert.AreEqual(18.75m, checkoutRes.Value.AncillaryRevenue);
            Assert.AreEqual(xpBeforeArm + 13, repEngine.CurrentXP);
        }

        [UnityTest]
        public IEnumerator Given_WaitingForRepairCustomerAndActiveBench_When_PatienceTickedAndSafetyResetRuns_Then_PatienceNeverFreezesAndSafetyCleansUpWithoutPenalty()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            int xpBefore = repEngine.CurrentXP;

            var (customerGo, _, domainCustomer) = CreateWaitingForRepairCustomer(gcr, DomainRepairTaskType.LooseScrew);
            station.NotifyCustomerArrived(customerGo);
            var session = station.StartRepairSession(DomainRepairTaskType.LooseScrew);
            session.SetHoldingScrew(true);
            Assert.IsTrue(station.HasActiveSession);
            Assert.IsTrue(gcr.HasActiveStationInteraction());

            // GDD §6: WaitingForRepairState decays at seated 1.0 u/s (1.25x with graffiti) and is NEVER frozen by Cutter or Repair Bench
            gcr.SetLensCutterOperating(true);
            float patienceBefore = domainCustomer.Patience.CurrentPatience;
            gcr.TickDomainCustomerPatience(4.0f, hasActiveGraffiti: true, hasBoxClutterInLane: false);
            Assert.AreEqual(patienceBefore - 5.0f, domainCustomer.Patience.CurrentPatience, 0.01f,
                "WaitingForRepair patience must decay at seated 1.0 u/s * 1.25x graffiti even when Cutter and Repair Bench are active.");

            // WorkbenchSafetyAdapter (540s forced close / bedtime safety) must abort active repair session cleanly with 0 XP penalty
            var safetyAdapter = new WorkbenchSafetyAdapter(gcr.Inventory, gcr.ShopProgressionRepository);
            safetyAdapter.EjectActiveSlotsToShelves();
            yield return null;

            Assert.IsFalse(station.HasActiveSession, "Safety reset must cancel active RepairWorkbenchSession.");
            Assert.AreEqual(StationLifecycleState.Available, station.LifecycleState);
            CollectionAssert.Contains(audioSpy.StoppedCues, SoundCueId.RepairScrewDriver);
            Assert.AreEqual(xpBefore, repEngine.CurrentXP, "Safety cleanup must never charge -5 XP failure penalty.");
        }
    }
}
