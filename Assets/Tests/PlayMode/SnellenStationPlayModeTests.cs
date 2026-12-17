using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainPrescription = OpticalShop.Domain.Customers.Prescription;

namespace OpticalShop.PlayMode.Tests
{
    public class SnellenStationPlayModeTests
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

            var station = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            if (station != null)
            {
                station.SetAudioPort(null);
                if (station.LastSpawnedTicketItem != null)
                {
                    UnityEngine.Object.DestroyImmediate(station.LastSpawnedTicketItem.gameObject);
                }
                station.ResetState();
            }

            foreach (var ticket in UnityEngine.Object.FindObjectsByType<PrescriptionTicketItem>(FindObjectsInactive.Include))
            {
                if (ticket != null && ticket.gameObject.scene.name == "OpticalShop" && ticket.name.StartsWith("PrescriptionTicket_"))
                {
                    UnityEngine.Object.DestroyImmediate(ticket.gameObject);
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

            var hub = UnityEngine.Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (hub != null && hub.IsVisible)
            {
                hub.CloseHub();
            }

            Cursor.lockState = _previousLockState;
            Cursor.visible = _previousCursorVisible;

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

        private (GameObject customerGo, CustomerStateMachine fsm, DomainCustomer domainCustomer) SpawnExamChairCustomer(
            SnellenTestStation station,
            GameCompositionRoot gcr,
            EyeMeasurement targetOD,
            EyeMeasurement targetOS,
            bool requiresAstigmatism)
        {
            var customerGo = new GameObject("PlayModeSnellenCustomer");
            Transform sitPos = station.GetWaitMinigamePoint();
            customerGo.transform.position = sitPos != null ? sitPos.position : station.transform.position;
            _spawnedObjects.Add(customerGo);

            var fsm = customerGo.AddComponent<CustomerStateMachine>();
            var req = CustomerRequest.CreateFrameSale(
                "frame_plastic_square",
                "lens_clear",
                targetOD,
                targetOS,
                requiresAstigmatism);
            fsm.SetRequest(req);

            var order = new CustomerOrderRequest(
                CustomerRequestType.PrescriptionGlasses,
                "frame_plastic_square",
                "lens_clear",
                forceSphereOnlyExam: !requiresAstigmatism);
            var domainRx = new DomainPrescription(
                targetOD.Sphere,
                targetOS.Sphere,
                targetOD.Cylinder,
                targetOS.Cylinder,
                Mathf.RoundToInt(targetOD.Axis),
                Mathf.RoundToInt(targetOS.Axis),
                isMeasured: false,
                isPerfectFit: false);

            var domainCustomer = new DomainCustomer(
                fsm.CustomerId,
                CustomerArchetype.Standard,
                order,
                domainRx);
            domainCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            domainCustomer.TransitionTo(CustomerStateId.AtSnellenExam);
            gcr.CustomerRepository.AddCustomer(domainCustomer);

            Assert.IsTrue(station.TryReserve(customerGo), "Exam chair should reserve for seated customer.");
            station.NotifyCustomerArrived(customerGo);

            return (customerGo, fsm, domainCustomer);
        }

        [UnityTest]
        public IEnumerator Given_CustomerInExamChair_When_PerfectExamCompleted_Then_WalletAndXpUnchangedAtChairAndTicketMarkedPerfectFit()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station, "SnellenTestStation must exist in OpticalShop.unity.");
            station.ResetState();

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);

            var (_, fsm, domainCustomer) = SpawnExamChairCustomer(
                station,
                gcr,
                new EyeMeasurement(-1.50f),
                new EyeMeasurement(-1.00f),
                requiresAstigmatism: false);

            var wallet = gcr.WalletRepository.GetWallet();
            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            decimal initialBalance = wallet.Balance;
            int initialTxCount = wallet.History.Count;
            int initialXp = repEngine.CurrentXP;
            int initialLevel = repEngine.CurrentLevel;

            Assert.IsTrue(station.CanBeFocused(player), "SnellenTestStation must be focusable in Open phase with seated customer.");
            Assert.IsTrue(station.CanInteract(player));

            station.Interact(player);
            yield return null;

            Assert.IsTrue(station.HasActiveSession, "SnellenTestSession must become active on Interact.");
            Assert.IsNotNull(station.ActiveDomainSession, "Domain SnellenExamSession must be wired.");

            // Phase 1: Sphere OD -> exact -1.50 D
            station.ActiveSession.UpdateCurrentValue(-1.50f);
            station.ActiveSession.Complete();

            // Phase 2: Sphere OS -> exact -1.00 D
            station.ActiveSession.UpdateCurrentValue(-1.00f);
            station.ActiveSession.Complete();
            yield return null;

            // WF-003: $0 and 0 XP awarded at the exam chair (payout & +15 XP happen at Checkout).
            Assert.AreEqual(initialBalance, wallet.Balance, "Wallet balance must remain unchanged at the exam chair.");
            Assert.AreEqual(initialTxCount, wallet.History.Count, "No wallet transaction should be recorded at the exam chair.");
            Assert.AreEqual(initialXp, repEngine.CurrentXP, "XP must remain unchanged at the exam chair.");
            Assert.AreEqual(initialLevel, repEngine.CurrentLevel);

            Assert.IsFalse(station.HasActiveSession, "Snellen session must tear down after completion.");
            Assert.IsTrue(station.LastCompletedTicket.HasValue, "PrescriptionTicket must be generated.");
            var ticket = station.LastCompletedTicket.Value;
            Assert.IsTrue(ticket.Success);
            Assert.IsTrue(ticket.PerfectFit, "Exact OD/OS Sphere match must mark ticket PerfectFit.");
            Assert.IsFalse(ticket.SloppyFit);
            Assert.AreEqual(SnellenExamQuality.PerfectFit, ticket.Quality);

            Assert.IsNotNull(station.LastCompletedPrescription);
            Assert.IsTrue(station.LastCompletedPrescription.IsMeasured);
            Assert.IsTrue(station.LastCompletedPrescription.IsPerfectFit);
            Assert.IsFalse(station.LastCompletedPrescription.IsSloppyFit);

            Assert.IsTrue(fsm.HasCompletedEyeExam);
            Assert.IsTrue(fsm.Request.ExamCompleted);
            Assert.IsTrue(fsm.Request.IsPerfectFit);
            Assert.IsFalse(fsm.Request.IsSloppyFit);
            Assert.AreEqual(SnellenExamQuality.PerfectFit, fsm.Request.ExamQuality);
            Assert.AreEqual(-1.50f, fsm.Request.MeasuredOD.Sphere, 0.001f);
            Assert.AreEqual(-1.00f, fsm.Request.MeasuredOS.Sphere, 0.001f);

            Assert.IsTrue(domainCustomer.Prescription.IsMeasured);
            Assert.IsTrue(domainCustomer.Prescription.IsPerfectFit);
            Assert.AreEqual(CustomerStateId.WaitingForGlasses, domainCustomer.CurrentState);
            Assert.IsNotNull(station.LastSpawnedTicketItem);
            Assert.IsTrue(station.LastSpawnedTicketItem.Data.PerfectFit);
        }

        [UnityTest]
        public IEnumerator Given_CustomerInExamChair_When_SloppyExamCompleted_Then_ExamSucceedsAndMarksSloppyFit()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);

            var (_, fsm, domainCustomer) = SpawnExamChairCustomer(
                station,
                gcr,
                new EyeMeasurement(-1.50f),
                new EyeMeasurement(-1.00f),
                requiresAstigmatism: false);

            var wallet = gcr.WalletRepository.GetWallet();
            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            decimal initialBalance = wallet.Balance;
            int initialTxCount = wallet.History.Count;
            int initialXp = repEngine.CurrentXP;

            bool? finishedEventSuccess = null;
            station.OnExamFinished += s => finishedEventSuccess = s;

            station.Interact(player);
            yield return null;

            Assert.IsTrue(station.HasActiveSession);

            // Intentionally off-target values well outside legacy 1.50 D tolerance: must still succeed as SloppyFit!
            station.ActiveSession.UpdateCurrentValue(1.50f);
            station.ActiveSession.Complete();

            station.ActiveSession.UpdateCurrentValue(1.50f);
            station.ActiveSession.Complete();
            yield return null;

            Assert.IsTrue(finishedEventSuccess.HasValue && finishedEventSuccess.Value, "Sloppy Fit must never fail the exam (GDD §7.1 D4).");
            Assert.AreEqual(initialBalance, wallet.Balance, "Wallet balance must remain unchanged at the exam chair.");
            Assert.AreEqual(initialTxCount, wallet.History.Count);
            Assert.AreEqual(initialXp, repEngine.CurrentXP, "No XP reward or failure penalty at the exam chair.");

            Assert.IsTrue(station.LastCompletedTicket.HasValue);
            var ticket = station.LastCompletedTicket.Value;
            Assert.IsTrue(ticket.Success);
            Assert.IsFalse(ticket.PerfectFit);
            Assert.IsTrue(ticket.SloppyFit);
            Assert.AreEqual(SnellenExamQuality.SloppyFit, ticket.Quality);

            Assert.IsNotNull(station.LastCompletedPrescription);
            Assert.IsTrue(station.LastCompletedPrescription.IsMeasured);
            Assert.IsFalse(station.LastCompletedPrescription.IsPerfectFit);
            Assert.IsTrue(station.LastCompletedPrescription.IsSloppyFit);

            Assert.IsTrue(fsm.Request.ExamCompleted);
            Assert.IsFalse(fsm.Request.IsPerfectFit);
            Assert.IsTrue(fsm.Request.IsSloppyFit);
            Assert.AreEqual(SnellenExamQuality.SloppyFit, fsm.Request.ExamQuality);

            Assert.IsTrue(domainCustomer.Prescription.IsMeasured);
            Assert.IsFalse(domainCustomer.Prescription.IsPerfectFit);
            Assert.IsTrue(domainCustomer.Prescription.IsSloppyFit);
            Assert.AreEqual(CustomerStateId.WaitingForGlasses, domainCustomer.CurrentState);
        }

        [UnityTest]
        public IEnumerator Given_Rep3WithUpgrades_When_ExamCompletedWithMod180Axis_Then_AppliesPresetsAndTriggersGddAudioCues()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            repEngine.AddXP(800, "Reach Rep Level 3");
            Assert.AreEqual(3, repEngine.CurrentLevel);

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.AutoPhoropterId));
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.DigitalRefractorId));

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);

            // Target OD has Axis 180° (≡ 0° mod 180°); target OS has Cylinder 0 (requires None).
            var (_, fsm, _) = SpawnExamChairCustomer(
                station,
                gcr,
                new EyeMeasurement(-1.50f, -1.00f, 180f),
                new EyeMeasurement(-1.00f, 0f, 0f),
                requiresAstigmatism: true);

            station.Interact(player);
            yield return null;

            Assert.IsTrue(station.HasActiveSession);
            var domainSession = station.ActiveDomainSession;
            Assert.IsNotNull(domainSession);
            Assert.IsTrue(domainSession.IsAstigmatismRequired);

            // Verify Digital Refractor & Auto-Phoropter pre-sets per GDD §20.3
            Assert.AreEqual(0.50f, Mathf.Abs(domainSession.SelectedSphereOD - (-1.50f)), 0.001f);
            Assert.AreEqual(0.50f, Mathf.Abs(domainSession.SelectedSphereOS - (-1.00f)), 0.001f);
            Assert.AreEqual(20, SnellenExamSession.ShortestAngularDistanceMod180(domainSession.SelectedAxisOD, 180));
            Assert.AreEqual(-0.50f, domainSession.SelectedCylinderOS, 0.001f);

            // OD: Sphere -> Cyl -> Axis (set 0° which is equivalent to 180° mod 180°)
            station.ActiveSession.UpdateCurrentValue(-1.50f);
            station.ActiveSession.Complete();

            station.ActiveSession.UpdateCurrentValue(-1.00f);
            station.ActiveSession.Complete();

            // Wrap through mod-180° using notch detents
            int currentAxis = domainSession.SelectedAxisOD;
            int deltaToZero = SnellenExamSession.ShortestAngularDistanceMod180(currentAxis, 0);
            int dir = (currentAxis == 20) ? -1 : 1;
            for (int i = 0; i < deltaToZero / 10; i++)
            {
                station.ActiveSession.AdjustCurrentStepByNotches(dir);
            }
            Assert.AreEqual(0, SnellenExamSession.ShortestAngularDistanceMod180(domainSession.SelectedAxisOD, 180));
            station.ActiveSession.Complete();

            // OS: Sphere -> Cyl None (0) -> Axis (any value since target Cyl is 0)
            station.ActiveSession.UpdateCurrentValue(-1.00f);
            station.ActiveSession.Complete();

            station.ActiveSession.UpdateCurrentValue(0f);
            station.ActiveSession.Complete();

            station.ActiveSession.AdjustCurrentStepByNotches(1);
            station.ActiveSession.Complete();
            yield return null;

            Assert.IsTrue(station.LastCompletedTicket.HasValue);
            Assert.IsTrue(station.LastCompletedTicket.Value.PerfectFit, "0° ≡ 180° mod 180° and Cyl=None must evaluate PerfectFit.");
            Assert.IsTrue(fsm.Request.IsPerfectFit);

            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.OccluderSlide);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.TrialLensInsert);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.AxisDialDetent);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.FocusPerfectTone);
            Assert.IsFalse(audioSpy.PlayedCues.Contains(SoundCueId.GraffitiSpray), "Legacy GraffitiSpray cue must never play during Snellen exam.");
        }
    }
}
