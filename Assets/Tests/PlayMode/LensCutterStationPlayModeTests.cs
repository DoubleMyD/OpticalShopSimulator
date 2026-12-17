using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.LensCutter.UI;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Services;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainPrescription = OpticalShop.Domain.Customers.Prescription;

namespace OpticalShop.PlayMode.Tests
{
    public class LensCutterStationPlayModeTests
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
            private readonly int _fixedNext;
            public ScriptedRandomProvider(int fixedNext = 0) => _fixedNext = fixedNext;
            public int Next(int minInclusive, int maxExclusive) => Math.Clamp(_fixedNext, minInclusive, Math.Max(minInclusive, maxExclusive - 1));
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

            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            if (station != null)
            {
                station.SetAudioPort(null);
                station.SetRandomProvider(null);
                station.SetInventoryService(null);
                station.SetProgressionRepository(null);
                station.ResetState();
            }

            foreach (var glasses in UnityEngine.Object.FindObjectsByType<GlassesItem>(FindObjectsInactive.Include))
            {
                if (glasses != null && glasses.gameObject.scene.name == "OpticalShop")
                {
                    UnityEngine.Object.DestroyImmediate(glasses.gameObject);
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

        private (GameObject customerGo, CustomerStateMachine fsm, DomainCustomer domainCustomer) CreateWaitingForGlassesCustomer(
            GameCompositionRoot gcr,
            string frameId,
            string lensId,
            bool isPerfectFit = true)
        {
            var customerGo = new GameObject("PlayModeCutterCustomer");
            _spawnedObjects.Add(customerGo);

            var fsm = customerGo.AddComponent<CustomerStateMachine>();
            var domainRx = new DomainPrescription(-1.50f, -1.00f, 0f, 0f, 0, 0, isMeasured: true, isPerfectFit: isPerfectFit, isSloppyFit: !isPerfectFit);
            var order = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, frameId, lensId);
            var domainCustomer = new DomainCustomer(fsm.CustomerId, CustomerArchetype.Standard, order, domainRx);
            domainCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            domainCustomer.TransitionTo(CustomerStateId.AtSnellenExam);
            domainCustomer.CompleteEyeExam(domainRx);
            domainCustomer.Patience.SetSeated(true);
            gcr.CustomerRepository.AddCustomer(domainCustomer);

            return (customerGo, fsm, domainCustomer);
        }

        [UnityTest]
        public IEnumerator Given_ReservedTrayOrder_When_CutCompletes_Then_HeadDurabilityDecrementsAndGlassesReadyForCheckout()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station, "LensCutterStation must exist in OpticalShop.unity.");
            var presenter = UnityEngine.Object.FindAnyObjectByType<LensCutterPresenter>(FindObjectsInactive.Include);
            Assert.IsNotNull(presenter, "LensCutterPresenter must exist in OpticalShop.unity.");
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsNotNull(player);

            // Seed shelf stock and reserve an order for the Cutter tray (no manual box pickup needed)
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("frame_plastic_square", 1));
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("lens_clear", 1));

            var (_, _, domainCustomer) = CreateWaitingForGlassesCustomer(gcr, "frame_plastic_square", "lens_clear", isPerfectFit: true);
            string orderId = domainCustomer.Id.ToString();
            var reserveRes = gcr.Inventory.ReserveOrderForCutterTray(orderId, "frame_plastic_square", "lens_clear");
            Assert.IsTrue(reserveRes.IsSuccess, reserveRes.Error);
            Assert.AreEqual(0, gcr.Inventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(0, gcr.Inventory.GetShelfQuantity("lens_clear"));

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.AreEqual(15, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(SpindleLedColor.Green, station.CurrentLedColor);
            Assert.IsFalse(station.HasAutoFeedClamp);

            // Unlock Auto-Feed Clamp (5s -> 1s load/unload)
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.AutoFeedClampId));
            Assert.IsTrue(station.HasAutoFeedClamp);

            Assert.IsTrue(station.CanInteract(player));
            Assert.AreEqual(UiStringKeys.PromptCutterLoadReservedOrder, station.InteractionPromptText);

            station.Interact(player);
            yield return null;

            Assert.IsTrue(station.HasActiveSession, "Interacting with reserved order in inventory must auto-load and start cutting.");
            Assert.IsNotNull(station.ActiveSession);
            Assert.AreEqual(1, station.ActiveSession.MaterialTier);
            Assert.IsFalse(station.ActiveSession.HasStressBar, "Tier 1 cut must have no stress bar.");
            Assert.AreEqual(0.5f, station.ActiveSession.ClampDuration, 0.001f, "Auto-Feed Clamp halves total 1.0s load/unload into 0.5s clamp + 0.5s release.");

            // Tick 0.5s clamp -> Cutting starts (CutterHumOptimal) -> 4.0s core cut -> 0.5s release -> Complete
            station.ActiveSession.Tick(0.5f);
            Assert.AreEqual(CutterExecutionStage.Cutting, station.ActiveSession.Stage);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CutterHumOptimal);

            station.ActiveSession.Tick(4.0f);
            Assert.AreEqual(CutterExecutionStage.Releasing, station.ActiveSession.Stage);

            station.ActiveSession.Tick(0.5f);
            yield return null;

            Assert.IsFalse(station.HasActiveSession);
            Assert.IsTrue(station.HasFinishedProduct, "Assembled GlassesItem must sit on output tray ready for Checkout.");
            Assert.IsNotNull(station.LastFinishedGlassesItem);
            Assert.IsTrue(station.LastAssembledGlassesData.HasValue);

            var data = station.LastAssembledGlassesData.Value;
            Assert.AreEqual("frame_plastic_square", data.FrameItemId);
            Assert.AreEqual("lens_clear", data.LensItemId);
            Assert.IsTrue(data.IsPerfectFit);
            Assert.AreEqual(75f, data.CalculatedRetailPrice, 0.01f, "Cutter must NOT apply legacy 1.5x multiplier (45 + 30 = 75).");

            Assert.AreEqual(14, progression.InstalledCutterHead.CutsRemaining, "Steel head durability must decrement 15 -> 14.");
            Assert.AreEqual(SpindleLedColor.Green, station.CurrentLedColor);
            Assert.IsFalse(gcr.Inventory.TryGetReservedOrder(orderId, out _), "Completed cut must release ReservedOrder entry.");
            Assert.IsFalse(audioSpy.PlayedCues.Contains(SoundCueId.CutterHeadSnap), "Cut completion must NOT play CutterHeadSnap.");
        }

        [UnityTest]
        public IEnumerator Given_WaitingForGlassesCustomer_When_PlayerEntersCutter_Then_PatienceFrozenUntilExit()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            // Customer A: WaitingForGlassesState (must freeze when player operates cutter)
            var (_, _, waitingCustomer) = CreateWaitingForGlassesCustomer(gcr, "frame_plastic_square", "lens_clear");
            // Customer B: AtSnellenExam (seated 1.0 u/s, must NOT freeze during cutter operation)
            var examCustomer = new DomainCustomer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear"));
            examCustomer.TransitionTo(CustomerStateId.AtFrontDesk);
            examCustomer.TransitionTo(CustomerStateId.AtSnellenExam);
            examCustomer.Patience.SetSeated(true);
            gcr.CustomerRepository.AddCustomer(examCustomer);

            // Enable graffiti (1.25x) and closing grace (2.0x) to verify freeze overrides all modifiers
            var rival = gcr.RivalRepository.GetRivalShop();
            rival.Attacks.ApplyGraffiti(3);
            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            dayCycle.Tick(480f, 2);
            Assert.IsTrue(dayCycle.IsGraceWindowActive);

            // Pause GCR.Update automatic deltaTime by running deterministic manual TickDomainCustomerPatience steps
            float beforeWait = waitingCustomer.Patience.CurrentPatience;
            gcr.TickDomainCustomerPatience(1.0f, hasActiveGraffiti: true, hasBoxClutterInLane: false);
            Assert.Less(waitingCustomer.Patience.CurrentPatience, beforeWait, "Before cutter enter, WaitingForGlasses patience must decay.");

            // Enter Lens Cutter workbench -> patience freezes at 0 u/s (overriding graffiti + grace!)
            station.EnterCutterInteraction();
            Assert.IsTrue(gcr.IsLensCutterOperating);
            Assert.IsTrue(gcr.HasActiveStationInteraction());

            float frozenPatience = waitingCustomer.Patience.CurrentPatience;
            float examBefore = examCustomer.Patience.CurrentPatience;
            gcr.TickDomainCustomerPatience(10.0f, hasActiveGraffiti: true, hasBoxClutterInLane: false);

            Assert.AreEqual(frozenPatience, waitingCustomer.Patience.CurrentPatience, 0.0001f, "WaitingForGlasses patience must be 100% frozen while operating Lens Cutter.");
            Assert.Less(examCustomer.Patience.CurrentPatience, examBefore, "Non-WaitingForGlasses customers must NOT be frozen by Lens Cutter.");

            // Exit Lens Cutter -> seated patience decay resumes immediately
            station.ExitCutterInteraction();
            Assert.IsFalse(gcr.IsLensCutterOperating);

            gcr.TickDomainCustomerPatience(2.0f, hasActiveGraffiti: true, hasBoxClutterInLane: false);
            Assert.Less(waitingCustomer.Patience.CurrentPatience, frozenPatience, "WaitingForGlasses patience must resume decaying after exiting cutter.");
        }

        [UnityTest]
        public IEnumerator Given_ShatterWithoutSpareLens_When_CutFails_Then_FrameReturnedAndCustomerExitsNeutral()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);

            var progression = gcr.ShopProgressionRepository.GetProgression();
            progression.SetInstalledCutterHead(new TestinaHead(TestinaType.Diamond));
            station.SyncLedIndicators();

            // Put exactly 1 Tier-3 frame & 1 Tier-3 lens in stock (0 spare lenses!)
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("frame_acetate_square", 1));
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("lens_photochromic", 1));

            var (_, fsm, domainCustomer) = CreateWaitingForGlassesCustomer(gcr, "frame_acetate_square", "lens_photochromic");
            string orderId = domainCustomer.Id.ToString();
            Assert.IsTrue(gcr.Inventory.ReserveOrderForCutterTray(orderId, "frame_acetate_square", "lens_photochromic").IsSuccess);
            Assert.IsTrue(station.TryLoadReservedOrder(orderId, domainCustomer.Id, -1.50f, true, false, fsm));

            var repEngine = gcr.ReputationRepository.GetReputationEngine();
            int xpBefore = repEngine.CurrentXP;

            Assert.IsTrue(station.StartCuttingSession());
            Assert.AreEqual(3, station.ActiveSession.MaterialTier);
            Assert.IsTrue(station.ActiveSession.HasStressBar);

            // Standard load = 2.5s clamp, then 5.0s unbraked T3 cut (+20%/s) hits 100% immediate shatter
            station.ActiveSession.Tick(2.5f);
            Assert.AreEqual(CutterExecutionStage.Cutting, station.ActiveSession.Stage);
            station.ActiveSession.Tick(5.0f);
            yield return null;

            Assert.IsFalse(station.HasActiveSession);
            Assert.IsTrue(station.LastShatterCancelledOrder);
            Assert.IsFalse(station.LastShatterRetriedWithSpare);
            Assert.IsFalse(station.HasFrame);
            Assert.IsFalse(station.HasLens);
            Assert.IsFalse(station.HasFinishedProduct);

            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CutterShatter);
            Assert.AreEqual(9, progression.InstalledCutterHead.CutsRemaining, "Even immediate shatter must consume 1 durability use.");

            // Frame returned undamaged to storage; destroyed lens is NOT returned; ReservedOrder cleared
            Assert.AreEqual(1, gcr.Inventory.GetOnHandQuantity("frame_acetate_square"), "Undamaged frame must return to storage.");
            Assert.AreEqual(0, gcr.Inventory.GetOnHandQuantity("lens_photochromic"), "Destroyed raw lens must NOT return to storage.");
            Assert.IsFalse(gcr.Inventory.TryGetReservedOrder(orderId, out _));

            // Customer transitions to ExitNeutralState with 0 XP change (Decision D19)
            Assert.AreEqual(CustomerStateId.ExitNeutral, domainCustomer.CurrentState);
            Assert.IsInstanceOf<ExitNeutralState>(fsm.CurrentState);
            Assert.AreEqual(xpBefore, repEngine.CurrentXP, "Shatter cancellation to ExitNeutral must award/deduct 0 XP.");
        }

        [UnityTest]
        public IEnumerator Given_Tier2And3CutsWithMagneticRackAndSpareLens_When_BrakedWornOrShattered_Then_RespectsBrakeRackSwapWornAudioAndSpareRetry()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);

            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            station.ResetState();

            var audioSpy = new RecordingAudioPort();
            station.SetAudioPort(audioSpy);
            // Scripted roll = 0 ensures ANY hazard would shatter with 75% roll; 0% hazard must still complete cleanly
            station.SetRandomProvider(new ScriptedRandomProvider(0));

            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.IsTrue(progression.UnlockUpgrade(ShopUpgradeCatalog.AutoFeedClampId));

            // 1. Magnetic Rack Swap + Yellow (<50% && >=20%) & Red (<20%) LEDs + Worn Screech
            var wornCarbide = new TestinaHead(TestinaType.Carbide, 2); // 2/12 = 16.7% (<20% Red, worn critical)
            var healthyCarbide = new TestinaHead(TestinaType.Carbide, 5); // 5/12 = 41.7% (Yellow)
            var freshDiamond = new TestinaHead(TestinaType.Diamond); // 10/10 = 100% (Green)

            Assert.IsTrue(station.TryAddHeadToRack(wornCarbide));
            Assert.IsTrue(station.TryAddHeadToRack(healthyCarbide));
            Assert.IsTrue(station.TryAddHeadToRack(freshDiamond));

            Assert.IsTrue(station.SwapHeadFromRack(0).IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CutterHeadSnap);
            Assert.AreEqual(SpindleLedColor.Red, station.CurrentLedColor);

            // T2 Metal Frame + Clear Lens with worn head (<20%) -> CutterScreechWorn & 0.6x progress speed + [Space] brake
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("frame_metal_square", 1));
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("lens_clear", 1));
            Assert.IsTrue(gcr.Inventory.ReserveOrderForCutterTray("order_t2", "frame_metal_square", "lens_clear").IsSuccess);
            Assert.IsTrue(station.TryLoadReservedOrder("order_t2"));

            Assert.IsTrue(station.StartCuttingSession());
            station.ActiveSession.Tick(0.5f); // Auto-Feed clamp
            Assert.AreEqual(CutterExecutionStage.Cutting, station.ActiveSession.Stage);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.CutterScreechWorn);

            // Unbraked 4.0s with worn 0.6x speed -> 4 * 0.6 / 6 = 0.40 progress, stress = 60% (unchanged stress rate!)
            station.ActiveSession.Tick(4.0f);
            Assert.AreEqual(0.40f, station.ActiveSession.NormalizedProgress, 0.01f);
            Assert.AreEqual(60f, station.ActiveSession.CurrentStress, 0.1f);

            // Hold [Space] brake -> stress falls (-10%/s) and progress continues at 0.5x * 0.6x = 0.3x
            station.ActiveSession.SetBraking(true);
            Assert.IsTrue(station.ActiveSession.IsBraking);
            station.ActiveSession.Tick(12.5f); // Completes cut (0.60 / 0.05 = 12s) + 0.5s release
            yield return null;

            Assert.IsTrue(station.HasFinishedProduct, "Braked T2 cut keeping stress <= 75% must succeed even with random roll 0.");
            Assert.AreEqual(1, wornCarbide.CutsRemaining);
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("frame_metal_square", 0) == false); // sanity
            station.ResetState();

            // 2. Swap to Yellow head then Green Diamond head, test T3 shatter + automatic shelf/backroom spare-lens retry
            Assert.IsTrue(station.SwapHeadFromRack(1).IsSuccess);
            Assert.AreEqual(SpindleLedColor.Yellow, station.CurrentLedColor);
            Assert.IsTrue(station.SwapHeadFromRack(2).IsSuccess);
            Assert.AreEqual(SpindleLedColor.Green, station.CurrentLedColor);

            // Put 1 lens on shelf + 1 spare lens in backroom -> reservation consumes shelf, shatter draws backroom spare
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("frame_acetate_square", 1));
            Assert.IsTrue(gcr.Inventory.TryAddToShelf("lens_photochromic", 1));
            gcr.Inventory.AddToBackroom("lens_photochromic", 1);

            Assert.IsTrue(gcr.Inventory.ReserveOrderForCutterTray("order_t3_retry", "frame_acetate_square", "lens_photochromic").IsSuccess);
            Assert.IsTrue(station.TryLoadReservedOrder("order_t3_retry"));
            Assert.IsTrue(station.StartCuttingSession());
            station.ActiveSession.Tick(0.5f); // clamp
            station.ActiveSession.Tick(5.0f); // unbraked T3 shatter at 100%
            yield return null;

            Assert.IsTrue(station.LastShatterRetriedWithSpare, "Spare lens in backroom must auto-load into tray for retry.");
            Assert.IsTrue(station.HasFrame);
            Assert.IsTrue(station.HasLens);
            Assert.AreEqual(0, gcr.Inventory.GetBackroomQuantity("lens_photochromic"), "Spare lens must be consumed on retry.");
            Assert.AreEqual(9, freshDiamond.CutsRemaining);

            // Also verify WorkbenchSafetyAdapter does not double-count active reserved tray items
            var safetyAdapter = new WorkbenchSafetyAdapter(gcr.Inventory, gcr.ShopProgressionRepository);
            var safetyResult = safetyAdapter.EjectActiveSlotsToShelves();
            Assert.AreEqual(1, safetyResult.ClearedFrames);
            Assert.AreEqual(1, safetyResult.ClearedLenses);
            Assert.AreEqual(1, gcr.Inventory.GetBackroomQuantity("frame_acetate_square"));
            Assert.AreEqual(1, gcr.Inventory.GetBackroomQuantity("lens_photochromic"));
        }
    }
}
