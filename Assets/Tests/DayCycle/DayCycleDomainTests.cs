using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Tests.DayCycle
{
    public class DayCycleDomainTests
    {
        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void TestInitialStateIsMorning()
        {
            var dc = new DayCycleAggregate(1, 480f);
            Assert.AreEqual(DayPhase.Morning, dc.CurrentPhase, "Initial phase must be Morning.");
            Assert.AreEqual(1, dc.CurrentDay, "Initial day must be 1.");
            Assert.IsTrue(dc.IsMorning, "IsMorning must be true.");
            Assert.IsFalse(dc.IsOpen, "IsOpen must be false.");
        }

        [Test]
        public void TestTransitionToOpenStarts480sTimer()
        {
            var dc = new DayCycleAggregate(1, 480f);
            var res = dc.TransitionToOpen();
            Assert.IsTrue(res.IsSuccess, "TransitionToOpen must succeed from Morning.");
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase, "Phase must be Open.");
            Assert.AreEqual(480f, dc.OperationalTimerRemaining, 0.01f, "Operational clock must start at 480s.");
        }

        [Test]
        public void TestOpenShopTickCountdown()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(100f, activeCustomerCount: 0);
            Assert.AreEqual(380f, dc.OperationalTimerRemaining, 0.01f, "Operational timer must decrement by 100s.");
        }

        [Test]
        public void TestClosingGraceWindowActivation()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            // Drain the 480s timer while active customers exist
            dc.Tick(480f, activeCustomerCount: 2);
            Assert.LessOrEqual(dc.OperationalTimerRemaining, 0f, "Timer must reach 0.");
            Assert.IsTrue(dc.IsGraceWindowActive, "Closing grace window must activate when active customers exist.");
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase, "Phase must stay Open during grace window.");

            // Tick through 60s grace window
            dc.Tick(60f, activeCustomerCount: 1);
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase, "Phase must transition to Night after 60s grace window expires.");
        }

        [Test]
        public void TestAdvanceToNextDayIncrementsCounter()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(480f, activeCustomerCount: 0);
            dc.TransitionToNight();
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase, "Must be in Night phase.");

            var res = dc.AdvanceToNextDay();
            Assert.IsTrue(res.IsSuccess, "AdvanceToNextDay must succeed from Night.");
            Assert.AreEqual(2, dc.CurrentDay, "CurrentDay must increment to 2.");
            Assert.AreEqual(DayPhase.Morning, dc.CurrentPhase, "CurrentPhase must be Morning.");
        }

        [Test]
        public void Given_AllRosterClearedBefore480s_When_EarlyCloseTriggered_Then_TransitionsToNightImmediately()
        {
            var dc = new DayCycleAggregate(1, 480f);
            var dcRepo = new TestDayCycleRepo(dc);
            var rep = new ReputationEngine(285);
            var repRepo = new TestRepRepo(rep);
            var rival = new RivalShop();
            rival.Attacks.DeployPromoter();
            var rivalRepo = new TestRivalRepo(rival);
            var audio = new SpyAudioPort();
            var bus = new SpyEventBus();

            var openUseCase = new OpenShopUseCase(dcRepo, bus, audio, repRepo);
            var earlyCloseUseCase = new TriggerEarlyCloseUseCase(dcRepo, bus, repRepo, audio, rivalRepo);

            Assert.IsTrue(openUseCase.Execute().IsSuccess);
            Assert.AreEqual(1, dc.SnapshottedOpenRepLevel);

            // Mid-Open XP crosses Lv 2 threshold (300 XP) — must defer until Night entry (D8)
            rep.AddXP(25, "Open sale", DayPhase.Open);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);

            // Advance 250s (before 480s); gating rejects if roster unspawned, customers present, exterior queue non-empty, or station active
            dc.Tick(250f, activeCustomerCount: 0);
            Assert.IsFalse(earlyCloseUseCase.CanExecute(isRosterFullySpawned: false, activeCustomerCount: 0));
            Assert.IsFalse(earlyCloseUseCase.CanExecute(isRosterFullySpawned: true, activeCustomerCount: 1));
            Assert.IsFalse(earlyCloseUseCase.CanExecute(isRosterFullySpawned: true, activeCustomerCount: 0, exteriorQueueCount: 1));
            Assert.IsFalse(earlyCloseUseCase.CanExecute(isRosterFullySpawned: true, activeCustomerCount: 0, exteriorQueueCount: 0, isStationInteractionActive: true));

            var rejected = earlyCloseUseCase.Execute(isRosterFullySpawned: false, activeCustomerCount: 0);
            Assert.IsTrue(rejected.IsFailure);
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase);

            // Eligible once full roster spawned (minus suppressed), 0 interior/exterior customers, no station active
            Assert.IsTrue(earlyCloseUseCase.CanExecute(isRosterFullySpawned: true, activeCustomerCount: 0, exteriorQueueCount: 0, isStationInteractionActive: false));
            var earlyResult = earlyCloseUseCase.Execute(isRosterFullySpawned: true, activeCustomerCount: 0);

            Assert.IsTrue(earlyResult.IsSuccess, earlyResult.Error);
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase);
            Assert.IsTrue(dc.LastCloseWasEarlyClose);
            Assert.AreEqual(0f, dc.OperationalTimerRemaining, 0.001f);
            Assert.AreEqual(2, rep.CurrentLevel, "Deferred level-up must apply upon Night entry via Early Close.");
            Assert.IsFalse(rep.HasPendingLevelUp);
            Assert.IsFalse(rival.Attacks.HasSidewalkPromoter, "Sidewalk Promoter must dismiss at Open Shop close.");
            Assert.IsTrue(audio.PlayedCues.Contains(SoundCueId.ClosingBell));
        }

        [Test]
        public void Given_540sElapsedWithRemainingCustomers_When_ForcedCloseRuns_Then_WalkoutsAppliedOnceAndItemsReturned()
        {
            var dc = new DayCycleAggregate(2, 480f);
            var dcRepo = new TestDayCycleRepo(dc);
            var rep = new ReputationEngine(295); // 5 XP short of Lv 2 (300)
            var repRepo = new TestRepRepo(rep);
            var customerRepo = new TestCustomerRepo();
            var c1 = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear"));
            var c2 = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, repairTaskIndex: 0));
            customerRepo.AddCustomer(c1);
            customerRepo.AddCustomer(c2);

            var safety = new SpySafetyService();
            var audio = new SpyAudioPort();
            var bus = new SpyEventBus();

            var openUseCase = new OpenShopUseCase(dcRepo, bus, audio, repRepo);
            var tickPatience = new TickCustomerPatienceUseCase(customerRepo, repRepo, bus, dcRepo);
            var tickClock = new TickOperationalClockUseCase(
                dcRepo, bus, customerRepo, repRepo, safety, inventoryService: null, audioPort: audio, tickPatienceUseCase: tickPatience);

            Assert.IsTrue(openUseCase.Execute().IsSuccess);

            // Earn +50 XP mid-Open (reaches 345 XP -> Pending Lv 2, stays Lv 1 during Open)
            rep.AddXP(50, "Mid-day sale", DayPhase.Open);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);

            // Tick 480s -> enters 60s Closing Grace and plays ClosingBell; level-up remains deferred
            tickClock.Execute(480f, customerRepo.ActiveCount);
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase);
            Assert.IsTrue(dc.IsGraceWindowActive);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.IsTrue(audio.PlayedCues.Contains(SoundCueId.ClosingBell));

            // Tick remaining 60s (540s total) -> forced close walkouts (-15 XP once each), safety item ejection, Night deferred level-up
            tickClock.Execute(60f, customerRepo.ActiveCount);
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase);
            Assert.IsTrue(dc.LastCloseWasForcedCutoff);
            Assert.AreEqual(CustomerStateId.ExitWalkout, c1.CurrentState);
            Assert.AreEqual(CustomerStateId.ExitWalkout, c2.CurrentState);
            Assert.IsTrue(c1.HasWalkoutPenaltyApplied);
            Assert.IsTrue(c2.HasWalkoutPenaltyApplied);
            // 345 - 15 - 15 = 315 XP (still >= 300 -> Lv 2 applied on Night entry)
            Assert.AreEqual(315, rep.CurrentXP);
            Assert.AreEqual(2, rep.CurrentLevel, "Deferred level-up must apply on Night entry after forced close.");
            Assert.IsTrue(safety.EjectCalled, "Workbench/station unfinished items must be returned on 540s forced close.");

            // Calling ForceClosingWalkouts again must be a no-op (never double-penalizes -15 XP)
            int extraWalkouts = tickPatience.ForceClosingWalkouts(DayPhase.Night);
            Assert.AreEqual(0, extraWalkouts);
            Assert.AreEqual(315, rep.CurrentXP);
        }

        [Test]
        public void Given_GamePaused_When_UpdateTicks_Then_ClockAndPatienceDoNotAdvance()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            var dcRepo = new TestDayCycleRepo(dc);

            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear"));
            customer.TransitionTo(CustomerStateId.LobbyQueuing);
            float initialPatience = customer.Patience.CurrentPatience;

            var customerRepo = new TestCustomerRepo();
            customerRepo.AddCustomer(customer);
            var repRepo = new TestRepRepo(new ReputationEngine(0));
            var bus = new SpyEventBus();

            var tickPatience = new TickCustomerPatienceUseCase(customerRepo, repRepo, bus, dcRepo);
            var tickClock = new TickOperationalClockUseCase(dcRepo, bus, customerRepo, repRepo, tickPatienceUseCase: tickPatience);

            // Pause freezes operational clock and patience in Open phase
            dc.SetPaused(true);
            Assert.IsTrue(dc.IsPaused);
            tickClock.Execute(30f, customerRepo.ActiveCount);
            tickPatience.Execute(30f, isLensCutterOperating: false, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);

            Assert.AreEqual(480f, dc.OperationalTimerRemaining, 0.001f, "Paused operational clock must not advance.");
            Assert.AreEqual(initialPatience, customer.Patience.CurrentPatience, 0.001f, "Paused customer patience must not decay.");

            // Pause toggles cleanly in Morning and Night phases too
            var morningDc = new DayCycleAggregate(1, 480f);
            morningDc.SetPaused(true);
            Assert.IsTrue(morningDc.IsPaused);
            morningDc.SetPaused(false);
            Assert.IsFalse(morningDc.IsPaused);

            // Resume restores ticking
            dc.SetPaused(false);
            tickClock.Execute(10f, customerRepo.ActiveCount);
            tickPatience.Execute(5f, isLensCutterOperating: false, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);

            Assert.AreEqual(470f, dc.OperationalTimerRemaining, 0.001f);
            Assert.Less(customer.Patience.CurrentPatience, initialPatience);
        }

        [Test]
        public void Given_NightPhase_When_SleepAndAdvanceDayExecuted_Then_RunsSafetySweepRivalResolutionAdvanceMorningTransitionAndAtomicSaveInOrder()
        {
            var dc = new DayCycleAggregate(2, 480f);
            dc.LoadState(2, DayPhase.Night, 0f, false, 0f);
            dc.SnapshotOpenReputationLevel(1);
            var dcRepo = new TestDayCycleRepo(dc);

            var wallet = new Wallet(250m);
            wallet.Credit(300.00m, TransactionType.SaleFrame, "Day 2 frame + lens core revenue"); // Exceeds Lv1 R_target ($290.25)
            var walletRepo = new TestWalletRepo(wallet);

            var rep = new ReputationEngine(100);
            var repRepo = new TestRepRepo(rep);

            var rival = new RivalShop(initialVitality: 100f);
            rival.AuthorizeSabotageTonight(SabotageType.SprayPaintFacade, currentRepLevel: 2);
            var rivalRepo = new TestRivalRepo(rival);

            var progression = new ShopProgressionState();
            var progRepo = new TestProgressionRepo(progression);

            var callOrder = new List<string>();
            var safety = new SpySafetyService(callOrder, progression);
            var inventory = new SpyInventoryService(callOrder);
            var storage = new SpyStoragePort(callOrder);
            var serializer = new SpySerializerPort();
            var audio = new SpyAudioPort();
            var bus = new SpyEventBus();

            var rivalTurnUseCase = new ProcessOvernightRivalTurnUseCase(rivalRepo, new FixedDoubleRandom(0.10), bus); // 0.10 < 0.40 triggers Morning attack on Day 3
            var advanceDayUseCase = new AdvanceDayUseCase(dcRepo, bus);
            var saveGameUseCase = new SaveGameUseCase(
                dcRepo, walletRepo, repRepo, new TestPricingRepo(new PricingMatrix()), rivalRepo,
                safety, storage, serializer, bus, progRepo, inventory);

            var sleepUseCase = new SleepAndAdvanceDayUseCase(
                dcRepo,
                walletRepo,
                repRepo,
                rivalRepo,
                progRepo,
                safety,
                inventory,
                rivalTurnUseCase,
                advanceDayUseCase,
                saveGameUseCase,
                catalogProvider: null,
                audioPort: audio);

            var res = sleepUseCase.Execute("save_slot_01", enableIncomingRivalAttacks: true);

            Assert.IsTrue(res.IsSuccess, res.Error);
            var value = res.Value;
            Assert.AreEqual(2, value.CompletedDay);
            Assert.AreEqual(3, value.NewDay);
            Assert.AreEqual(DayPhase.Morning, value.NewPhase);

            // Step 1: Safety ejection + floor box sweep happened BEFORE morning transition & save
            Assert.IsTrue(safety.EjectCalled);
            Assert.IsTrue(safety.SweepCalled);

            // Step 2: Rival resolved (-5% because $300 >= $290.25), D26 auth reset, financial report recorded
            Assert.IsTrue(value.RivalResolution.TargetMet);
            Assert.AreEqual(95f, rival.Vitality, 0.01f);
            Assert.IsFalse(rival.IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));
            Assert.AreEqual(1, progression.FinancialReportHistory.Count);
            Assert.AreEqual(2, progression.FinancialReportHistory[0].Day);

            // Step 3: Day advanced to Day 3 Morning, Morning inventory transition ran, and Morning attack rolled
            Assert.IsTrue(inventory.MorningTransitionCalled);
            Assert.IsNotNull(value.MorningAttackResult);
            Assert.IsTrue(value.MorningAttackResult.TriggeredAttack.HasValue);

            // Step 4: Atomic save ran AFTER Morning transition without re-sweeping Morning boxes
            Assert.IsTrue(storage.Exists("save_slot_01"));
            Assert.AreEqual(3, value.SaveMetadata.InGameDay);
            Assert.IsTrue(audio.PlayedCues.Contains(SoundCueId.SleepSnore));

            int ejectIdx = callOrder.IndexOf("EjectActiveSlotsToShelves");
            int sweepIdx = callOrder.IndexOf("SweepBedtimeFloorBoxes");
            int morningIdx = callOrder.IndexOf("ProcessMorningTransition");
            int saveIdx = callOrder.IndexOf("SaveAtomic");
            Assert.Less(ejectIdx, sweepIdx);
            Assert.Less(sweepIdx, morningIdx);
            Assert.Less(morningIdx, saveIdx);
            Assert.IsFalse(callOrder.GetRange(morningIdx, callOrder.Count - morningIdx).Contains("SweepBedtimeFloorBoxes"),
                "Save step must not re-sweep freshly delivered Morning boxes.");
        }

        private sealed class FixedDoubleRandom : IRandomProvider
        {
            private readonly double _value;
            public FixedDoubleRandom(double value) => _value = value;
            public int Next(int minInclusive, int maxExclusive) => minInclusive;
            public double NextDouble() => _value;
            public float Range(float minInclusive, float maxInclusive) => minInclusive;
        }

        private sealed class SpyAudioPort : IAudioPort
        {
            public List<SoundCueId> PlayedCues { get; } = new List<SoundCueId>();
            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) { }
        }

        private sealed class SpyEventBus : IDomainEventBus
        {
            public List<IDomainEvent> Events { get; } = new List<IDomainEvent>();
            public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent => Events.Add(domainEvent);
            public void PublishAll(IEnumerable<IDomainEvent> domainEvents)
            {
                if (domainEvents == null) return;
                Events.AddRange(domainEvents);
            }
            public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent { }
            public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent { }
        }

        private sealed class SpySafetyService : IWorkbenchSafetyService
        {
            private readonly List<string> _callOrder;
            private readonly ShopProgressionState _progression;
            public bool EjectCalled { get; private set; }
            public bool SweepCalled { get; private set; }

            public SpySafetyService(List<string> callOrder = null, ShopProgressionState progression = null)
            {
                _callOrder = callOrder;
                _progression = progression;
            }

            public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
            {
                EjectCalled = true;
                _callOrder?.Add(nameof(EjectActiveSlotsToShelves));
                _progression?.AddToBackroom("frame_plastic_square", 1);
                return new WorkbenchSafetyResetResult(clearedLenses: 0, clearedFrames: 1);
            }

            public WorkbenchSafetyResetResult SweepBedtimeFloorBoxes()
            {
                SweepCalled = true;
                _callOrder?.Add(nameof(SweepBedtimeFloorBoxes));
                return new WorkbenchSafetyResetResult(0, 0, sweptBoxCount: 1, sweptBoxUnits: 2);
            }
        }

        private sealed class SpyInventoryService : IInventoryService
        {
            private readonly List<string> _callOrder;
            public bool MorningTransitionCalled { get; private set; }
            public SpyInventoryService(List<string> callOrder) => _callOrder = callOrder;

            public bool OrderItems(string itemId, int quantity) => true;
            public int GetInTransitQuantity(string itemId) => 0;
            public int GetRemainingNightlyOrderAllowance(string itemId) => 50;
            public IReadOnlyDictionary<string, int> GetInTransitQuantities() => new Dictionary<string, int>();
            public int GetBoxedQuantity(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetBoxedQuantities() => new Dictionary<string, int>();
            public IReadOnlyList<DeliveryBoxManifest> BuildBoxedDeliveryManifests() => Array.Empty<DeliveryBoxManifest>();
            public int GetTotalBoxCount() => 0;
            public bool TryTakeFromBoxed(string itemId, int quantity = 1) => false;
            public bool TryUnpackCutterHeadToRack(string itemId, ShopProgressionState progression) => false;
            public int GetShelfQuantity(string itemId) => 0;
            public IReadOnlyList<ShelfSlotRecord> GetShelfSlots() => Array.Empty<ShelfSlotRecord>();
            public bool TryStockShelf(string itemId) => false;
            public bool TryStockShelfSlot(string shelfId, int slotIndex, string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryAddToShelf(string itemId, int quantity, string shelfId = InventoryPoolRules.DEFAULT_SHELF_ID) => false;
            public bool HasStockOnShelf(string itemId) => false;
            public bool ConsumeFromShelf(string itemId) => false;
            public int GetBackroomQuantity(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetBackroomQuantities() => new Dictionary<string, int>();
            public void AddToBackroom(string itemId, int quantity) { }
            public bool TryConsumeFromBackroom(string itemId, int quantity = 1) => false;
            public int GetImpulseRackQuantity(string itemId) => 0;
            public IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots() => Array.Empty<ImpulseRackSlotRecord>();
            public bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryConsumeImpulseAccessory(string itemId) => false;
            public int AutoRefillImpulseRackFromBackroom() => 0;
            public int GetOnHandQuantity(string itemId) => 0;
            public bool HasOnHandStock(string itemId, int requiredQuantity = 1) => false;
            public Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId) => Result.Failure<ReservedOrderStock>("Unused");
            public bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation) { reservation = null; return false; }
            public IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders() => new Dictionary<string, ReservedOrderStock>();
            public Result TryDrawSpareLensForShatter(string orderId) => Result.Failure("Unused");
            public Result CompleteReservedOrder(string orderId) => Result.Failure("Unused");
            public Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false) => Result.Failure("Unused");
            public int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses) { releasedFrames = 0; releasedLenses = 0; return 0; }
            public void InitializeDay1StarterBoxes() { }
            public MorningTransitionResult ProcessMorningTransition()
            {
                MorningTransitionCalled = true;
                _callOrder?.Add(nameof(ProcessMorningTransition));
                return new MorningTransitionResult(0, 0, 0, Array.Empty<DeliveryBoxManifest>());
            }
            public void ProcessMorningDeliveries() => ProcessMorningTransition();
            public void ProcessDeliveriesImmediate() { }
            public BedtimeSweepResult SweepBoxedToBackroom() => new BedtimeSweepResult(0, 0);
            public void CaptureToProgression(ShopProgressionState progression) { }
            public void RestoreFromProgression(ShopProgressionState progression) { }
        }

        private sealed class SpyStoragePort : ISaveStoragePort
        {
            private readonly List<string> _callOrder;
            private readonly Dictionary<string, string> _files = new Dictionary<string, string>();
            public SpyStoragePort(List<string> callOrder) => _callOrder = callOrder;

            public void SaveAtomic(string slotKey, string payload)
            {
                _callOrder?.Add(nameof(SaveAtomic));
                _files[slotKey] = payload;
            }
            public string Load(string slotKey) => _files[slotKey];
            public bool Exists(string slotKey) => _files.ContainsKey(slotKey);
            public bool BackupExists(string slotKey) => false;
            public string LoadBackup(string slotKey) => string.Empty;
            public void Delete(string slotKey) => _files.Remove(slotKey);
            public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots() => Array.Empty<SaveSlotMetadata>();
        }

        private sealed class SpySerializerPort : IJsonSerializerPort
        {
            public string Serialize<T>(T obj) => "{\"SchemaVersion\":1}";
            public T Deserialize<T>(string json) => default;
        }

        private sealed class TestDayCycleRepo : IDayCycleRepository
        {
            private DayCycleAggregate _dc;
            public TestDayCycleRepo(DayCycleAggregate dc) => _dc = dc;
            public DayCycleAggregate GetDayCycle() => _dc;
            public void SaveDayCycle(DayCycleAggregate dayCycle) => _dc = dayCycle;
        }

        private sealed class TestWalletRepo : IWalletRepository
        {
            private Wallet _w;
            public TestWalletRepo(Wallet w) => _w = w;
            public Wallet GetWallet() => _w;
            public void SaveWallet(Wallet wallet) => _w = wallet;
        }

        private sealed class TestRepRepo : IReputationRepository
        {
            private ReputationEngine _re;
            public TestRepRepo(ReputationEngine re) => _re = re;
            public ReputationEngine GetReputationEngine() => _re;
            public void SaveReputationEngine(ReputationEngine engine) => _re = engine;
        }

        private sealed class TestPricingRepo : IPricingRepository
        {
            private PricingMatrix _pm;
            public TestPricingRepo(PricingMatrix pm) => _pm = pm;
            public PricingMatrix GetPricingMatrix() => _pm;
            public void SavePricingMatrix(PricingMatrix pm) => _pm = pm;
        }

        private sealed class TestRivalRepo : IRivalShopRepository
        {
            private RivalShop _rs;
            public TestRivalRepo(RivalShop rs) => _rs = rs;
            public RivalShop GetRivalShop() => _rs;
            public void SaveRivalShop(RivalShop rs) => _rs = rs;
        }

        private sealed class TestProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _state;
            public TestProgressionRepo(ShopProgressionState state) => _state = state;
            public ShopProgressionState GetProgression() => _state;
            public void SaveProgression(ShopProgressionState state) => _state = state;
        }

        private sealed class TestCustomerRepo : ICustomerRepository
        {
            private readonly List<Customer> _customers = new List<Customer>();
            public IReadOnlyList<Customer> GetActiveCustomers() => _customers;
            public Customer GetCustomerById(Guid id) => _customers.Find(c => c.Id == id);
            public void AddCustomer(Customer customer) { if (customer != null) _customers.Add(customer); }
            public void RemoveCustomer(Guid id) => _customers.RemoveAll(c => c.Id == id);
            public int ActiveCount => _customers.Count;
        }
    }
}