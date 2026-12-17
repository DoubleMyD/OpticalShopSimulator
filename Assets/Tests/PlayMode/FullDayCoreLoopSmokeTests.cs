using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.DoorSign;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.OfficeBed;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.ShopApp;
using Blocks.Gameplay.Stations.SnellenTest;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Inventory;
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
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace OpticalShop.PlayMode.Tests
{
    public class FullDayCoreLoopSmokeTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";

        private string _tempSaveDirectory;
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;
        private float _previousTimeScale;
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();
        private readonly List<string> _capturedErrorLogs = new List<string>();

        private sealed class RecordingAudioPort : IAudioPort
        {
            public readonly List<SoundCueId> PlayedCues = new List<SoundCueId>();
            public readonly List<SoundCueId> StoppedCues = new List<SoundCueId>();

            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) => StoppedCues.Add(cueId);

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
            _previousLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            _previousTimeScale = Time.timeScale;
            _capturedErrorLogs.Clear();

            _tempSaveDirectory = Path.Combine(
                Path.GetTempPath(),
                "OpticalShopFullDaySmoke_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }

            UnityEngine.Application.logMessageReceived += HandleLogMessage;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Application.logMessageReceived -= HandleLogMessage;

            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetLensCutterOperating(false);
                if (GameCompositionRoot.Instance.IsPaused)
                {
                    GameCompositionRoot.Instance.SetPaused(false);
                }
            }

            var hub = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (hub != null && hub.IsVisible)
            {
                hub.CloseHub();
            }

            var snellen = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            if (snellen != null)
            {
                snellen.SetAudioPort(null);
                if (snellen.LastSpawnedTicketItem != null)
                {
                    UnityEngine.Object.DestroyImmediate(snellen.LastSpawnedTicketItem.gameObject);
                }
                snellen.ResetState();
            }

            var cutter = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            if (cutter != null)
            {
                cutter.SetAudioPort(null);
                cutter.SetRandomProvider(null);
                cutter.SetInventoryService(null);
                cutter.SetProgressionRepository(null);
                cutter.ResetState();
            }

            var repair = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            if (repair != null)
            {
                repair.SetAudioPort(null);
                repair.SetRandomProvider(null);
                repair.SetProgressionRepository(null);
                repair.SetCustomerRepository(null);
                repair.SetStationTier(1);
                repair.ResetState();
            }

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            if (desk != null)
            {
                desk.SetAudioPort(null);
                desk.SetRandomProvider(null);
                desk.SetInventoryService(null);
                desk.SetProgressionRepository(null);
                desk.SetCustomerRepository(null);
                desk.SetPricingRepository(null);
                desk.SetCatalogProvider(null);
                desk.SetRivalRepository(null);
                desk.ResetState();
            }

            foreach (var ticket in UnityEngine.Object.FindObjectsByType<PrescriptionTicketItem>(FindObjectsInactive.Include))
            {
                if (ticket != null)
                {
                    UnityEngine.Object.DestroyImmediate(ticket.gameObject);
                }
            }

            foreach (var glasses in UnityEngine.Object.FindObjectsByType<GlassesItem>(FindObjectsInactive.Include))
            {
                if (glasses != null)
                {
                    UnityEngine.Object.DestroyImmediate(glasses.gameObject);
                }
            }

            foreach (var box in UnityEngine.Object.FindObjectsByType<DeliveryBox>(FindObjectsInactive.Include))
            {
                if (box != null)
                {
                    UnityEngine.Object.DestroyImmediate(box.gameObject);
                }
            }

            for (int i = 0; i < _spawnedObjects.Count; i++)
            {
                if (_spawnedObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_spawnedObjects[i]);
                }
            }
            _spawnedObjects.Clear();

            Cursor.lockState = _previousLockState;
            Cursor.visible = _previousCursorVisible;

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

        private void HandleLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _capturedErrorLogs.Add($"{type}: {condition}\n{stackTrace}");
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

        private static List<CustomerStateMachine> SnapshotActiveCustomers(CustomerManager cm)
        {
            var list = new List<CustomerStateMachine>();
            foreach (var fsm in cm.ActiveCustomers)
            {
                if (fsm != null) list.Add(fsm);
            }
            return list;
        }

        private static void AssembleExactChange(DeskTransactionManager txManager, decimal changeDue)
        {
            if (changeDue <= 0m)
                return;

            decimal remaining = Math.Round(changeDue, 2, MidpointRounding.AwayFromZero);
            decimal[] billsAndDollar = { 50.00m, 20.00m, 10.00m, 5.00m, 1.00m };

            for (int i = 0; i < billsAndDollar.Length; i++)
            {
                decimal denom = billsAndDollar[i];
                while (remaining >= denom)
                {
                    txManager.AddChangeDenomination(denom);
                    remaining = Math.Round(remaining - denom, 2, MidpointRounding.AwayFromZero);
                }
            }

            // Coins { 0.50m, 0.25m, 0.10m } without nickels: avoid greedy 0.25m trap on 0.30/0.40/0.80/0.90
            int cents = (int)Math.Round(remaining * 100m, MidpointRounding.AwayFromZero);
            if (cents > 0)
            {
                bool solved = false;
                for (int c50 = cents / 50; c50 >= 0 && !solved; c50--)
                {
                    for (int c25 = (cents - c50 * 50) / 25; c25 >= 0 && !solved; c25--)
                    {
                        int rem = cents - (c50 * 50) - (c25 * 25);
                        if (rem % 10 == 0)
                        {
                            int c10 = rem / 10;
                            for (int k = 0; k < c50; k++) txManager.AddChangeDenomination(0.50m);
                            for (int k = 0; k < c25; k++) txManager.AddChangeDenomination(0.25m);
                            for (int k = 0; k < c10; k++) txManager.AddChangeDenomination(0.10m);
                            solved = true;
                        }
                    }
                }
                Assert.IsTrue(solved, $"Exact change could not be assembled for {changeDue:F2}m (remaining cents={cents}).");
            }
        }

        private static void CompleteOpticalCustomerThroughStations(
            GameCompositionRoot gcr,
            CustomerDeskStation desk,
            DeskTransactionManager txManager,
            SnellenTestStation snellenStation,
            LensCutterStation cutterStation,
            GameObject player,
            CustomerStateMachine fsm,
            DomainCustomer domainCustomer,
            bool forcePerfectExam = true)
        {
            // 1. Front Desk Pre-Service Price Gate
            desk.ResetState();
            desk.NotifyCustomerArrived(fsm.gameObject);
            var priceGateRes = desk.ConfirmFrontDeskOrder(domainCustomer);
            Assert.IsTrue(priceGateRes.IsSuccess, priceGateRes.Error);
            Assert.AreNotEqual(PriceSensitivityCategory.OverBudget, priceGateRes.Value);
            Assert.IsTrue(domainCustomer.OrderRequest.HasGeneratedOpticalOrder);

            string frameId = domainCustomer.OrderRequest.FrameItemId;
            string lensId = domainCustomer.OrderRequest.LensItemId;

            // 2. Snellen Eye Exam ($0 & 0 XP at chair)
            snellenStation.ResetState();
            Assert.IsTrue(
                snellenStation.IsOccupiedBy(fsm.gameObject) || snellenStation.TryReserve(fsm.gameObject),
                "Exam chair must reserve for optical customer.");
            fsm.SetAssignedStation(snellenStation);
            fsm.TransitionTo<WaitAtStationState>();
            Assert.IsTrue(snellenStation.CanInteract(player));

            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            decimal balanceBeforeExam = wallet.Balance;
            int xpBeforeExam = rep.CurrentXP;

            snellenStation.Interact(player);
            Assert.IsTrue(snellenStation.HasActiveSession, "Snellen session must open on Interact.");
            var targetRx = snellenStation.ActiveDomainSession.TargetPrescription;

            // Phase 1: Sphere OD
            float sphereOD = forcePerfectExam ? targetRx.SphereOD : (targetRx.SphereOD > 0 ? -1.50f : 1.50f);
            snellenStation.ActiveSession.UpdateCurrentValue(sphereOD);
            snellenStation.ActiveSession.Complete();

            if (snellenStation.ActiveDomainSession != null && snellenStation.ActiveDomainSession.IsAstigmatismRequired)
            {
                snellenStation.ActiveSession.UpdateCurrentValue(targetRx.CylinderOD);
                snellenStation.ActiveSession.Complete();
                snellenStation.ActiveSession.UpdateCurrentValue(targetRx.AxisOD);
                snellenStation.ActiveSession.Complete();
            }

            // Phase 2: Sphere OS
            float sphereOS = forcePerfectExam ? targetRx.SphereOS : (targetRx.SphereOS > 0 ? -1.50f : 1.50f);
            snellenStation.ActiveSession.UpdateCurrentValue(sphereOS);
            snellenStation.ActiveSession.Complete();

            if (snellenStation.ActiveDomainSession != null && snellenStation.ActiveDomainSession.IsAstigmatismRequired)
            {
                snellenStation.ActiveSession.UpdateCurrentValue(targetRx.CylinderOS);
                snellenStation.ActiveSession.Complete();
                snellenStation.ActiveSession.UpdateCurrentValue(targetRx.AxisOS);
                snellenStation.ActiveSession.Complete();
            }

            Assert.IsFalse(snellenStation.HasActiveSession, "Snellen session must finish after all steps.");
            Assert.AreEqual(balanceBeforeExam, wallet.Balance, "$0 must be awarded at exam chair.");
            Assert.AreEqual(xpBeforeExam, rep.CurrentXP, "0 XP must be awarded at exam chair.");
            Assert.AreEqual(CustomerStateId.WaitingForGlasses, domainCustomer.CurrentState);
            if (forcePerfectExam)
            {
                Assert.IsTrue(domainCustomer.Prescription.IsPerfectFit);
            }

            // 3. Lens Cutter via ReservedOrders tray
            cutterStation.ResetState();
            string orderId = domainCustomer.Id.ToString();
            var reserveRes = gcr.Inventory.ReserveOrderForCutterTray(orderId, frameId, lensId);
            Assert.IsTrue(reserveRes.IsSuccess, reserveRes.Error);

            int cutsBefore = gcr.ShopProgressionRepository.GetProgression().InstalledCutterHead.CutsRemaining;
            Assert.IsTrue(cutterStation.CanInteract(player));
            cutterStation.Interact(player);
            Assert.IsTrue(cutterStation.HasActiveSession, "Cutter must auto-load reserved order and start session.");

            float clampDuration = cutterStation.ActiveSession.ClampDuration;
            cutterStation.ActiveSession.Tick(clampDuration);
            Assert.AreEqual(CutterExecutionStage.Cutting, cutterStation.ActiveSession.Stage);
            cutterStation.ActiveSession.Tick(4.0f);
            Assert.AreEqual(CutterExecutionStage.Releasing, cutterStation.ActiveSession.Stage);
            cutterStation.ActiveSession.Tick(clampDuration);

            Assert.IsFalse(cutterStation.HasActiveSession);
            Assert.IsTrue(cutterStation.HasFinishedProduct, "Finished glasses must sit on cutter output tray.");
            Assert.AreEqual(cutsBefore - 1, gcr.ShopProgressionRepository.GetProgression().InstalledCutterHead.CutsRemaining);
            Assert.IsFalse(gcr.Inventory.TryGetReservedOrder(orderId, out _), "Completed cut must clear ReservedOrder.");
            cutterStation.ResetState();

            // 4. Checkout Cash Register
            domainCustomer.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm.TransitionTo<CheckoutCashRegisterState>();
            desk.ResetState();
            desk.NotifyCustomerArrived(fsm.gameObject);
            var openRes = desk.OpenCheckoutRegister(domainCustomer);
            Assert.IsTrue(openRes.IsSuccess, openRes.Error);

            var session = openRes.Value;
            if (session.Channel == PaymentChannel.ContactlessPOS)
            {
                Assert.IsTrue(txManager.StartPosTapCard().IsSuccess);
                txManager.Tick(2.0f);
            }
            else
            {
                txManager.OpenCashDrawer();
                AssembleExactChange(txManager, session.ChangeDue);
                var finRes = txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open);
                Assert.IsTrue(finRes.IsSuccess, finRes.Error);
            }

            Assert.AreEqual(CustomerStateId.ExitSatisfied, domainCustomer.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_FullDay1CoreLoopExecutedAndSaved_Then_ReloadsDay2MorningWithPreservedState()
        {
            yield return LoadOpticalShopSceneAsync();

            Assert.AreNotEqual(10, UnityEngine.Application.targetFrameRate, "10 FPS debug cap must remain removed.");

#if UNITY_EDITOR
            var loadedScene = SceneManager.GetActiveScene();
            Assert.AreEqual(OpticalShopScenePath, loadedScene.path);
            int missingScripts = 0;
            foreach (var root in loadedScene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            Assert.AreEqual(0, missingScripts, "OpticalShop.unity must have zero missing script references.");
#endif

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);

            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);
            gcr.SetRandomProvider(new DefaultRandomProvider(42));

            var audioSpy = new RecordingAudioPort();
            gcr.SetAudioPort(audioSpy);

            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm, "CustomerManager must exist in OpticalShop.unity.");
            cm.AutoTickInUpdate = false;
            cm.SetAudioPort(audioSpy);

            var player = GameObject.Find("CPlayerCapsule");
            var shopPc = UnityEngine.Object.FindAnyObjectByType<ShopPCStation>(FindObjectsInactive.Include);
            var laptopHub = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            var doorSign = UnityEngine.Object.FindAnyObjectByType<DoorSignStation>(FindObjectsInactive.Include);
            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk != null ? desk.GetComponent<DeskTransactionManager>() : null;
            var snellenStation = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            var cutterStation = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            var repairStation = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>(FindObjectsInactive.Include);
            var bed = UnityEngine.Object.FindAnyObjectByType<OfficeBedStation>(FindObjectsInactive.Include);

            Assert.IsNotNull(player);
            Assert.IsNotNull(shopPc);
            Assert.IsNotNull(laptopHub);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(doorSign);
            Assert.IsNotNull(desk);
            Assert.IsNotNull(txManager);
            Assert.IsNotNull(snellenStation);
            Assert.IsNotNull(cutterStation);
            Assert.IsNotNull(repairStation);
            Assert.IsNotNull(bed);

            hud.EnsureInitialized();
            desk.ResetState();
            snellenStation.ResetState();
            cutterStation.ResetState();
            repairStation.ResetState();

            desk.SetAudioPort(audioSpy);
            snellenStation.SetAudioPort(audioSpy);
            cutterStation.SetAudioPort(audioSpy);
            repairStation.SetAudioPort(audioSpy);

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            var progression = gcr.ShopProgressionRepository.GetProgression();
            var rival = gcr.RivalRepository.GetRivalShop();

            Assert.AreEqual(1, dayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Morning, dayCycle.CurrentPhase);
            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(15, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual("LuxOptic Corp", rival.ShopName);
            Assert.AreEqual(100f, rival.Vitality, 0.01f);

            // 1. Day 1 Morning starter boxes (starts at 0, $0 debit, idempotent)
            Assert.AreEqual(0, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            gcr.InitializeDay1StarterBoxes();
            gcr.InitializeDay1StarterBoxes(); // Idempotency check
            Assert.AreEqual(5, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            Assert.AreEqual(5, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_LENS_ID));
            Assert.AreEqual(1, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID));
            Assert.AreEqual(250.00m, wallet.Balance, "Day 1 starter boxes must be prepaid ($0 debit).");

            // Unpack starter stock onto Shelf & Impulse Rack
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(gcr.Inventory.TryStockShelf(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
                Assert.IsTrue(gcr.Inventory.TryStockShelf(InventoryPoolRules.DAY1_STARTER_LENS_ID));
            }
            Assert.IsTrue(gcr.Inventory.TryStockImpulseRack(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, 1, consumeFromBoxed: true));
            Assert.AreEqual(0, gcr.Inventory.GetTotalBoxCount());

            // Seed an untracked floor DeliveryBox (2x acc_microfiber) to test bedtime sweep -> Backroom -> Day 2 Morning D17 refill
            var extraBoxGo = new GameObject("SmokeTestFloorBox");
            _spawnedObjects.Add(extraBoxGo);
            var extraBox = extraBoxGo.AddComponent<DeliveryBox>();
            extraBox.AssignContents("acc_microfiber", 2, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: false);

            // Morning Laptop Hub opens in full mode
            shopPc.Interact(player);
            yield return null;
            Assert.IsTrue(laptopHub.IsVisible);
            Assert.IsFalse(laptopHub.Presenter.IsLimitedMode, "Morning Laptop Hub must not be in Limited Mode.");
            laptopHub.CloseHub();
            yield return null;

            // 2. Flip Door Sign -> Open Shop Phase
            Assert.IsTrue(doorSign.CanInteract(player));
            doorSign.Interact(player);
            yield return null;
            Assert.AreEqual(DayPhase.Open, dayCycle.CurrentPhase);
            Assert.IsNotNull(cm.ActiveRoster);
            Assert.GreaterOrEqual(audioSpy.CountOf(SoundCueId.DoorBellChime), 1);

            // Open-phase Laptop Hub enforces Limited Mode without pausing clock, [Esc] precedence works cleanly
            shopPc.Interact(player);
            yield return null;
            Assert.IsTrue(laptopHub.IsVisible);
            Assert.IsTrue(laptopHub.Presenter.IsLimitedMode, "Open-phase Laptop Hub must enforce Limited Mode.");
            Assert.Greater(Time.timeScale, 0f);
            float timerBefore = dayCycle.OperationalTimerRemaining;
            float waitDeadline = Time.realtimeSinceStartup + 0.15f;
            while (Time.realtimeSinceStartup < waitDeadline) yield return null;
            Assert.Less(dayCycle.OperationalTimerRemaining, timerBefore, "Clock must continue running while Laptop Hub is open.");

            gcr.HandleEscapePressed(); // First [Esc] closes Laptop without pausing
            yield return null;
            Assert.IsFalse(laptopHub.IsVisible);
            Assert.IsFalse(gcr.IsPaused);

            gcr.HandleEscapePressed(); // Second [Esc] pauses and freezes clock
            yield return null;
            Assert.IsTrue(gcr.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            gcr.SetPaused(false);
            yield return null;

            // 3. Customer 1: Scripted Loose Screw Repair -> Repair Bench -> Cash Register ($20.00 + 5 XP)
            audioSpy.PlayedCues.Clear();
            cm.Tick(10f);
            var c1Fsm = FindCustomerByScriptedSlot(cm, 1);
            Assert.IsNotNull(c1Fsm, "Day 1 C1 (Repair) must spawn at 10s.");
            var c1Domain = c1Fsm.DomainCustomer;
            Assert.AreEqual(CustomerRequestType.GlassesRepair, c1Domain.OrderRequest.RequestType);
            Assert.AreEqual(0, c1Domain.OrderRequest.RepairTaskIndex);

            desk.ResetState();
            desk.NotifyCustomerArrived(c1Fsm.gameObject);
            var c1Gate = desk.ConfirmFrontDeskOrder(c1Domain);
            Assert.IsTrue(c1Gate.IsSuccess);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, c1Gate.Value);

            Assert.IsTrue(
                repairStation.IsOccupiedBy(c1Fsm.gameObject) || repairStation.TryReserve(c1Fsm.gameObject),
                "Repair bench must reserve for repair customer.");
            c1Fsm.SetAssignedStation(repairStation);
            c1Fsm.TransitionTo<WaitAtStationState>();
            Assert.IsTrue(repairStation.CanInteract(player));
            repairStation.Interact(player);
            Assert.IsTrue(repairStation.HasActiveSession);
            repairStation.ActiveSession.SetHoldingScrew(true);
            repairStation.ActiveSession.Tick(1.625f); // 0.65 torque (non-bullseye green -> $20 base, +5 XP)
            var c1RepairRes = repairStation.ActiveSession.ReleaseLooseScrew();
            yield return null;
            Assert.IsTrue(c1RepairRes.IsSuccess);
            Assert.AreEqual(CustomerStateId.AtCheckoutRegister, c1Domain.CurrentState);
            Assert.AreEqual(20.00m, c1Domain.CompletedRepair.BaseFee);
            Assert.AreEqual(250.00m, wallet.Balance, "Repair bench must not credit Wallet directly.");

            desk.ResetState();
            desk.NotifyCustomerArrived(c1Fsm.gameObject);
            var c1OpenCheckout = desk.OpenCheckoutRegister(c1Domain, forcedPayment: ForcedPaymentMethod.Cash);
            Assert.IsTrue(c1OpenCheckout.IsSuccess, c1OpenCheckout.Error);
            txManager.OpenCashDrawer();
            AssembleExactChange(txManager, c1OpenCheckout.Value.ChangeDue);
            var c1Fin = txManager.FinalizeCheckout(false, DayPhase.Open);
            yield return null;
            Assert.IsTrue(c1Fin.IsSuccess, c1Fin.Error);
            Assert.AreEqual(20.00m, c1Fin.Value.CoreServiceRevenue);
            Assert.AreEqual(0m, c1Fin.Value.AncillaryRevenue);
            Assert.AreEqual(270.00m, wallet.Balance);
            Assert.AreEqual(5, rep.CurrentXP);
            Assert.AreEqual(CustomerStateId.ExitSatisfied, c1Domain.CurrentState);
            c1Fsm.TransitionTo<ExitSatisfiedState>();

            // 4. Customer 2: Sphere-Only Snellen ($0/0XP) -> Cutter ReservedOrders (15->14) -> Exact Cash ($112.50, +25 XP)
            cm.Tick(0.5f);
            var c2Fsm = FindCustomerByScriptedSlot(cm, 2);
            if (c2Fsm == null)
            {
                cm.Tick(90f);
                c2Fsm = FindCustomerByScriptedSlot(cm, 2);
            }
            Assert.IsNotNull(c2Fsm, "Day 1 C2 (Sphere-Only Cash Optical) must spawn.");
            var c2Domain = c2Fsm.DomainCustomer;
            Assert.IsTrue(c2Domain.OrderRequest.ForceSphereOnlyExam);
            Assert.AreEqual(ForcedPaymentMethod.Cash, c2Domain.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.Disabled, c2Domain.OrderRequest.ImpulseOverride);

            CompleteOpticalCustomerThroughStations(gcr, desk, txManager, snellenStation, cutterStation, player, c2Fsm, c2Domain);
            yield return null;

            Assert.AreEqual(14, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(270.00m + 112.50m, wallet.Balance);
            Assert.AreEqual(30, rep.CurrentXP);
            c2Fsm.TransitionTo<ExitSatisfiedState>();

            // 5. Customer 3: Optical -> Cutter (14->13) -> Card/POS + Guaranteed Microfiber Impulse ($120.50, +25 XP)
            cm.Tick(0.5f);
            var c3Fsm = FindCustomerByScriptedSlot(cm, 3);
            if (c3Fsm == null)
            {
                cm.Tick(90f);
                c3Fsm = FindCustomerByScriptedSlot(cm, 3);
            }
            Assert.IsNotNull(c3Fsm, "Day 1 C3 (Card/POS + Guaranteed Impulse) must spawn.");
            var c3Domain = c3Fsm.DomainCustomer;
            Assert.AreEqual(ForcedPaymentMethod.CardPos, c3Domain.OrderRequest.ForcedPayment);
            Assert.AreEqual(ImpulseOverrideMode.GuaranteedIfInStock, c3Domain.OrderRequest.ImpulseOverride);

            Assert.AreEqual(1, gcr.Inventory.GetImpulseRackQuantity("acc_microfiber"));
            CompleteOpticalCustomerThroughStations(gcr, desk, txManager, snellenStation, cutterStation, player, c3Fsm, c3Domain);
            yield return null;

            Assert.AreEqual(13, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(0, gcr.Inventory.GetImpulseRackQuantity("acc_microfiber"), "C3 checkout must deduct Microfiber Cloth from Impulse Rack.");
            Assert.IsNotNull(txManager.LastCheckoutResult);
            Assert.AreEqual(75.00m, txManager.LastCheckoutResult.CoreServiceRevenue);
            Assert.AreEqual(45.50m, txManager.LastCheckoutResult.AncillaryRevenue); // $37.50 tip + $8.00 microfiber
            Assert.AreEqual(270.00m + 112.50m + 120.50m, wallet.Balance);
            Assert.AreEqual(55, rep.CurrentXP);
            c3Fsm.TransitionTo<ExitSatisfiedState>();

            // 6. Advance roster up to 450s for C4 & C5 -> serve both so Core Revenue = $320 >= $290.25 R_target
            for (int t = 0; t < 460 && !cm.ActiveRoster.IsRosterFullySpawned; t += 5)
            {
                cm.Tick(5f);
            }
            Assert.IsTrue(cm.ActiveRoster.IsRosterFullySpawned);
            Assert.AreEqual(5, cm.ActiveRoster.ActualSpawnedOpticalCount + cm.ActiveRoster.ActualSpawnedRepairCount);

            var remaining = SnapshotActiveCustomers(cm);
            Assert.AreEqual(2, remaining.Count, "C4 and C5 should be active.");
            for (int i = 0; i < remaining.Count; i++)
            {
                var fsm = remaining[i];
                CompleteOpticalCustomerThroughStations(gcr, desk, txManager, snellenStation, cutterStation, player, fsm, fsm.DomainCustomer);
                fsm.TransitionTo<ExitSatisfiedState>();
                yield return null;
            }

            Assert.AreEqual(0, cm.ActiveCustomerCount);
            Assert.AreEqual(11, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(1, gcr.Inventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(1, gcr.Inventory.GetShelfQuantity("lens_clear"));

            decimal day1CoreRevenue = EconomicBalanceModel.CalculateCoreServiceRevenue(wallet.History);
            Assert.AreEqual(320.00m, day1CoreRevenue, "Day 1 Core Service Revenue = $20 + 4 * $75 = $320.00.");
            decimal expectedBalanceBeforeNightOrder = wallet.Balance; // $728.00
            decimal expectedAncillaryRevenue = wallet.Balance - 250.00m - day1CoreRevenue; // $158.00
            int expectedXpBeforeSave = rep.CurrentXP; // 5 + 4 * 25 = 105 XP

            // 7. [T] Early Close -> Night Phase
            Assert.IsTrue(gcr.IsEarlyCloseEligible(), "[T] Early Close must be eligible once all 5 Day 1 customers finish.");
            hud.Presenter.RefreshView();
            Assert.IsTrue(hud.IsEarlyClosePromptVisible);
            var closeRes = gcr.TryTriggerEarlyClose();
            Assert.IsTrue(closeRes.IsSuccess, closeRes.Error);
            Assert.AreEqual(DayPhase.Night, dayCycle.CurrentPhase);

            // 8. Night Laptop Stock Order (3x lens_clear @ $10 = $30)
            shopPc.Interact(player);
            yield return null;
            Assert.IsTrue(laptopHub.IsVisible);
            Assert.IsFalse(laptopHub.Presenter.IsLimitedMode, "Night Laptop Hub allows stock ordering.");
            laptopHub.Presenter.SwitchTab(LaptopTab.StockAndSupplies);
            laptopHub.Presenter.StockSuppliesPresenter.SetItemQuantity("lens_clear", 3);
            laptopHub.Presenter.StockSuppliesPresenter.SubmitOrder();
            yield return null;

            Assert.AreEqual(3, gcr.Inventory.GetInTransitQuantity("lens_clear"));
            decimal expectedDay2Balance = expectedBalanceBeforeNightOrder - 30.00m;
            Assert.AreEqual(expectedDay2Balance, wallet.Balance);
            laptopHub.CloseHub();
            yield return null;

            // 9. Office Bed 4-Step Sequence -> Day 2 Morning + Atomic Save
            Assert.IsTrue(bed.CanInteract(player), "OfficeBedStation must be interactable in Night phase.");
            bed.Interact(player);
            yield return null;

            Assert.IsNotNull(bed.LastSleepResult);
            Assert.IsTrue(bed.LastSleepResult.IsSuccess, bed.LastSleepResult.Error);

            // Step 1: Bedtime floor box swept -> Backroom -> Day 2 Morning D17 Impulse Rack refill
            Assert.AreEqual(2, gcr.Inventory.GetImpulseRackQuantity("acc_microfiber"), "Floor box 2x microfiber must sweep and refill ImpulseRack on Day 2 Morning.");
            Assert.AreEqual(0, gcr.Inventory.GetBackroomQuantity("acc_microfiber"));

            // Step 2: Overnight Rival turn ($320 >= $290.25 -> 100% -> 95%) + Day 1 financial report
            Assert.AreEqual(95f, rival.Vitality, 0.01f);
            Assert.AreEqual(1, progression.FinancialReportHistory.Count);
            Assert.AreEqual(day1CoreRevenue, progression.FinancialReportHistory[0].CoreServiceRevenue);
            Assert.AreEqual(290.25m, progression.FinancialReportHistory[0].TargetGrossRevenue);

            // Step 3: Day 2 Morning + InTransit delivered to Boxed
            Assert.AreEqual(2, dayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Morning, dayCycle.CurrentPhase);
            Assert.AreEqual(0, gcr.Inventory.GetInTransitQuantity("lens_clear"));
            Assert.AreEqual(3, gcr.Inventory.GetBoxedQuantity("lens_clear"));

            // Step 4: Atomic save written with zero .tmp residue
            string primaryPath = isolatedStorage.GetPrimaryFilePath("save_slot_01");
            string tempPath = isolatedStorage.GetTempFilePath("save_slot_01");
            Assert.IsTrue(File.Exists(primaryPath));
            Assert.IsFalse(File.Exists(tempPath));

            // 10. Full Reload Verification into fresh repositories & InventoryService
            var freshDcRepo = new InMemoryDayCycleRepository();
            var freshWalletRepo = new InMemoryWalletRepository();
            var freshRepRepo = new InMemoryReputationRepository();
            var freshPricingRepo = new InMemoryPricingRepository(catalogProvider: gcr.CatalogProvider);
            var freshRivalRepo = new InMemoryRivalShopRepository();
            var freshProgRepo = new InMemoryShopProgressionRepository();
            var freshInventory = new InventoryService(null);

            var loadUseCase = new LoadGameUseCase(
                freshDcRepo,
                freshWalletRepo,
                freshRepRepo,
                freshPricingRepo,
                freshRivalRepo,
                isolatedStorage,
                new JsonSerializerAdapter(),
                null,
                freshProgRepo,
                freshInventory);

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);

            Assert.AreEqual(2, freshDcRepo.GetDayCycle().CurrentDay);
            Assert.AreEqual(DayPhase.Morning, freshDcRepo.GetDayCycle().CurrentPhase);
            Assert.AreEqual(expectedDay2Balance, freshWalletRepo.GetWallet().Balance);
            Assert.AreEqual(0m, freshWalletRepo.GetWallet().OutstandingCreditDebt);
            Assert.AreEqual(expectedXpBeforeSave, freshRepRepo.GetReputationEngine().CurrentXP);
            Assert.AreEqual(1, freshRepRepo.GetReputationEngine().CurrentLevel);
            Assert.AreEqual(1, freshInventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(1, freshInventory.GetShelfQuantity("lens_clear"));
            Assert.AreEqual(2, freshInventory.GetImpulseRackQuantity("acc_microfiber"));
            Assert.AreEqual(3, freshInventory.GetInTransitQuantity("lens_clear") + freshInventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(11, freshProgRepo.GetProgression().InstalledCutterHead.CutsRemaining);
            Assert.AreEqual("LuxOptic Corp", freshRivalRepo.GetRivalShop().ShopName);
            Assert.AreEqual(95f, freshRivalRepo.GetRivalShop().Vitality, 0.01f);
            Assert.AreEqual(1, freshProgRepo.GetProgression().FinancialReportHistory.Count);
            Assert.AreEqual(day1CoreRevenue, freshProgRepo.GetProgression().FinancialReportHistory[0].CoreServiceRevenue);
            Assert.AreEqual(expectedAncillaryRevenue, freshProgRepo.GetProgression().FinancialReportHistory[0].AncillaryRevenue);

            Assert.AreEqual(0, _capturedErrorLogs.Count, "Expected zero console errors/exceptions:\n" + string.Join("\n---\n", _capturedErrorLogs));
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_540sForcedCloseDeferredLevelUpAndSecondBedSaveRun_Then_CreatesBackupAndReloadsCleanly()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);
            gcr.SetRandomProvider(new DefaultRandomProvider(1337));

            var cm = gcr.CustomerManager;
            Assert.IsNotNull(cm);
            cm.AutoTickInUpdate = false;

            var bed = UnityEngine.Object.FindAnyObjectByType<OfficeBedStation>(FindObjectsInactive.Include);
            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(bed);
            Assert.IsNotNull(player);

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            var progression = gcr.ShopProgressionRepository.GetProgression();

            // Seed 295 XP before Open, then +25 XP during Open -> 320 XP (PendingLevel = 2 deferred until Night)
            rep.LoadXP(295);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            rep.AddXP(25, "Open sale crossing 300 XP threshold", DayPhase.Open);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);

            // Spawn C1 at 10s and leave unfinished -> 540s forced close triggers -15 XP walkout (320 -> 305 >= 300) + deferred Lv 2
            cm.Tick(10f);
            Assert.AreEqual(1, cm.ActiveCustomerCount);

            gcr.TickClockUseCase.Execute(541f, activeCustomerCount: 1);
            yield return null;

            Assert.AreEqual(DayPhase.Night, dayCycle.CurrentPhase);
            Assert.IsTrue(dayCycle.LastCloseWasForcedCutoff);
            Assert.AreEqual(305, rep.CurrentXP);
            Assert.AreEqual(2, rep.CurrentLevel, "Deferred Level 2 promotion must apply on Night entry.");

            // Sleep Day 1 -> Day 2 (creates primary save_slot_01.json)
            bed.Interact(player);
            yield return null;
            Assert.IsTrue(bed.LastSleepResult.IsSuccess, bed.LastSleepResult.Error);
            Assert.AreEqual(2, dayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Morning, dayCycle.CurrentPhase);
            Assert.IsTrue(File.Exists(isolatedStorage.GetPrimaryFilePath("save_slot_01")));
            Assert.IsFalse(File.Exists(isolatedStorage.GetTempFilePath("save_slot_01")));

            // Day 2 Open -> Night -> Sleep Day 2 -> Day 3 (creates .bak via File.Replace)
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            bed.Interact(player);
            yield return null;
            Assert.IsTrue(bed.LastSleepResult.IsSuccess, bed.LastSleepResult.Error);
            Assert.AreEqual(3, dayCycle.CurrentDay);
            Assert.IsTrue(File.Exists(isolatedStorage.GetPrimaryFilePath("save_slot_01")));
            Assert.IsTrue(File.Exists(isolatedStorage.GetBackupFilePath("save_slot_01")));
            Assert.IsFalse(File.Exists(isolatedStorage.GetTempFilePath("save_slot_01")));

            // Reload Day 3 Morning cleanly into fresh repositories
            var freshDcRepo = new InMemoryDayCycleRepository();
            var freshWalletRepo = new InMemoryWalletRepository();
            var freshRepRepo = new InMemoryReputationRepository();
            var freshPricingRepo = new InMemoryPricingRepository(catalogProvider: gcr.CatalogProvider);
            var freshRivalRepo = new InMemoryRivalShopRepository();
            var freshProgRepo = new InMemoryShopProgressionRepository();
            var freshInventory = new InventoryService(null);

            var loadUseCase = new LoadGameUseCase(
                freshDcRepo,
                freshWalletRepo,
                freshRepRepo,
                freshPricingRepo,
                freshRivalRepo,
                isolatedStorage,
                new JsonSerializerAdapter(),
                null,
                freshProgRepo,
                freshInventory);

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);
            Assert.AreEqual(3, freshDcRepo.GetDayCycle().CurrentDay);
            Assert.AreEqual(DayPhase.Morning, freshDcRepo.GetDayCycle().CurrentPhase);
            Assert.AreEqual(2, freshRepRepo.GetReputationEngine().CurrentLevel);
            Assert.AreEqual(305, freshRepRepo.GetReputationEngine().CurrentXP);
            Assert.AreEqual(2, freshProgRepo.GetProgression().FinancialReportHistory.Count);
            Assert.AreEqual(0, _capturedErrorLogs.Count, "Expected zero console errors/exceptions:\n" + string.Join("\n---\n", _capturedErrorLogs));
        }
    }
}
