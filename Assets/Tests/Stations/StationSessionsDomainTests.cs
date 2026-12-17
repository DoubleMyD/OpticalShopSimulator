using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Cutter;
using OpticalShop.Domain.Stations.Repair;
using OpticalShop.Domain.Stations.Snellen;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.Stations
{
    public class StationSessionsDomainTests
    {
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
                int val = _ints.Count > 0 ? _ints.Dequeue() : _fallbackInt;
                if (val < minInclusive) return minInclusive;
                if (val >= maxExclusive) return maxExclusive - 1;
                return val;
            }

            public double NextDouble() => 0.0;
            public float Range(float minInclusive, float maxInclusive) => minInclusive;
        }

        private sealed class RecordingAudioPort : IAudioPort
        {
            public readonly List<SoundCueId> PlayedCues = new List<SoundCueId>();
            public readonly List<SoundCueId> StoppedCues = new List<SoundCueId>();
            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) => StoppedCues.Add(cueId);
        }

        private sealed class InMemoryWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public InMemoryWalletRepo(Wallet wallet) => _wallet = wallet;
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class InMemoryReputationRepo : IReputationRepository
        {
            private ReputationEngine _rep;
            public InMemoryReputationRepo(ReputationEngine rep) => _rep = rep;
            public ReputationEngine GetReputationEngine() => _rep;
            public void SaveReputationEngine(ReputationEngine rep) => _rep = rep;
        }

        private sealed class InMemoryCustomerRepo : ICustomerRepository
        {
            private readonly Dictionary<Guid, Customer> _customers = new Dictionary<Guid, Customer>();
            public void AddCustomer(Customer customer) => _customers[customer.Id] = customer;
            public void RemoveCustomer(Guid id) => _customers.Remove(id);
            public Customer GetCustomerById(Guid id) => _customers.TryGetValue(id, out var c) ? c : null;
            public IReadOnlyList<Customer> GetActiveCustomers() => _customers.Values.Where(c => !c.IsFinished).ToList();
            public int ActiveCount => _customers.Values.Count(c => !c.IsFinished);
        }

        private sealed class InMemoryDayCycleRepo : IDayCycleRepository
        {
            private DayCycleAggregate _cycle;
            public InMemoryDayCycleRepo(DayCycleAggregate cycle) => _cycle = cycle;
            public DayCycleAggregate GetDayCycle() => _cycle;
            public void SaveDayCycle(DayCycleAggregate dayCycle) => _cycle = dayCycle;
        }

        private sealed class InMemoryRivalRepo : IRivalShopRepository
        {
            private RivalShop _rival;
            public InMemoryRivalRepo(RivalShop rival) => _rival = rival;
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rivalShop) => _rival = rivalShop;
        }

        private sealed class StubImpulseInventoryService : IInventoryService
        {
            private readonly Dictionary<string, int> _impulse = new Dictionary<string, int>(StringComparer.Ordinal);
            public void SetImpulseQty(string itemId, int qty) => _impulse[itemId] = qty;
            public int GetImpulseRackQuantity(string itemId) => _impulse.TryGetValue(itemId, out int q) ? q : 0;
            public bool TryConsumeImpulseAccessory(string itemId)
            {
                if (GetImpulseRackQuantity(itemId) <= 0) return false;
                _impulse[itemId]--;
                return true;
            }
            public bool OrderItems(string itemId, int quantity) => false;
            public int GetInTransitQuantity(string itemId) => 0;
            public int GetRemainingNightlyOrderAllowance(string itemId) => 0;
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
            public IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots() => Array.Empty<ImpulseRackSlotRecord>();
            public bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public int AutoRefillImpulseRackFromBackroom() => 0;
            public int GetOnHandQuantity(string itemId) => GetImpulseRackQuantity(itemId);
            public bool HasOnHandStock(string itemId, int requiredQuantity = 1) => GetOnHandQuantity(itemId) >= requiredQuantity;
            public Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId) => Result.Failure<ReservedOrderStock>("N/A");
            public bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation) { reservation = null; return false; }
            public IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders() => new Dictionary<string, ReservedOrderStock>();
            public Result TryDrawSpareLensForShatter(string orderId) => Result.Failure("N/A");
            public Result CompleteReservedOrder(string orderId) => Result.Failure("N/A");
            public Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false) => Result.Failure("N/A");
            public int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses) { releasedFrames = 0; releasedLenses = 0; return 0; }
            public void InitializeDay1StarterBoxes() { }
            public MorningTransitionResult ProcessMorningTransition() => new MorningTransitionResult(0, 0, 0, Array.Empty<DeliveryBoxManifest>());
            public void ProcessMorningDeliveries() { }
            public void ProcessDeliveriesImmediate() { }
            public BedtimeSweepResult SweepBoxedToBackroom() => new BedtimeSweepResult(0, 0);
            public void CaptureToProgression(ShopProgressionState progression) { }
            public void RestoreFromProgression(ShopProgressionState progression) { }
        }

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
        public void Given_SnellenTargetAndMeasured_When_Axis180Vs10_Then_ShortestMod180ErrorIs10()
        {
            Assert.AreEqual(0, SnellenExamSession.NormalizeAxisMod180(180));
            Assert.AreEqual(10, SnellenExamSession.ShortestAngularDistanceMod180(180, 10));
            Assert.AreEqual(5, SnellenExamSession.ShortestAngularDistanceMod180(180, 175));
            Assert.AreEqual(10, SnellenExamSession.ShortestAngularDistanceMod180(170, 0));

            // 180° target vs 10° measured has shortest mod-180° distance = 10° (> ±5° Perfect band) -> Sloppy Fit
            var targetRx = new Prescription(sphereOD: -1.50f, sphereOS: -2.00f, cylinderOD: -1.00f, cylinderOS: -1.00f, axisOD: 180, axisOS: 180);
            var sloppySession = new SnellenExamSession(targetRx, shopRepLevel: 3);
            sloppySession.SelectSphere(-1.50f); sloppySession.AdvancePhase();
            sloppySession.SelectCylinder(-1.00f); sloppySession.AdvancePhase();
            sloppySession.SelectAxis(10); sloppySession.AdvancePhase();
            sloppySession.SelectSphere(-2.00f); sloppySession.AdvancePhase();
            sloppySession.SelectCylinder(-1.00f); sloppySession.AdvancePhase();
            sloppySession.SelectAxis(10); sloppySession.AdvancePhase();

            Assert.AreEqual(ExamPhase.Completed, sloppySession.CurrentPhase);
            var sloppyRx = sloppySession.FinalizePrescription();
            Assert.IsFalse(sloppyRx.IsPerfectFit, "Axis 180 vs 10 (10° error mod 180°) must not qualify as Perfect Fit.");
            Assert.IsTrue(sloppyRx.IsSloppyFit, "Sloppy Fit must never fail the exam.");

            // 180° target vs 0° (or 175° = 5° error) -> Perfect Fit
            var perfectSession = new SnellenExamSession(targetRx, shopRepLevel: 3);
            perfectSession.SelectSphere(-1.50f); perfectSession.AdvancePhase();
            perfectSession.SelectCylinder(-1.00f); perfectSession.AdvancePhase();
            perfectSession.SelectAxis(0); perfectSession.AdvancePhase();
            perfectSession.SelectSphere(-2.00f); perfectSession.AdvancePhase();
            perfectSession.SelectCylinder(-1.00f); perfectSession.AdvancePhase();
            perfectSession.SelectAxis(175); perfectSession.AdvancePhase();

            var perfectRx = perfectSession.FinalizePrescription();
            Assert.IsTrue(perfectRx.IsPerfectFit, "Axis 0° and 175° vs 180° (<= 5° mod 180°) must qualify as Perfect Fit.");
            Assert.IsFalse(perfectRx.IsSloppyFit);
        }

        [Test]
        public void Given_SloppyFitFairAndMarkup_When_FinalPriceComputed_Then_ExactChangeAlwaysRepresentableWithoutNickels()
        {
            // Explicit formula verification (GDD §7.1 D16):
            // Fair: $45 + $30 = $75 Psug, wholesale $25 -> max(25, 75 - 7.50) = $67.50
            Assert.AreEqual(67.50m, SnellenExamSession.CalculateSloppyFitPrice(75.00m, 75.00m, 25.00m));
            // SuperDeal ($67 <= $75): max(25, 67 - 7.50) = $59.50
            Assert.AreEqual(59.50m, SnellenExamSession.CalculateSloppyFitPrice(67.00m, 75.00m, 25.00m));
            // AcceptedMarkup ($81 > $75): max(25, 0.90 * 81) = $72.90
            Assert.AreEqual(72.90m, SnellenExamSession.CalculateSloppyFitPrice(81.00m, 75.00m, 25.00m));
            // Wholesale floor clamp
            Assert.AreEqual(25.00m, SnellenExamSession.CalculateSloppyFitPrice(26.00m, 75.00m, 25.00m));

            var catalog = InMemoryCatalogProvider.CreateDefault();
            var frames = catalog.GetItemsByCategoryAndMaxLevel(ItemCategory.Frame, ReputationEngine.MAX_LEVEL);
            var lenses = catalog.GetItemsByCategoryAndMaxLevel(ItemCategory.Lens, ReputationEngine.MAX_LEVEL);
            decimal[] steps = { 10m, 20m, 50m, 100m };

            foreach (var frame in frames)
            {
                foreach (var lens in lenses)
                {
                    decimal pSug = frame.SuggestedRetail + lens.SuggestedRetail;
                    decimal pWholesale = frame.BaseCost + lens.BaseCost;
                    decimal superDeal = decimal.Truncate(0.90m * pSug);
                    decimal maxMarkup = decimal.Truncate(1.15m * pSug);

                    // Check SuperDeal, Fair, and all whole-dollar Accepted Markups
                    var testPrices = new List<decimal> { superDeal, pSug };
                    for (decimal p = pSug + 1m; p <= maxMarkup; p += 1m)
                    {
                        testPrices.Add(p);
                    }

                    foreach (decimal pConfigured in testPrices)
                    {
                        decimal sloppyTotal = SnellenExamSession.CalculateSloppyFitPrice(pConfigured, pSug, pWholesale);
                        foreach (decimal step in steps)
                        {
                            decimal offer = CashRegisterSession.CalculateCashOffer(sloppyTotal, step);
                            decimal changeDue = offer - sloppyTotal;
                            Assert.IsTrue(
                                CashRegisterSession.TryAssembleExactChange(changeDue, out var coins),
                                $"Exact change failed for sloppy total ${sloppyTotal:F2}, offer ${offer:F2}, change ${changeDue:F2}");
                            Assert.AreEqual(changeDue, coins.Sum());
                        }
                    }
                }
            }
        }

        [Test]
        public void Given_SnellenExam_When_TargetGeneratedAndUpgradesApplied_Then_RespectsExactSphereCylNoneAndPresets()
        {
            var rng = new DefaultRandomProvider(2026);

            // Lv1-2: Sphere 0.50-2.00 D in 0.50 steps, never 0, |OD-OS| <= 1.50 D, Cyl = 0
            for (int i = 0; i < 40; i++)
            {
                var rx = SnellenExamSession.GenerateTargetPrescription(2, rng);
                Assert.AreNotEqual(0f, rx.SphereOD);
                Assert.AreNotEqual(0f, rx.SphereOS);
                Assert.LessOrEqual(Math.Abs(rx.SphereOD), 2.001f);
                Assert.LessOrEqual(Math.Abs(rx.SphereOS), 2.001f);
                Assert.LessOrEqual(Math.Abs(rx.SphereOD - rx.SphereOS), 1.501f);
                Assert.AreEqual(0f, rx.CylinderOD);
                Assert.AreEqual(0f, rx.CylinderOS);
            }

            // Lv3+: Sphere up to 3.00 D, Cyl 0 or -0.50..-2.00 in 0.25 steps, Axis 10..180
            bool sawNone = false;
            bool sawAstig = false;
            for (int i = 0; i < 60; i++)
            {
                var rx = SnellenExamSession.GenerateTargetPrescription(4, rng);
                Assert.AreNotEqual(0f, rx.SphereOD);
                Assert.AreNotEqual(0f, rx.SphereOS);
                Assert.LessOrEqual(Math.Abs(rx.SphereOD), 3.001f);
                Assert.LessOrEqual(Math.Abs(rx.SphereOS), 3.001f);
                Assert.LessOrEqual(Math.Abs(rx.SphereOD - rx.SphereOS), 1.501f);

                if (Math.Abs(rx.CylinderOD) < 0.001f) sawNone = true;
                else
                {
                    sawAstig = true;
                    Assert.GreaterOrEqual(rx.CylinderOD, -2.001f);
                    Assert.LessOrEqual(rx.CylinderOD, -0.499f);
                    Assert.GreaterOrEqual(rx.AxisOD, 10);
                    Assert.LessOrEqual(rx.AxisOD, 180);
                    Assert.AreEqual(0, rx.AxisOD % 10);
                }
            }
            Assert.IsTrue(sawNone && sawAstig, "Lv3+ generation must produce both None and astigmatism cylinders.");

            // Sphere Perfect Fit requires exact step (0.25 D off is Sloppy, NOT Perfect!)
            var sphereTarget = new Prescription(-1.50f, -2.00f);
            var sphereSession = new SnellenExamSession(sphereTarget, shopRepLevel: 1);
            sphereSession.SelectSphere(-1.50f); sphereSession.AdvancePhase();
            sphereSession.SelectSphere(-2.25f); sphereSession.AdvancePhase(); // 0.25 D off
            var sphereMeasured = sphereSession.FinalizePrescription();
            Assert.IsFalse(sphereMeasured.IsPerfectFit, "Legacy <=0.25 D sphere tolerance is removed; sphere must match exact step.");
            Assert.IsTrue(sphereMeasured.IsSloppyFit);

            // Lv3+ with target Cyl = 0 (None): Cylinder phases must NOT be skipped, and non-None cylinder breaks Perfect Fit
            var zeroCylTarget = new Prescription(-1.00f, -1.00f, 0f, -1.00f, 0, 90);
            var zeroCylSession = new SnellenExamSession(zeroCylTarget, shopRepLevel: 3);
            Assert.IsTrue(zeroCylSession.IsAstigmatismRequired);
            zeroCylSession.SelectSphere(-1.00f); zeroCylSession.AdvancePhase();
            Assert.AreEqual(ExamPhase.CylinderOD, zeroCylSession.CurrentPhase);
            zeroCylSession.SelectCylinder(-0.50f); zeroCylSession.AdvancePhase(); // Wrong: target is 0 (None)
            zeroCylSession.SelectAxis(0); zeroCylSession.AdvancePhase();
            zeroCylSession.SelectSphere(-1.00f); zeroCylSession.AdvancePhase();
            zeroCylSession.SelectCylinder(-1.00f); zeroCylSession.AdvancePhase();
            zeroCylSession.SelectAxis(90); zeroCylSession.AdvancePhase();
            var zeroCylResult = zeroCylSession.FinalizePrescription();
            Assert.IsFalse(zeroCylResult.IsPerfectFit, "Target Cyl=0 requires None; selecting -0.50 D must be Sloppy Fit.");
            Assert.IsTrue(zeroCylResult.IsSloppyFit);

            // Auto-Phoropter + Digital Refractor pre-sets via IRandomProvider
            var presetTarget = new Prescription(0.50f, -3.00f, 0f, -0.75f, 0, 170);
            var presetSession = new SnellenExamSession(
                presetTarget,
                shopRepLevel: 5,
                hasAutoPhoropter: true,
                hasDigitalRefractor: true,
                randomProvider: new DefaultRandomProvider(42));

            Assert.AreEqual(0.50f, Math.Abs(presetSession.SelectedSphereOD - presetTarget.SphereOD), 0.001f, "Digital Refractor must pre-set Sphere 1 step (0.50 D) away.");
            Assert.AreEqual(0.50f, Math.Abs(presetSession.SelectedSphereOS - presetTarget.SphereOS), 0.001f);
            Assert.AreEqual(0.50f, Math.Abs(presetSession.SelectedCylinderOD - presetTarget.CylinderOD), 0.001f, "Auto-Phoropter must pre-set Cyl 2 steps (0.50 D) away.");
            Assert.AreEqual(0.50f, Math.Abs(presetSession.SelectedCylinderOS - presetTarget.CylinderOS), 0.001f);
            Assert.AreEqual(10, SnellenExamSession.ShortestAngularDistanceMod180(presetSession.SelectedAxisOD, presetTarget.AxisOD), "When Cyl=0, Auto-Phoropter sets Axis 1 step (10°) away.");
            Assert.AreEqual(20, SnellenExamSession.ShortestAngularDistanceMod180(presetSession.SelectedAxisOS, presetTarget.AxisOS), "When Cyl!=0, Auto-Phoropter sets Axis 2 steps (20°) away.");
        }

        [Test]
        public void Given_Tier2And3Cuts_When_Ticked_Then_BrakePrevents100PercentShatterAndEveryAttemptConsumes1Durability()
        {
            // Head integer uses & wear bands
            var steel = new TestinaHead(TestinaType.Steel);
            var carbide = new TestinaHead(TestinaType.Carbide);
            var diamond = new TestinaHead(TestinaType.Diamond);
            Assert.AreEqual(15, steel.MaxCuts);
            Assert.AreEqual(12, carbide.MaxCuts);
            Assert.AreEqual(10, diamond.MaxCuts);
            Assert.AreEqual(SpindleLedColor.Green, new TestinaHead(TestinaType.Diamond, 5).LedIndicator);
            Assert.AreEqual(SpindleLedColor.Yellow, new TestinaHead(TestinaType.Diamond, 4).LedIndicator);
            Assert.AreEqual(SpindleLedColor.Yellow, new TestinaHead(TestinaType.Diamond, 2).LedIndicator);
            Assert.AreEqual(SpindleLedColor.Red, new TestinaHead(TestinaType.Diamond, 1).LedIndicator);
            Assert.IsTrue(new TestinaHead(TestinaType.Diamond, 1).IsWornCritical);

            // T3 without brake hits 100% stress at 5s -> immediate shatter AND consumes 1 durability
            var diamondForUnbraked = new TestinaHead(TestinaType.Diamond);
            var unbrakedT3 = new LensCutterSession(diamondForUnbraked, new ScriptedRandomProvider(99));
            unbrakedT3.LoadMaterials("frame_acetate_square", 3, "lens_clear", 1);
            Assert.AreEqual(3, unbrakedT3.MaterialTier, "Material tier must be max(frameTier, lensTier).");
            Assert.IsTrue(unbrakedT3.StartCut().IsSuccess);
            unbrakedT3.Tick(5.0f, isBraking: false);
            Assert.IsTrue(unbrakedT3.IsShattered, "T3 unbraked for 5s reaches 100% stress and shatters immediately.");
            Assert.IsFalse(unbrakedT3.IsCutComplete);
            Assert.AreEqual(9, diamondForUnbraked.CutsRemaining, "Every cut attempt including immediate shatter must consume 1 durability.");

            // T2 with brake stays <= 75% stress and completes safely with 0% shatter risk
            var carbideHead = new TestinaHead(TestinaType.Carbide);
            var brakedT2 = new LensCutterSession(carbideHead, new ScriptedRandomProvider(0)); // Roll 0 would shatter if any hazard occurred!
            brakedT2.LoadMaterials("frame_metal_square", 2, "lens_clear", 1);
            Assert.IsTrue(brakedT2.StartCut().IsSuccess);
            brakedT2.Tick(4.0f, isBraking: false); // 4/6 progress, 60% stress
            brakedT2.Tick(4.0f, isBraking: true);  // +2/6 progress = 1.0, stress drops 60% -> 20%
            Assert.IsTrue(brakedT2.IsCutComplete);
            Assert.IsFalse(brakedT2.IsShattered, "Keeping stress <= 75% yields 0% shatter risk.");
            Assert.AreEqual(11, carbideHead.CutsRemaining);

            // T3 with brake prevents 100% shatter and completes safely with 0% shatter risk
            var diamondHead = new TestinaHead(TestinaType.Diamond);
            var brakedT3 = new LensCutterSession(diamondHead, new ScriptedRandomProvider(0));
            brakedT3.LoadMaterials("frame_acetate_square", 3, "lens_photochromic", 3);
            Assert.IsTrue(brakedT3.StartCut().IsSuccess);
            for (int step = 0; step < 30 && brakedT3.IsCutting; step++)
            {
                bool shouldBrake = brakedT3.CuttingStress >= 60f;
                brakedT3.Tick(0.5f, isBraking: shouldBrake);
            }
            Assert.IsTrue(brakedT3.IsCutComplete);
            Assert.IsFalse(brakedT3.IsShattered, "Braked T3 keeping stress <= 75% must complete with 0% shatter risk.");
            Assert.AreEqual(9, diamondHead.CutsRemaining);

            // Critical worn head (<20%): 0.6x progress speed, stress rate unchanged, and 75% shatter when 0 uses
            var exhaustedHead = new TestinaHead(TestinaType.Steel, 0);
            var zeroUsesT1 = new LensCutterSession(exhaustedHead, new ScriptedRandomProvider(74));
            zeroUsesT1.LoadMaterials("frame_plastic_square", 1, "lens_clear", 1);
            Assert.IsTrue(zeroUsesT1.StartCut().IsSuccess);
            zeroUsesT1.Tick(4.0f, isBraking: false); // Only 0.6 progress because SpeedMultiplier == 0.6f
            Assert.IsTrue(zeroUsesT1.IsCutting);
            Assert.AreEqual(0.6f, zeroUsesT1.CutProgress, 0.001f);
            zeroUsesT1.Tick(3.0f, isBraking: false); // Completes and rolls 74 < 75 -> shatter, durability stays clamped at 0
            Assert.IsTrue(zeroUsesT1.IsShattered);
            Assert.AreEqual(0, exhaustedHead.CutsRemaining);
        }

        [Test]
        public void Given_LensCutterShatter_When_SpareAvailableOrMissing_Then_RetriesOrCancelsToExitNeutralAndTracksAutoFeedClamp()
        {
            var head = new TestinaHead(TestinaType.Diamond);
            var session = new LensCutterSession(head, new ScriptedRandomProvider(0), hasAutoFeedClamp: false);
            Assert.AreEqual(5.0f, session.LoadUnloadDurationSeconds, 0.001f);
            session.SetAutoFeedClamp(true);
            Assert.AreEqual(1.0f, session.LoadUnloadDurationSeconds, 0.001f);

            var useCase = new ProcessLensCutProgressUseCase();
            session.LoadMaterials("frame_acetate_square", 3, "lens_photochromic", 3);
            Assert.IsTrue(useCase.StartCut(session).IsSuccess);
            useCase.Tick(session, 5.0f, isBraking: false); // 100% stress immediate shatter
            Assert.IsTrue(session.IsShattered);
            Assert.IsNull(session.InsertedLensId);
            Assert.AreEqual("frame_acetate_square", session.InsertedFrameId);

            // Spare lens in stock -> retry
            var retryRes = useCase.ResolveShatter(session, hasSpareLensInStock: true);
            Assert.IsTrue(retryRes.IsSuccess);
            Assert.IsTrue(retryRes.Value.RetriedWithSpareLens);
            Assert.IsFalse(session.IsShattered);
            Assert.AreEqual("lens_photochromic", session.InsertedLensId);
            Assert.AreEqual("frame_acetate_square", session.InsertedFrameId);

            // Shatter again, no spare lens -> cancel to stock + customer ExitNeutralState (0 XP)
            Assert.IsTrue(useCase.StartCut(session).IsSuccess);
            useCase.Tick(session, 5.0f, isBraking: false);
            Assert.IsTrue(session.IsShattered);

            var customer = new Customer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_acetate_square", "lens_photochromic"));
            customer.TransitionTo(CustomerStateId.WaitingForGlasses);

            var cancelRes = useCase.ResolveShatter(session, hasSpareLensInStock: false, customer: customer);
            Assert.IsTrue(cancelRes.IsSuccess);
            Assert.IsTrue(cancelRes.Value.CancelledToStock);
            Assert.AreEqual("frame_acetate_square", cancelRes.Value.ReturnedFrameId);
            Assert.IsTrue(session.IsCancelledToStock);
            Assert.IsNull(session.InsertedFrameId);
            Assert.AreEqual(CustomerStateId.ExitNeutral, customer.CurrentState);
        }

        [Test]
        public void Given_ShopProgressionCutterRack_When_Swapped_Then_PreservesUsableHeadAndDiscardsExhaustedHead()
        {
            var progression = new ShopProgressionState();
            Assert.AreEqual(TestinaType.Steel, progression.InstalledCutterHead.Type);

            for (int i = 0; i < ShopProgressionState.MAX_CUTTER_HEAD_RACK_SLOTS; i++)
            {
                Assert.IsTrue(progression.TryAddSpareCutterHead(new TestinaHead(TestinaType.Carbide, 12 - i)));
            }
            Assert.IsFalse(progression.TryAddSpareCutterHead(new TestinaHead(TestinaType.Diamond)), "6-slot magnetic rack must reject a 7th spare head.");

            // Swap usable installed Steel head into rack slot 0
            var swap1 = progression.SwapInstalledCutterHeadWithRackSlot(0);
            Assert.IsTrue(swap1.IsSuccess);
            Assert.AreEqual(TestinaType.Carbide, progression.InstalledCutterHead.Type);
            Assert.AreEqual(12, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(ShopProgressionState.MAX_CUTTER_HEAD_RACK_SLOTS, progression.SpareCutterHeads.Count);
            Assert.AreEqual(TestinaType.Steel, progression.SpareCutterHeads[0].Type);

            // Exhaust installed head and swap again -> exhausted head must be discarded from rack
            for (int i = 0; i < 12; i++)
            {
                progression.InstalledCutterHead.ConsumeCut();
            }
            Assert.IsTrue(progression.InstalledCutterHead.IsExhausted);

            var swap2 = progression.SwapInstalledCutterHeadWithRackSlot(1);
            Assert.IsTrue(swap2.IsSuccess);
            Assert.AreEqual(11, progression.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(ShopProgressionState.MAX_CUTTER_HEAD_RACK_SLOTS - 1, progression.SpareCutterHeads.Count);
        }

        [Test]
        public void Given_RepairBench_When_1stMissesAnd2ndSucceeds_Then_SucceedsWithBaseFeeNoBullseyeBonus()
        {
            // Loose Screw: 1st attempt misses (0.95 over-torque > 0.85), 2nd attempt hits green non-bullseye (0.65)
            var screwSession = new RepairBenchSession(RepairTaskType.LooseScrew, hasRepairBenchT2: false);
            var strike1 = screwSession.AttemptLooseScrew(0.95f);
            Assert.IsFalse(strike1.IsSuccess);
            Assert.IsTrue(screwSession.IsActive, "Two-Strike Tolerance must keep session active after 1st miss.");
            Assert.AreEqual(1, screwSession.AttemptsRemaining);
            Assert.AreEqual(0, strike1.XPDelta);

            var strike2Success = screwSession.AttemptLooseScrew(0.65f);
            Assert.IsTrue(strike2Success.IsSuccess);
            Assert.IsFalse(screwSession.IsActive);
            Assert.IsFalse(screwSession.IsPerfectRepair, "2nd-attempt success must not grant 1st-attempt bullseye bonus.");
            Assert.AreEqual(20.00m, screwSession.BaseFeeEarned);
            Assert.AreEqual(0m, screwSession.PerfectTipEarned);
            Assert.AreEqual(5, screwSession.XpDelta);

            // Bent Frame: 2 passes per attempt, 2nd pass 15% faster
            var bentSession = new RepairBenchSession(RepairTaskType.BentFrame, hasRepairBenchT2: false);
            Assert.AreEqual(1.0f, bentSession.CurrentPassSpeedMultiplier, 0.001f);
            var pass1 = bentSession.AttemptBentFrame(1.5f); // Inside ±3° bullseye
            Assert.IsTrue(pass1.IsSuccess);
            Assert.IsTrue(bentSession.IsActive, "Pass 1 hit must advance to Pass 2 within the same attempt.");
            Assert.AreEqual(2, bentSession.CurrentBentFramePass);
            Assert.AreEqual(1.15f, bentSession.CurrentPassSpeedMultiplier, 0.001f, "2nd pass must be 15% faster.");
            Assert.AreEqual(0, bentSession.AttemptsUsed);

            var pass2 = bentSession.AttemptBentFrame(-2.0f); // Both passes bullseye on 1st attempt!
            Assert.IsTrue(pass2.IsSuccess);
            Assert.IsFalse(bentSession.IsActive);
            Assert.IsTrue(bentSession.IsPerfectRepair);
            Assert.AreEqual(25.00m, bentSession.BaseFeeEarned);
            Assert.AreEqual(6.25m, bentSession.PerfectTipEarned); // 25% of $25
            Assert.AreEqual(10, bentSession.XpDelta); // +5 base +5 Perfect

            // Broken Arm: 6 arms (2 sides x 3 colors), $35, +8 XP (+5 Perfect)
            var armSession = new RepairBenchSession(
                RepairTaskType.BrokenArm,
                hasRepairBenchT2: false,
                requiredArmSide: TempleArmSide.Right,
                requiredArmColor: TempleArmColor.Tortoise);
            var armMiss = armSession.AttemptBrokenArm(TempleArmSide.Left, TempleArmColor.Tortoise);
            Assert.IsFalse(armMiss.IsSuccess);
            Assert.IsTrue(armSession.IsActive);
            var armHit = armSession.AttemptBrokenArm(TempleArmSide.Right, TempleArmColor.Tortoise);
            Assert.IsTrue(armHit.IsSuccess);
            Assert.IsFalse(armSession.IsPerfectRepair);
            Assert.AreEqual(35.00m, armSession.BaseFeeEarned);
            Assert.AreEqual(8, armSession.XpDelta);
        }

        [Test]
        public void Given_RepairBenchT2_When_1stAttemptBullseye_Then_Adds10SurchargeExcludedFrom25PercentTip()
        {
            // Verify T2 +30% wider target zones
            var t2Screw = new RepairBenchSession(RepairTaskType.LooseScrew, hasRepairBenchT2: true);
            Assert.AreEqual(0.325f, t2Screw.LooseScrewGreenWidth, 0.0001f);
            Assert.AreEqual(0.130f, t2Screw.LooseScrewBullseyeWidth, 0.0001f);

            var t2Bent = new RepairBenchSession(RepairTaskType.BentFrame, hasRepairBenchT2: true);
            Assert.AreEqual(10.4f, t2Bent.BentFrameGreenHalfAngle, 0.001f);
            Assert.AreEqual(3.9f, t2Bent.BentFrameBullseyeHalfAngle, 0.001f);

            // 1st-attempt bullseye on Loose Screw T2: Base $20 + 25% tip ($5) + $10 Ultrasonic = $35 total (NOT $37.50)
            var outcome = t2Screw.AttemptLooseScrew(0.75f);
            Assert.IsTrue(outcome.IsSuccess);
            Assert.IsTrue(t2Screw.IsPerfectRepair);
            Assert.AreEqual(20.00m, t2Screw.BaseFeeEarned);
            Assert.AreEqual(5.00m, t2Screw.PerfectTipEarned, "25% tip must apply only to $20 base fee, excluding $10 Ultrasonic surcharge.");
            Assert.AreEqual(10.00m, t2Screw.UltrasonicSurchargeEarned);
            Assert.AreEqual(30.00m, t2Screw.TotalCheckoutSubtotal);
            Assert.AreEqual(35.00m, t2Screw.TotalCheckoutWithTip);
            Assert.AreEqual(10, t2Screw.XpDelta);

            // Finalize at Cash Register and verify Core Service Revenue excludes both tip and $10 Ultrasonic surcharge
            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(0);
            var walletRepo = new InMemoryWalletRepo(wallet);
            var repRepo = new InMemoryReputationRepo(rep);
            var customerRepo = new InMemoryCustomerRepo();
            var dayCycleRepo = new InMemoryDayCycleRepo(new DayCycleAggregate(1));

            var customer = new Customer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, repairTaskIndex: 0));
            customerRepo.AddCustomer(customer);

            var register = CashRegisterSession.CreateForRepairCheckout(
                t2Screw,
                ImpulseOverrideMode.Disabled,
                ForcedPaymentMethod.CardPos,
                Array.Empty<ProductItem>(),
                new DefaultRandomProvider(11));

            var saleUseCase = new ProcessSaleTransactionUseCase(walletRepo, repRepo, eventBus: null, dayCycleRepository: dayCycleRepo);
            var checkoutUseCase = new FinalizeCashRegisterCheckoutUseCase(saleUseCase, customerRepo, dayCycleRepository: dayCycleRepo);

            var checkoutResult = checkoutUseCase.Execute(register, customer.Id, hasActiveGraffiti: false, currentPhase: DayPhase.Night);
            Assert.IsTrue(checkoutResult.IsSuccess);
            Assert.AreEqual(35.00m, checkoutResult.Value.TotalCollected);
            Assert.AreEqual(20.00m, checkoutResult.Value.CoreServiceRevenue);
            Assert.AreEqual(15.00m, checkoutResult.Value.AncillaryRevenue);
            Assert.AreEqual(20.00m, EconomicBalanceModel.CalculateCoreServiceRevenue(wallet.History),
                "Ultrasonic $10 surcharge and $5 tip must be excluded from R_target Core Service Revenue.");
            Assert.AreEqual(10, rep.CurrentXP);
            Assert.AreEqual(CustomerStateId.ExitSatisfied, customer.CurrentState);
        }

        [Test]
        public void Given_RepairBench_When_SecondAttemptMisses_Then_FailsWithZeroFeeMinus5XpAndExitAngry()
        {
            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(100);
            var walletRepo = new InMemoryWalletRepo(wallet);
            var repRepo = new InMemoryReputationRepo(rep);
            var customerRepo = new InMemoryCustomerRepo();

            var customer = new Customer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, repairTaskIndex: 0));
            customer.TransitionTo(CustomerStateId.WaitingForRepair);
            customerRepo.AddCustomer(customer);

            var session = new RepairBenchSession(RepairTaskType.LooseScrew, hasRepairBenchT2: false);
            var useCase = new ExecuteRepairMinigameUseCase(walletRepo, repRepo, eventBus: null);

            var firstMiss = useCase.Execute(session, 0.20f, customer, routeToCheckout: true, currentPhase: DayPhase.Open);
            Assert.IsTrue(firstMiss.IsSuccess);
            Assert.IsFalse(firstMiss.Value.IsSuccess);
            Assert.IsTrue(session.IsActive);
            Assert.AreEqual(100, rep.CurrentXP, "1st strike must not deduct XP.");
            Assert.AreEqual(CustomerStateId.WaitingForRepair, customer.CurrentState);

            var secondMiss = useCase.Execute(session, 0.95f, customer, routeToCheckout: true, currentPhase: DayPhase.Open);
            Assert.IsTrue(secondMiss.IsSuccess);
            Assert.IsFalse(secondMiss.Value.IsSuccess);
            Assert.IsTrue(session.IsFailed);
            Assert.AreEqual(0m, secondMiss.Value.FeeEarned);
            Assert.AreEqual(-5, secondMiss.Value.XPDelta);
            Assert.AreEqual(95, rep.CurrentXP);
            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(CustomerStateId.ExitAngry, customer.CurrentState);
        }

        [Test]
        public void Given_ExecuteRepairMinigameUseCase_When_1stMissThen2ndSuccessWithRouteToCheckout_Then_PlaysRepairSlipAndCompleteWithoutDirectPayout()
        {
            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(100);
            var walletRepo = new InMemoryWalletRepo(wallet);
            var repRepo = new InMemoryReputationRepo(rep);
            var audioSpy = new RecordingAudioPort();

            var customer = new Customer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, repairTaskIndex: 0));
            customer.TransitionTo(CustomerStateId.AtFrontDesk);
            customer.TransitionTo(CustomerStateId.WaitingForRepair);

            var session = new RepairBenchSession(RepairTaskType.LooseScrew, hasRepairBenchT2: false);
            var useCase = new ExecuteRepairMinigameUseCase(walletRepo, repRepo, eventBus: null, audioPort: audioSpy);

            // 1st strike miss -> plays RepairSlip, keeps session active, no XP/wallet change
            var strike1 = useCase.Execute(session, 0.95f, customer, routeToCheckout: true, currentPhase: DayPhase.Open);
            Assert.IsTrue(strike1.IsSuccess);
            Assert.IsFalse(strike1.Value.IsSuccess);
            Assert.IsTrue(session.IsActive);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairSlip);
            Assert.AreEqual(100, rep.CurrentXP);
            Assert.AreEqual(250.00m, wallet.Balance);

            // 2nd attempt success -> plays RepairComplete, attaches ticket, transitions customer to AtCheckoutRegister, zero direct payout
            var hit2 = useCase.Execute(session, 0.72f, customer, routeToCheckout: true, currentPhase: DayPhase.Open);
            Assert.IsTrue(hit2.IsSuccess);
            Assert.IsTrue(hit2.Value.IsSuccess);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.RepairComplete);
            Assert.AreEqual(CustomerStateId.AtCheckoutRegister, customer.CurrentState);
            Assert.IsNotNull(customer.CompletedRepair);
            Assert.AreEqual(20.00m, customer.CompletedRepair.BaseFee);
            Assert.AreEqual(0m, customer.CompletedRepair.PerfectTip);
            Assert.AreEqual(250.00m, wallet.Balance, "Repair bench must not credit wallet directly when routed to checkout.");
            Assert.AreEqual(100, rep.CurrentXP, "Repair bench must not award XP directly when routed to checkout.");

            // Null customer with routeToCheckout=true must still NOT leak direct bench payout
            var headlessSession = new RepairBenchSession(RepairTaskType.BrokenArm, hasRepairBenchT2: true);
            var headlessRes = useCase.ExecuteBrokenArm(
                headlessSession,
                headlessSession.RequiredArmSide,
                headlessSession.RequiredArmColor,
                customer: null,
                routeToCheckout: true,
                currentPhase: DayPhase.Open);
            Assert.IsTrue(headlessRes.IsSuccess);
            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(100, rep.CurrentXP);
        }

        [Test]
        public void Given_CashRegister_When_CashOfferRolled_Then_OfferExceedsTotalAndAssemblesExactChange()
        {
            // Step rolls: <50 -> $10, <75 -> $20, <90 -> $50, >=90 -> $100
            Assert.AreEqual(10.00m, CashRegisterSession.RollCashOfferStep(new ScriptedRandomProvider(49)));
            Assert.AreEqual(20.00m, CashRegisterSession.RollCashOfferStep(new ScriptedRandomProvider(50)));
            Assert.AreEqual(50.00m, CashRegisterSession.RollCashOfferStep(new ScriptedRandomProvider(89)));
            Assert.AreEqual(100.00m, CashRegisterSession.RollCashOfferStep(new ScriptedRandomProvider(90)));

            // Exact multiple of $100 yields $200 offer and $100 change due
            Assert.AreEqual(200.00m, CashRegisterSession.CalculateCashOffer(100.00m, 100.00m));

            // Tricky cents (30c, 40c, 80c, 90c) must assemble cleanly without naive greedy 25c trap
            Assert.IsTrue(CashRegisterSession.TryAssembleExactChange(0.30m, out var c30));
            Assert.AreEqual(0.30m, c30.Sum());
            Assert.IsTrue(CashRegisterSession.TryAssembleExactChange(0.80m, out var c80));
            Assert.AreEqual(0.80m, c80.Sum());
            Assert.IsFalse(CashRegisterSession.TryAssembleExactChange(0.05m, out _), "$0.05 requires a nickel and must be rejected.");
            Assert.IsFalse(CashRegisterSession.TryAssembleExactChange(0.15m, out _), "$0.15 requires a nickel and must be rejected.");

            // Session cash offer roll + manual tactile assembly + remove-last
            var cashSession = new CashRegisterSession(67.50m, 0m, PaymentChannel.Cash, randomProvider: new ScriptedRandomProvider(70)); // $20 step -> $80
            Assert.AreEqual(80.00m, cashSession.CashTenderedByCustomer);
            Assert.Greater(cashSession.CashTenderedByCustomer, cashSession.TotalDue);
            Assert.AreEqual(12.50m, cashSession.ChangeDue);

            cashSession.OpenCashDrawer();
            cashSession.AddChange(10.00m);
            cashSession.AddChange(5.00m); // Wrong bill
            Assert.IsTrue(cashSession.TryRemoveLastChange(out decimal removed));
            Assert.AreEqual(5.00m, removed);
            cashSession.AddChange(20.00m);
            cashSession.RemoveChange(20.00m);
            cashSession.AddChange(1.00m);
            cashSession.AddChange(1.00m);
            cashSession.AddChange(0.50m);
            Assert.IsTrue(cashSession.CanPrintReceipt);
            Assert.IsTrue(cashSession.PrintReceipt().IsSuccess);
        }

        [Test]
        public void Given_CashRegister_When_ImpulseRolledAndCheckoutFinalized_Then_Applies45_65_0ChancesSmartRegisterAndCoreVsAncillarySplit()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var impulseSlots = new List<ProductItem>
            {
                catalog.TryGetItem("acc_microfiber", out var cloth) ? cloth : null,
                catalog.TryGetItem("acc_spray", out var spray) ? spray : null
            };

            // 0% on Accepted Markup or empty rack
            Assert.IsFalse(CashRegisterSession.TryRollImpulsePurchase(
                false, true, isAcceptedMarkup: true, ImpulseOverrideMode.Normal, impulseSlots, new ScriptedRandomProvider(0), out _));
            Assert.IsFalse(CashRegisterSession.TryRollImpulsePurchase(
                false, true, isAcceptedMarkup: false, ImpulseOverrideMode.Normal, Array.Empty<ProductItem>(), new ScriptedRandomProvider(0), out _));

            // 45% base vs 65% Perfect Fit optical
            Assert.IsFalse(CashRegisterSession.TryRollImpulsePurchase(
                false, false, false, ImpulseOverrideMode.Normal, impulseSlots, new ScriptedRandomProvider(45), out _));
            Assert.IsTrue(CashRegisterSession.TryRollImpulsePurchase(
                false, false, false, ImpulseOverrideMode.Normal, impulseSlots, new ScriptedRandomProvider(44, 1), out var basePicked));
            Assert.AreEqual("acc_spray", basePicked.Id);

            Assert.IsTrue(CashRegisterSession.TryRollImpulsePurchase(
                false, true, false, ImpulseOverrideMode.Normal, impulseSlots, new ScriptedRandomProvider(64, 0), out var perfectPicked));
            Assert.AreEqual("acc_microfiber", perfectPicked.Id);
            Assert.IsFalse(CashRegisterSession.TryRollImpulsePurchase(
                false, true, false, ImpulseOverrideMode.Normal, impulseSlots, new ScriptedRandomProvider(65), out _));

            // Full optical checkout with Perfect Fit + Fair Price + Impulse ($8) + Smart Register + Graffiti (-5 XP)
            // Frame $45 + Lens $30 = $75 Core, +50% Tip = $37.50, +$8 Impulse -> TotalDue = $120.50
            // Cash offer with $50 step (roll 80): (floor(120.50/50)+1)*50 = $150.00 -> ChangeDue = $29.50
            var rng = new ScriptedRandomProvider(0, 0, 50, 80); // Impulse roll 0 (<65), slot 0 ($8 cloth), POS roll 50 (>=30 -> Cash), Step roll 80 ($50 step)
            var register = CashRegisterSession.CreateForOpticalCheckout(
                configuredFrameAndLensPrice: 75.00m,
                suggestedFrameAndLensPrice: 75.00m,
                wholesaleFrameAndLensCost: 25.00m,
                isSloppyFit: false,
                isPerfectFit: true,
                isTipEligible: true,
                isAcceptedMarkup: false,
                impulseOverride: ImpulseOverrideMode.Normal,
                forcedPayment: ForcedPaymentMethod.None,
                stockedImpulseSlots: impulseSlots,
                randomProvider: rng,
                hasSmartRegister: true);

            Assert.AreEqual(PaymentChannel.Cash, register.Channel);
            Assert.AreEqual(75.00m, register.CoreServiceAmount);
            Assert.AreEqual(8.00m, register.ImpulseAmount);
            Assert.AreEqual(37.50m, register.TipAmount);
            Assert.AreEqual(120.50m, register.TotalDue);
            Assert.AreEqual(150.00m, register.CashTenderedByCustomer);
            Assert.AreEqual(29.50m, register.ChangeDue);

            // Smart Register one-click exact change
            Assert.IsTrue(register.ApplySmartRegisterExactChange().IsSuccess);
            Assert.AreEqual(29.50m, register.AssembledChange);
            Assert.IsTrue(register.CanPrintReceipt);

            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(290);
            var walletRepo = new InMemoryWalletRepo(wallet);
            var repRepo = new InMemoryReputationRepo(rep);
            var customerRepo = new InMemoryCustomerRepo();
            var dayCycleRepo = new InMemoryDayCycleRepo(new DayCycleAggregate(1));
            dayCycleRepo.GetDayCycle().TransitionToOpen();

            var customer = new Customer(
                Guid.NewGuid(),
                CustomerArchetype.Standard,
                new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear"));
            customer.EvaluatePriceAtDesk(45.00m, 30.00m);
            customer.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: true));
            customer.TransitionTo(CustomerStateId.AtCheckoutRegister);
            customerRepo.AddCustomer(customer);

            var saleUseCase = new ProcessSaleTransactionUseCase(walletRepo, repRepo, eventBus: null, dayCycleRepository: dayCycleRepo);
            var checkoutUseCase = new FinalizeCashRegisterCheckoutUseCase(saleUseCase, customerRepo, dayCycleRepository: dayCycleRepo);

            var checkoutResult = checkoutUseCase.Execute(register, customer.Id, hasActiveGraffiti: true);
            Assert.IsTrue(checkoutResult.IsSuccess);
            Assert.AreEqual(120.50m, checkoutResult.Value.TotalCollected);
            Assert.AreEqual(75.00m, checkoutResult.Value.CoreServiceRevenue);
            Assert.AreEqual(45.50m, checkoutResult.Value.AncillaryRevenue);
            Assert.AreEqual(75.00m, EconomicBalanceModel.CalculateCoreServiceRevenue(wallet.History),
                "Only Core Service Revenue ($75) must count toward R_target.");
            // XP: +10 sale + 15 Perfect Fit - 5 Graffiti = +20 -> 310 XP; Open phase defers Lv2 until Night
            Assert.AreEqual(310, rep.CurrentXP);
            Assert.AreEqual(1, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);
            Assert.AreEqual(CustomerStateId.ExitSatisfied, customer.CurrentState);
        }

        [Test]
        public void Given_CashRegisterPosAndSuperDeals_When_TickedAndFinalized_Then_CompletesIn2SecondsDeductsImpulseAndDismissesPromoterAfter3SuperDeals()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var impulseSlots = new List<ProductItem>
            {
                catalog.TryGetItem("acc_spray", out var spray) ? spray : null
            };
            var inventory = new StubImpulseInventoryService();
            inventory.SetImpulseQty("acc_spray", 3);

            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(0);
            var walletRepo = new InMemoryWalletRepo(wallet);
            var repRepo = new InMemoryReputationRepo(rep);
            var customerRepo = new InMemoryCustomerRepo();
            var dayCycleRepo = new InMemoryDayCycleRepo(new DayCycleAggregate(2));
            dayCycleRepo.GetDayCycle().TransitionToOpen();

            var rival = new RivalShop();
            rival.Attacks.DeployPromoter();
            Assert.IsTrue(rival.Attacks.HasSidewalkPromoter);
            var rivalRepo = new InMemoryRivalRepo(rival);
            var audioSpy = new RecordingAudioPort();
            var dismissBouncerUseCase = new DismissBouncerUseCase(rivalRepo, walletRepo, eventBus: null, audioPort: audioSpy);
            var saleUseCase = new ProcessSaleTransactionUseCase(walletRepo, repRepo, eventBus: null, audioPort: audioSpy, dayCycleRepository: dayCycleRepo);
            var checkoutUseCase = new FinalizeCashRegisterCheckoutUseCase(
                saleUseCase,
                customerRepo,
                audioSpy,
                eventBus: null,
                dayCycleRepo,
                inventory,
                dismissBouncerUseCase);

            for (int i = 0; i < 3; i++)
            {
                var customer = new Customer(
                    Guid.NewGuid(),
                    CustomerArchetype.Standard,
                    new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear"));
                customer.EvaluatePriceAtDesk(40.00m, 27.00m); // $67 <= 0.90 * $75 ($67.50) -> SuperDeal
                Assert.AreEqual(PriceSensitivityCategory.SuperDeal, customer.EvaluatedPriceSensitivity);
                customer.CompleteEyeExam(new Prescription(-1.00f, -1.00f, isMeasured: true, isPerfectFit: false, isSloppyFit: false));
                customer.TransitionTo(CustomerStateId.AtCheckoutRegister);
                customerRepo.AddCustomer(customer);

                var register = CashRegisterSession.CreateForOpticalCheckout(
                    configuredFrameAndLensPrice: 67.00m,
                    suggestedFrameAndLensPrice: 75.00m,
                    wholesaleFrameAndLensCost: 25.00m,
                    isSloppyFit: false,
                    isPerfectFit: false,
                    isTipEligible: true,
                    isAcceptedMarkup: false,
                    impulseOverride: ImpulseOverrideMode.GuaranteedIfInStock,
                    forcedPayment: ForcedPaymentMethod.CardPos,
                    stockedImpulseSlots: impulseSlots,
                    randomProvider: new ScriptedRandomProvider(0),
                    hasSmartRegister: false,
                    isSuperDeal: true);

                Assert.AreEqual(PaymentChannel.ContactlessPOS, register.Channel);
                Assert.IsTrue(register.StartPosApproval().IsSuccess);
                Assert.IsFalse(register.CanPrintReceipt, "POS cannot complete while 2s approval is in flight.");
                Assert.IsFalse(register.TickPosApproval(1.0f));
                Assert.IsTrue(register.TickPosApproval(1.0f), "POS must complete at 2.0s.");
                Assert.IsTrue(register.IsPosApproved);
                Assert.IsTrue(register.CanPrintReceipt);

                var res = checkoutUseCase.Execute(register, customer.Id, hasActiveGraffiti: false);
                Assert.IsTrue(res.IsSuccess);
                Assert.AreEqual(3 - (i + 1), inventory.GetImpulseRackQuantity("acc_spray"));

                if (i < 2)
                    Assert.IsTrue(rival.Attacks.HasSidewalkPromoter, "Promoter stays active until 3rd Super Deal checkout.");
                else
                    Assert.IsFalse(rival.Attacks.HasSidewalkPromoter, "3rd Super Deal checkout must dismiss Sidewalk Promoter.");
            }

            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.BouncerLeave);
        }
    }
}
