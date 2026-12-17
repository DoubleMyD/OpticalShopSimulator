using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.CustomerDesk.UI;
using Blocks.Gameplay.Stations.Shelves;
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
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace OpticalShop.PlayMode.Tests
{
    public class CashRegisterCheckoutPlayModeTests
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

        private (GameObject customerGo, CustomerStateMachine fsm, DomainCustomer domainCustomer) CreateOpticalCustomer(
            GameCompositionRoot gcr,
            CustomerArchetype archetype,
            string frameId,
            string lensId,
            ImpulseOverrideMode impulseOverride = ImpulseOverrideMode.Normal,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None,
            bool forceFairPrice = false)
        {
            var customerGo = new GameObject($"PlayModeOpticalCustomer_{frameId}");
            _spawnedObjects.Add(customerGo);

            var fsm = customerGo.AddComponent<CustomerStateMachine>();
            var order = new CustomerOrderRequest(
                CustomerRequestType.PrescriptionGlasses,
                frameId,
                lensId,
                forceFairPrice: forceFairPrice,
                forcedPayment: forcedPayment,
                impulseOverride: impulseOverride);

            var domainCustomer = new DomainCustomer(fsm.CustomerId, archetype, order);
            domainCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            gcr.CustomerRepository.AddCustomer(domainCustomer);

            fsm.SetRequest(CustomerRequest.CreateFrameSale(
                frameId,
                lensId,
                new EyeMeasurement(-1.00f),
                new EyeMeasurement(-1.00f)));

            return (customerGo, fsm, domainCustomer);
        }

        private (GameObject customerGo, CustomerStateMachine fsm, DomainCustomer domainCustomer) CreateCompletedRepairCustomer(
            GameCompositionRoot gcr,
            DomainRepairTaskType taskType,
            bool isFirstAttemptBullseye,
            bool hasUltrasonicT2)
        {
            var customerGo = new GameObject($"PlayModeRepairCheckoutCustomer_{taskType}");
            _spawnedObjects.Add(customerGo);

            var fsm = customerGo.AddComponent<CustomerStateMachine>();
            var order = new CustomerOrderRequest(
                CustomerRequestType.GlassesRepair,
                frameItemId: null,
                lensItemId: null,
                repairTaskIndex: (int)taskType);

            decimal baseFee = DomainRepairTaskType.BrokenArm == taskType ? 35.00m
                : (DomainRepairTaskType.BentFrame == taskType ? 25.00m : 20.00m);
            decimal tip = isFirstAttemptBullseye ? Math.Round(baseFee * 0.25m, 2, MidpointRounding.AwayFromZero) : 0m;
            decimal ultrasonic = hasUltrasonicT2 ? 10.00m : 0m;
            int xp = (taskType == DomainRepairTaskType.BrokenArm ? 8 : 5) + (isFirstAttemptBullseye ? 5 : 0);

            var ticket = new CompletedRepairResult(
                taskType,
                isFirstAttemptBullseye,
                hasUltrasonicT2,
                hasUltrasonicT2,
                baseFee,
                tip,
                ultrasonic,
                baseFee + ultrasonic,
                baseFee + ultrasonic + tip,
                xp);

            var domainCustomer = new DomainCustomer(fsm.CustomerId, CustomerArchetype.Standard, order);
            domainCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            domainCustomer.TransitionTo(CustomerStateId.WaitingForRepair);
            domainCustomer.RecordCompletedRepair(ticket);
            gcr.CustomerRepository.AddCustomer(domainCustomer);

            var req = CustomerRequest.CreateRepairJob(taskType);
            req.RepairCompleted = true;
            req.IsFirstAttemptPerfectRepair = isFirstAttemptBullseye;
            req.HasUltrasonicDeepClean = hasUltrasonicT2;
            req.RepairBaseFee = (float)baseFee;
            req.RepairPerfectTip = (float)tip;
            req.RepairUltrasonicSurcharge = (float)ultrasonic;
            fsm.SetRequest(req);
            fsm.TransitionTo<CheckoutCashRegisterState>();

            return (customerGo, fsm, domainCustomer);
        }

        [UnityTest]
        public IEnumerator Given_PerfectFitFairPriceOpticalOrder_When_CheckedOutWithCash_Then_CreditsBasePlus50PercentTipAnd25Xp()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk != null ? desk.GetComponent<DeskTransactionManager>() : null;
            var registerView = UnityEngine.Object.FindAnyObjectByType<CashRegisterView>(FindObjectsInactive.Include);
            var registerPresenter = UnityEngine.Object.FindAnyObjectByType<CashRegisterPresenter>(FindObjectsInactive.Include);
            Assert.IsNotNull(desk, "CustomerDeskStation must exist in OpticalShop.unity.");
            Assert.IsNotNull(txManager, "DeskTransactionManager must exist on /DeskStation.");
            Assert.IsNotNull(registerView, "CashRegisterView must exist on /CashRegisterUIDocument.");
            Assert.IsNotNull(registerPresenter, "CashRegisterPresenter must exist on /CashRegisterUIDocument.");
            Assert.IsNotNull(desk.CountertopImpulseRack, "CountertopImpulseRack must be wired on CustomerDeskStation.");
            Assert.IsTrue(desk.CountertopImpulseRack.IsImpulseRack);

            desk.ResetState();

            var audioSpy = new RecordingAudioPort();
            desk.SetAudioPort(audioSpy);
            // Rolls: Payment=Cash (50 >= 30), CashOffer step=$50 (80 -> $150 offered on $112.50 total -> $37.50 change due)
            desk.SetRandomProvider(new ScriptedRandomProvider(50, 80));

            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            decimal cashBefore = wallet.Balance;
            int xpBefore = rep.CurrentXP;

            var (customerGo, fsm, domainCustomer) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Disabled);

            // Front Desk Pre-Service Price Gate (Fair Price: $45 + $30 = $75)
            desk.NotifyCustomerArrived(customerGo);
            var priceGateRes = desk.ConfirmFrontDeskOrder(domainCustomer);
            Assert.IsTrue(priceGateRes.IsSuccess);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, priceGateRes.Value);
            Assert.AreEqual(cashBefore, wallet.Balance);
            Assert.AreEqual(xpBefore, rep.CurrentXP);

            // Perfect Fit Snellen exam + transition to Checkout
            domainCustomer.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: true, isSloppyFit: false));
            domainCustomer.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(customerGo);
            Assert.AreEqual(DeskInteractionMode.CheckoutRegister, desk.CurrentMode);
            Assert.AreEqual(UiStringKeys.PromptDeskOpenCheckout, desk.InteractionPromptText);

            var openRes = desk.OpenCheckoutRegister(domainCustomer);
            yield return null;

            Assert.IsTrue(openRes.IsSuccess);
            var session = openRes.Value;
            Assert.AreEqual(PaymentChannel.Cash, session.Channel);
            Assert.AreEqual(75.00m, session.CoreServiceAmount);
            Assert.AreEqual(37.50m, session.TipAmount);
            Assert.AreEqual(112.50m, session.TotalDue);
            Assert.AreEqual(150.00m, session.CashTenderedByCustomer);
            Assert.AreEqual(37.50m, session.ChangeDue);
            Assert.IsTrue(registerView.IsVisible);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CashDrop);

            // Open drawer -> CashDrawerKaChing
            txManager.OpenCashDrawer();
            Assert.IsTrue(session.IsDrawerOpen);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CashDrawerKaChing);

            // Wrong change cannot print receipt
            txManager.AddChangeDenomination(20.00m);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.BillPick);
            Assert.IsFalse(session.CanPrintReceipt);
            Assert.IsTrue(txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open).IsFailure);

            // Add wrong denomination ($50) then [RMB] removes last denomination
            txManager.AddChangeDenomination(50.00m);
            Assert.IsFalse(txManager.HandleRightClick(), "[RMB] with non-empty tray removes last bill instead of exiting.");
            Assert.AreEqual(20.00m, session.AssembledChange);

            // [Q] exits preserving tray, then resuming keeps assembled $20
            txManager.ExitCheckoutView(preserveTray: true);
            Assert.IsFalse(registerView.IsVisible);
            Assert.IsTrue(desk.HasActiveCheckoutSession);
            Assert.AreEqual(UiStringKeys.PromptDeskResumeCheckout, desk.InteractionPromptText);
            desk.OpenCheckoutRegister(domainCustomer);
            Assert.IsTrue(registerView.IsVisible);
            Assert.AreEqual(20.00m, session.AssembledChange);

            // Complete exact $37.50 change: $20 + $10 + $5 + $1 + $1 + 50¢
            txManager.AddChangeDenomination(10.00m);
            txManager.AddChangeDenomination(5.00m);
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(0.50m);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CoinPick);
            Assert.AreEqual(37.50m, session.AssembledChange);
            Assert.IsTrue(session.CanPrintReceipt);

            var finalizeRes = txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open);
            yield return null;

            Assert.IsTrue(finalizeRes.IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.ReceiptPrint);
            Assert.AreEqual(cashBefore + 112.50m, wallet.Balance);
            Assert.AreEqual(75.00m, finalizeRes.Value.CoreServiceRevenue);
            Assert.AreEqual(37.50m, finalizeRes.Value.AncillaryRevenue);
            Assert.AreEqual(75.00m, EconomicBalanceModel.CalculateCoreServiceRevenue(wallet.History));
            Assert.AreEqual(xpBefore + 25, rep.CurrentXP, "Optical sale (+10) + Perfect Fit (+15) = +25 XP at Checkout.");
            Assert.AreEqual(CustomerStateId.ExitSatisfied, domainCustomer.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_SloppyFitOrder_When_CheckedOut_Then_AppliesD16DiscountAndZeroTip()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk.GetComponent<DeskTransactionManager>();
            desk.ResetState();
            desk.SetRandomProvider(new ScriptedRandomProvider(0, 0)); // $10 step (ForcedPaymentMethod.Cash skips channel roll)

            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            var pricing = gcr.PricingRepository.GetPricingMatrix();

            // 1. Fair Price ($45 + $30 = $75) + Sloppy Fit -> max(25, 75 - 7.50) = $67.50, $0 tip, +10 XP
            decimal cash1Before = wallet.Balance;
            int xp1Before = rep.CurrentXP;
            var (c1Go, fsm1, c1Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.Cash);

            desk.NotifyCustomerArrived(c1Go);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, desk.ConfirmFrontDeskOrder(c1Domain).Value);
            c1Domain.CompleteEyeExam(new Prescription(-1.25f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: true));
            c1Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm1.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c1Go);

            var s1 = desk.OpenCheckoutRegister(c1Domain).Value;
            Assert.AreEqual(67.50m, s1.CoreServiceAmount, "Fair Price Sloppy Fit must apply P_configured - 0.10*P_sug.");
            Assert.AreEqual(0m, s1.TipAmount, "Sloppy Fit must disable Perfect Fit tip.");
            Assert.AreEqual(70.00m, s1.CashTenderedByCustomer);
            Assert.AreEqual(2.50m, s1.ChangeDue);

            txManager.OpenCashDrawer();
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(0.50m);
            var res1 = txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open);
            yield return null;

            Assert.IsTrue(res1.IsSuccess);
            Assert.AreEqual(cash1Before + 67.50m, wallet.Balance);
            Assert.AreEqual(xp1Before + 10, rep.CurrentXP, "Sloppy Fit awards base +10 XP only (no +15 XP).");

            desk.ResetState();

            // 2. Accepted Markup ($51 + $30 = $81 > $75) + Sloppy Fit -> max(25, 0.90 * 81) = $72.90, $0 tip, exact 10¢ change
            pricing.SetPrice("frame_plastic_square", 51.00m);
            decimal cash2Before = wallet.Balance;
            int xp2Before = rep.CurrentXP;

            var (c2Go, fsm2, c2Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Normal,
                ForcedPaymentMethod.Cash);

            desk.NotifyCustomerArrived(c2Go);
            Assert.AreEqual(PriceSensitivityCategory.AcceptedMarkup, desk.ConfirmFrontDeskOrder(c2Domain).Value);
            c2Domain.CompleteEyeExam(new Prescription(-1.25f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: true));
            c2Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm2.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c2Go);

            var s2 = desk.OpenCheckoutRegister(c2Domain).Value;
            Assert.AreEqual(72.90m, s2.CoreServiceAmount, "Accepted Markup Sloppy Fit must apply max(P_wholesale, 0.90 * P_configured).");
            Assert.AreEqual(0m, s2.TipAmount);
            Assert.AreEqual(0m, s2.ImpulseAmount);
            Assert.AreEqual(80.00m, s2.CashTenderedByCustomer);
            Assert.AreEqual(7.10m, s2.ChangeDue);

            txManager.OpenCashDrawer();
            txManager.AddChangeDenomination(5.00m);
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(1.00m);
            txManager.AddChangeDenomination(0.10m);
            var res2 = txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open);
            yield return null;

            Assert.IsTrue(res2.IsSuccess);
            Assert.AreEqual(cash2Before + 72.90m, wallet.Balance);
            Assert.AreEqual(xp2Before + 10, rep.CurrentXP);
        }

        [UnityTest]
        public IEnumerator Given_RepairWithT2Ultrasonic_When_CheckedOut_Then_Adds10SurchargeExcludedFromTipAndCoreRevenue()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk.GetComponent<DeskTransactionManager>();
            desk.ResetState();

            var audioSpy = new RecordingAudioPort();
            desk.SetAudioPort(audioSpy);

            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            decimal cashBefore = wallet.Balance;
            int xpBefore = rep.CurrentXP;

            var (customerGo, _, domainCustomer) = CreateCompletedRepairCustomer(
                gcr,
                DomainRepairTaskType.BrokenArm,
                isFirstAttemptBullseye: true,
                hasUltrasonicT2: true);

            desk.NotifyCustomerArrived(customerGo);
            var openRes = desk.OpenCheckoutRegister(
                domainCustomer,
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.CardPos);
            Assert.IsTrue(openRes.IsSuccess);

            var session = openRes.Value;
            Assert.AreEqual(PaymentChannel.ContactlessPOS, session.Channel);
            Assert.AreEqual(35.00m, session.CoreServiceAmount);
            Assert.AreEqual(8.75m, session.TipAmount, "+25% tip must exclude $10 Ultrasonic surcharge.");
            Assert.AreEqual(10.00m, session.UltrasonicSurcharge);
            Assert.AreEqual(53.75m, session.TotalDue);

            // Contactless POS Tap -> POSBeep + explicit 2.0s Tick(dt) (zero WaitForSeconds)
            Assert.IsTrue(txManager.StartPosTapCard().IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.POSBeep);
            Assert.IsTrue(session.IsPosProcessing);
            Assert.IsFalse(session.CanPrintReceipt);

            txManager.Tick(1.0f);
            Assert.IsTrue(session.IsPosProcessing);
            Assert.AreEqual(cashBefore, wallet.Balance);

            txManager.Tick(1.0f);
            yield return null;

            Assert.IsFalse(desk.HasActiveCheckoutSession);
            Assert.AreEqual(cashBefore + 53.75m, wallet.Balance);
            Assert.IsNotNull(txManager.LastCheckoutResult);
            Assert.AreEqual(35.00m, txManager.LastCheckoutResult.CoreServiceRevenue);
            Assert.AreEqual(18.75m, txManager.LastCheckoutResult.AncillaryRevenue);
            Assert.AreEqual(35.00m, EconomicBalanceModel.CalculateCoreServiceRevenue(wallet.History));
            Assert.AreEqual(xpBefore + 13, rep.CurrentXP, "Broken Arm (+8) + 1st-attempt bullseye (+5) = +13 XP.");
            Assert.AreEqual(CustomerStateId.ExitSatisfied, domainCustomer.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_SmartRegisterOwned_When_Triggered_Then_AssemblesExactChangeInOneClick()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk.GetComponent<DeskTransactionManager>();
            desk.ResetState();

            var audioSpy = new RecordingAudioPort();
            desk.SetAudioPort(audioSpy);
            // Roll $20 step -> on $67.50 total, offer is $80.00 -> change due is $12.50
            desk.SetRandomProvider(new ScriptedRandomProvider(55));

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsFalse(progression.HasUpgrade(ShopUpgradeCatalog.SmartRegisterId));

            var (c1Go, fsm1, c1Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.Cash);
            c1Domain.EvaluatePriceAtDesk(45.00m, 30.00m);
            c1Domain.CompleteEyeExam(new Prescription(-1.25f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: true));
            c1Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm1.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c1Go);

            // Unowned Smart Register must reject
            var sUnowned = desk.OpenCheckoutRegister(c1Domain).Value;
            Assert.IsFalse(sUnowned.HasSmartRegister);
            Assert.IsTrue(txManager.TriggerSmartRegisterExactChange().IsFailure);
            desk.ResetState();

            // Unlock Smart Register -> one-click exact change assembles $12.50 cleanly and prints receipt
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.SmartRegisterId));
            Assert.IsTrue(txManager.HasSmartRegister);

            var (c2Go, fsm2, c2Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.Cash);
            c2Domain.EvaluatePriceAtDesk(45.00m, 30.00m);
            c2Domain.CompleteEyeExam(new Prescription(-1.25f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: true));
            c2Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm2.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c2Go);

            var sOwned = desk.OpenCheckoutRegister(c2Domain).Value;
            Assert.IsTrue(sOwned.HasSmartRegister);
            Assert.AreEqual(12.50m, sOwned.ChangeDue);

            var smartRes = txManager.TriggerSmartRegisterExactChange();
            Assert.IsTrue(smartRes.IsSuccess);
            Assert.IsTrue(sOwned.IsDrawerOpen);
            Assert.AreEqual(12.50m, sOwned.AssembledChange);
            Assert.IsTrue(sOwned.CanPrintReceipt);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CashDrawerKaChing);

            var finalizeRes = txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open);
            yield return null;
            Assert.IsTrue(finalizeRes.IsSuccess);
            Assert.AreEqual(CustomerStateId.ExitSatisfied, c2Domain.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_ImpulseRackStockAndPriceGates_When_EvaluatedAndCheckedOut_Then_Enforces45_65_0ImpulseDeductionMarkupAndGraffitiRules()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>(FindObjectsInactive.Include);
            var txManager = desk.GetComponent<DeskTransactionManager>();
            desk.ResetState();

            var audioSpy = new RecordingAudioPort();
            desk.SetAudioPort(audioSpy);

            var inventory = gcr.InventoryPort;
            var wallet = gcr.WalletRepository.GetWallet();
            var rep = gcr.ReputationRepository.GetReputationEngine();
            var pricing = gcr.PricingRepository.GetPricingMatrix();
            var rival = gcr.RivalRepository.GetRivalShop();
            var progression = gcr.ShopProgressionRepository.GetProgression();

            // Stock Countertop Impulse Rack: 2 Microfiber ($8) + 1 Spray ($12)
            Assert.IsTrue(inventory.TryStockImpulseRack("acc_microfiber", 2, consumeFromBoxed: false));
            Assert.IsTrue(inventory.TryStockImpulseRack("acc_spray", 1, consumeFromBoxed: false));

            // 1. Order Tablet pre-fill flag
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.OrderTabletId));
            Assert.IsTrue(txManager.HasOrderTablet);

            // 2. Super Deal ($67 <= 0.90*$75) + Perfect Fit + 65% Impulse (roll 64 < 65, slot 1 -> acc_spray) + Active Graffiti (-5 XP)
            // Also verify Day 1 Promoter 3-Super-Deal counter starts & OrderTablet flag
            rival.Attacks.DeployPromoter();
            pricing.SetPrice("frame_plastic_square", 40.00m);
            pricing.SetPrice("lens_clear", 27.00m);
            desk.SetRandomProvider(new ScriptedRandomProvider(64, 1)); // Impulse roll 64 (<65%), slot 1 (acc_spray)

            var (c1Go, fsm1, c1Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Normal,
                ForcedPaymentMethod.CardPos);
            c1Domain.Patience.SubtractPatience(25f); // 75 -> SuperDeal adds +15 -> 90

            desk.NotifyCustomerArrived(c1Go);
            Assert.IsTrue(desk.IsOrderPreFilledByTablet);
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, desk.ConfirmFrontDeskOrder(c1Domain).Value);
            Assert.AreEqual(90f, c1Domain.Patience.CurrentPatience, 0.01f);

            c1Domain.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: true, isSloppyFit: false));
            c1Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm1.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c1Go);

            int xpBefore1 = rep.CurrentXP;
            decimal cashBefore1 = wallet.Balance;
            var s1 = desk.OpenCheckoutRegister(c1Domain).Value;
            Assert.AreEqual("acc_spray", s1.ImpulseItemId);
            Assert.AreEqual(12.00m, s1.ImpulseAmount);
            Assert.AreEqual(67.00m, s1.CoreServiceAmount);
            Assert.AreEqual(33.50m, s1.TipAmount);
            Assert.AreEqual(112.50m, s1.TotalDue);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.ImpulsePick);

            // Graffiti active (-5 XP): +10 sale +15 Perfect +5 SuperDeal -5 Graffiti = +25 XP
            rival.Attacks.ApplyGraffiti(1);
            Assert.IsTrue(txManager.FinalizeCheckout(hasActiveGraffitiOverride: true, currentPhaseOverride: DayPhase.Open).IsSuccess);
            yield return null;

            Assert.AreEqual(0, inventory.GetImpulseRackQuantity("acc_spray"), "Impulse Rack stock must decrement on checkout.");
            Assert.AreEqual(cashBefore1 + 112.50m, wallet.Balance);
            Assert.AreEqual(xpBefore1 + 25, rep.CurrentXP);
            Assert.AreEqual(1, rival.Attacks.PromoterSuperDealCount);

            desk.ResetState();

            // 3. Accepted Markup ($81 > $75) + Perfect Fit:
            //    -15 patience, $0 tip, 0% impulse (even with GuaranteedIfInStock/roll 0), +15 XP technical Perfect Fit preserved
            pricing.SetPrice("frame_plastic_square", 51.00m);
            pricing.SetPrice("lens_clear", 30.00m);
            desk.SetRandomProvider(new ScriptedRandomProvider(0, 0));

            var (c2Go, fsm2, c2Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.Normal,
                ForcedPaymentMethod.CardPos);
            desk.NotifyCustomerArrived(c2Go);
            Assert.AreEqual(PriceSensitivityCategory.AcceptedMarkup, desk.ConfirmFrontDeskOrder(c2Domain).Value);
            Assert.AreEqual(85f, c2Domain.Patience.CurrentPatience, 0.01f, "Accepted Markup must subtract 15 patience units.");

            c2Domain.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: true, isSloppyFit: false));
            c2Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm2.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c2Go);

            int xpBefore2 = rep.CurrentXP;
            var s2 = desk.OpenCheckoutRegister(c2Domain).Value;
            Assert.IsNull(s2.ImpulseItemId, "Accepted Markup must set ImpulseChance = 0%.");
            Assert.AreEqual(0m, s2.TipAmount, "Accepted Markup must disable Cash Tips.");
            Assert.IsTrue(txManager.FinalizeCheckout(hasActiveGraffitiOverride: false, currentPhaseOverride: DayPhase.Open).IsSuccess);
            yield return null;

            Assert.AreEqual(2, inventory.GetImpulseRackQuantity("acc_microfiber"), "Microfiber stock must remain untouched.");
            Assert.AreEqual(xpBefore2 + 25, rep.CurrentXP, "Accepted Markup preserves +15 XP Perfect Fit + +10 sale.");

            desk.ResetState();

            // 4. Over Budget ($120 > BudgetMax $86.25 for Risparmiatore) -> ExitAngryState + -5 XP
            pricing.SetPrice("frame_plastic_square", 90.00m);
            int xpBefore3 = rep.CurrentXP;
            var (c3Go, fsm3, c3Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Risparmiatore,
                "frame_plastic_square",
                "lens_clear");
            desk.NotifyCustomerArrived(c3Go);
            var overBudgetRes = desk.ConfirmFrontDeskOrder(c3Domain);
            Assert.IsTrue(overBudgetRes.IsSuccess);
            Assert.AreEqual(PriceSensitivityCategory.OverBudget, overBudgetRes.Value);
            Assert.AreEqual(CustomerStateId.ExitAngry, c3Domain.CurrentState);
            Assert.IsInstanceOf<ExitAngryState>(fsm3.CurrentState);
            Assert.AreEqual(xpBefore3 - 5, rep.CurrentXP, "Over Budget must charge -5 XP.");

            desk.ResetState();

            // 5. WorkbenchSafetyAdapter safety reset cancels active checkout without leaking Wallet/XP/Impulse stock
            pricing.SetPrice("frame_plastic_square", 45.00m);
            decimal cashBeforeSafety = wallet.Balance;
            int xpBeforeSafety = rep.CurrentXP;
            var (c4Go, fsm4, c4Domain) = CreateOpticalCustomer(
                gcr,
                CustomerArchetype.Standard,
                "frame_plastic_square",
                "lens_clear",
                ImpulseOverrideMode.GuaranteedIfInStock,
                ForcedPaymentMethod.Cash);
            c4Domain.EvaluatePriceAtDesk(45.00m, 30.00m);
            c4Domain.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: false));
            c4Domain.TransitionTo(CustomerStateId.AtCheckoutRegister);
            fsm4.TransitionTo<CheckoutCashRegisterState>();
            desk.NotifyCustomerArrived(c4Go);
            var s4 = desk.OpenCheckoutRegister(c4Domain).Value;
            Assert.AreEqual("acc_microfiber", s4.ImpulseItemId);

            var safety = new WorkbenchSafetyAdapter(gcr.Inventory, gcr.ShopProgressionRepository);
            safety.EjectActiveSlotsToShelves();
            yield return null;

            Assert.IsFalse(desk.HasActiveCheckoutSession);
            Assert.AreEqual(2, inventory.GetImpulseRackQuantity("acc_microfiber"), "Safety abort must not decrement impulse stock.");
            Assert.AreEqual(cashBeforeSafety, wallet.Balance);
            Assert.AreEqual(xpBeforeSafety, rep.CurrentXP);
        }
    }
}
