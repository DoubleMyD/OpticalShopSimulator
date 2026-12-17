using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Tests.Persistence
{
    public class MockStoragePort : ISaveStoragePort
    {
        private readonly Dictionary<string, string> _primary = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _backup = new Dictionary<string, string>();

        public void SaveAtomic(string slotKey, string payload)
        {
            if (_primary.TryGetValue(slotKey, out string existing))
            {
                _backup[slotKey] = existing;
            }
            _primary[slotKey] = payload;
        }

        public string Load(string slotKey)
        {
            if (!_primary.TryGetValue(slotKey, out string payload))
                throw new InvalidOperationException($"Missing primary save '{slotKey}'.");
            return payload;
        }

        public bool Exists(string slotKey) => _primary.ContainsKey(slotKey);

        public bool BackupExists(string slotKey) => _backup.ContainsKey(slotKey);

        public string LoadBackup(string slotKey)
        {
            if (!_backup.TryGetValue(slotKey, out string payload))
                throw new InvalidOperationException($"Missing backup save '{slotKey}'.");
            return payload;
        }

        public void CorruptPrimary(string slotKey, string corruptPayload) => _primary[slotKey] = corruptPayload;

        public void Delete(string slotKey)
        {
            _primary.Remove(slotKey);
            _backup.Remove(slotKey);
        }

        public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots() => new List<SaveSlotMetadata>();
    }

    public class MockWorkbenchSafetyService : IWorkbenchSafetyService
    {
        private readonly ShopProgressionState _progression;

        public bool WasEjected { get; private set; }
        public bool WasBoxSweepInvoked { get; private set; }
        public List<string> CallOrder { get; } = new List<string>();

        public MockWorkbenchSafetyService(ShopProgressionState progression = null)
        {
            _progression = progression;
        }

        public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
        {
            WasEjected = true;
            CallOrder.Add(nameof(EjectActiveSlotsToShelves));
            _progression?.AddToBackroom("lens_clear", 1);
            _progression?.AddToBackroom("frame_plastic_square", 1);
            return new WorkbenchSafetyResetResult(clearedLenses: 1, clearedFrames: 1);
        }

        public WorkbenchSafetyResetResult SweepBedtimeFloorBoxes()
        {
            WasBoxSweepInvoked = true;
            CallOrder.Add(nameof(SweepBedtimeFloorBoxes));
            _progression?.AddToBackroom("acc_microfiber", 3);
            return new WorkbenchSafetyResetResult(0, 0, sweptBoxCount: 1, sweptBoxUnits: 3);
        }
    }

    /// <summary>
    /// Pure C# deep-copy serializer for EditMode Application tests (real UnityEngine.JsonUtility
    /// serialization is verified separately in OpticalShop.Adapters.Tests.PersistenceAdapterTests).
    /// </summary>
    public class DeepCloneTestSerializer : IJsonSerializerPort
    {
        private int _counter;
        private readonly Dictionary<string, GameStateSaveData> _snapshots = new Dictionary<string, GameStateSaveData>();

        public string Serialize<T>(T obj)
        {
            if (obj is GameStateSaveData data)
            {
                _counter++;
                string token = $"SNAPSHOT_V{data.SchemaVersion}_{_counter}";
                _snapshots[token] = CloneSaveData(data);
                return token;
            }
            return "{\"SchemaVersion\":1}";
        }

        public T Deserialize<T>(string json)
        {
            if (typeof(T) == typeof(GameStateSaveData) && json != null && _snapshots.TryGetValue(json, out var stored))
            {
                return (T)(object)CloneSaveData(stored);
            }

            if (json == "{}")
            {
                return (T)(object)new GameStateSaveData { SchemaVersion = 0 };
            }

            throw new FormatException("Corrupt or unrecognized JSON payload.");
        }

        private static GameStateSaveData CloneSaveData(GameStateSaveData src)
        {
            var copy = new GameStateSaveData
            {
                SchemaVersion = src.SchemaVersion,
                SaveSlotKey = src.SaveSlotKey,
                SavedTimestampUtc = src.SavedTimestampUtc,
                BuyoutComplete = src.BuyoutComplete,
                DayCycle = new DayCycleSaveData
                {
                    CurrentDay = src.DayCycle.CurrentDay,
                    CurrentPhase = src.DayCycle.CurrentPhase,
                    ElapsedTimeSeconds = src.DayCycle.ElapsedTimeSeconds,
                    OperationalTimerRemaining = src.DayCycle.OperationalTimerRemaining,
                    ClosingGraceTimerRemaining = src.DayCycle.ClosingGraceTimerRemaining,
                    IsGraceWindowActive = src.DayCycle.IsGraceWindowActive
                },
                Wallet = new WalletSaveData
                {
                    Balance = src.Wallet.Balance,
                    OutstandingCreditDebt = src.Wallet.OutstandingCreditDebt,
                    Transactions = new List<WalletTransactionSaveData>()
                },
                Reputation = new ReputationSaveData
                {
                    CurrentLevel = src.Reputation.CurrentLevel,
                    CurrentXP = src.Reputation.CurrentXP,
                    PendingLevel = src.Reputation.PendingLevel
                },
                Pricing = new PricingSaveData(),
                Progression = new ProgressionSaveData
                {
                    UnlockedUpgrades = new List<string>(src.Progression.UnlockedUpgrades),
                    SeatingExpansions = src.Progression.SeatingExpansions,
                    SkipGuidedPrompts = src.Progression.SkipGuidedPrompts
                },
                Inventory = new InventorySaveData(),
                CutterHeads = new CutterHeadsSaveData
                {
                    InstalledHead = new TestinaHeadSaveData
                    {
                        HeadType = src.CutterHeads.InstalledHead.HeadType,
                        UsesRemaining = src.CutterHeads.InstalledHead.UsesRemaining
                    }
                },
                RivalShop = new RivalShopSaveData
                {
                    Id = src.RivalShop.Id,
                    ShopName = src.RivalShop.ShopName,
                    Vitality = src.RivalShop.Vitality,
                    State = src.RivalShop.State,
                    LastIncomingAttackDay = src.RivalShop.LastIncomingAttackDay,
                    HasGraffiti = src.RivalShop.HasGraffiti,
                    ActiveGraffitiCount = src.RivalShop.ActiveGraffitiCount,
                    HasSidewalkPromoter = src.RivalShop.HasSidewalkPromoter,
                    SabotageCompleted = new List<string>(src.RivalShop.SabotageCompleted)
                },
                WorkbenchSafety = new WorkbenchSafetySaveData
                {
                    ClearedLensCount = src.WorkbenchSafety.ClearedLensCount,
                    ClearedFrameCount = src.WorkbenchSafety.ClearedFrameCount,
                    SweptBoxCount = src.WorkbenchSafety.SweptBoxCount,
                    SweptBoxItemUnits = src.WorkbenchSafety.SweptBoxItemUnits,
                    SafetyResetPerformed = src.WorkbenchSafety.SafetyResetPerformed
                }
            };

            foreach (var tx in src.Wallet.Transactions)
            {
                copy.Wallet.Transactions.Add(new WalletTransactionSaveData
                {
                    TransactionId = tx.TransactionId,
                    TimestampUtc = tx.TimestampUtc,
                    Amount = tx.Amount,
                    Type = tx.Type,
                    Description = tx.Description,
                    BalanceAfter = tx.BalanceAfter
                });
            }

            foreach (var p in src.Pricing.CustomPrices)
            {
                copy.Pricing.CustomPrices.Add(new ProductPriceSaveData
                {
                    ProductId = p.ProductId,
                    RetailPrice = p.RetailPrice
                });
            }

            foreach (var f in src.Progression.Day1TutorialFlags)
                copy.Progression.Day1TutorialFlags.Add(new KeyBoolEntryDto { Key = f.Key, Value = f.Value });

            foreach (var s in src.Inventory.ShelfSlots)
                copy.Inventory.ShelfSlots.Add(new ShelfSlotSaveData { ShelfId = s.ShelfId, SlotIndex = s.SlotIndex, ItemId = s.ItemId, Quantity = s.Quantity });

            foreach (var b in src.Inventory.BackroomCounts)
                copy.Inventory.BackroomCounts.Add(new KeyIntEntryDto { Key = b.Key, Value = b.Value });

            foreach (var imp in src.Inventory.ImpulseRackSlots)
                copy.Inventory.ImpulseRackSlots.Add(new ImpulseRackSlotSaveData { SlotIndex = imp.SlotIndex, ItemId = imp.ItemId, Quantity = imp.Quantity });

            foreach (var o in src.Inventory.PendingOrders)
                copy.Inventory.PendingOrders.Add(new KeyIntEntryDto { Key = o.Key, Value = o.Value });

            foreach (var sp in src.CutterHeads.SpareHeads)
                copy.CutterHeads.SpareHeads.Add(new TestinaHeadSaveData { HeadType = sp.HeadType, UsesRemaining = sp.UsesRemaining });

            foreach (var r in src.FinancialReportHistory)
            {
                copy.FinancialReportHistory.Add(new FinancialReportSaveData
                {
                    Day = r.Day,
                    CoreServiceRevenue = r.CoreServiceRevenue,
                    AncillaryRevenue = r.AncillaryRevenue,
                    TargetGrossRevenue = r.TargetGrossRevenue,
                    StockProcurementExpenses = r.StockProcurementExpenses,
                    UpgradeAndFixtureExpenses = r.UpgradeAndFixtureExpenses,
                    SabotageAndFineExpenses = r.SabotageAndFineExpenses,
                    NetProfit = r.NetProfit,
                    CompletedSalesCount = r.CompletedSalesCount,
                    CompletedRepairsCount = r.CompletedRepairsCount,
                    XpEarned = r.XpEarned,
                    EndingBalance = r.EndingBalance,
                    EndingCreditDebt = r.EndingCreditDebt
                });
            }

            foreach (var fur in src.PlacedFurnitureLayout)
            {
                copy.PlacedFurnitureLayout.Add(new PlacedFurnitureSaveData
                {
                    InstanceId = fur.InstanceId,
                    FurnitureId = fur.FurnitureId,
                    GridX = fur.GridX,
                    GridZ = fur.GridZ,
                    RotationDegrees = fur.RotationDegrees,
                    PosX = fur.PosX,
                    PosY = fur.PosY,
                    PosZ = fur.PosZ
                });
            }

            return copy;
        }
    }

    public class PersistenceAndSafetyTests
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
        public void Given_ActiveWorkbenchAndFloorBoxes_When_SaveGameExecuted_Then_InvokesSafetyEjectionAndBedtimeBoxSweepBeforeSnapshot()
        {
            var progression = new ShopProgressionState();
            var safetyService = new MockWorkbenchSafetyService(progression);
            var storage = new MockStoragePort();
            var serializer = new DeepCloneTestSerializer();

            var dayCycleRepo = new TestDayCycleRepo(new DayCycleAggregate(2));
            var walletRepo = new TestWalletRepo(new Wallet(250m));
            var repRepo = new TestRepRepo(new ReputationEngine(0));
            var pricingRepo = new TestPricingRepo(new PricingMatrix());
            var rivalRepo = new TestRivalRepo(new RivalShop());
            var progressionRepo = new TestProgressionRepo(progression);

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo, walletRepo, repRepo, pricingRepo, rivalRepo,
                safetyService, storage, serializer, null, progressionRepo
            );

            var res = saveUseCase.Execute("save_slot_01");

            Assert.IsTrue(res.IsSuccess, "SaveGameUseCase should succeed.");
            Assert.IsTrue(safetyService.WasEjected, "Workbench Safety Service ejection must be invoked on save.");
            Assert.IsTrue(safetyService.WasBoxSweepInvoked, "Bedtime box sweep must be invoked on save.");
            Assert.IsTrue(storage.Exists("save_slot_01"), "Save slot must exist in storage.");

            // Safety-swept items must have landed in progression snapshot before serialization
            var loadedProgression = new ShopProgressionState();
            var loadUseCase = new LoadGameUseCase(
                new TestDayCycleRepo(new DayCycleAggregate(1)),
                new TestWalletRepo(new Wallet()),
                new TestRepRepo(new ReputationEngine()),
                new TestPricingRepo(new PricingMatrix()),
                new TestRivalRepo(new RivalShop()),
                storage, serializer, null,
                new TestProgressionRepo(loadedProgression)
            );

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess);
            Assert.AreEqual(1, loadedProgression.BackroomCounts["lens_clear"]);
            Assert.AreEqual(1, loadedProgression.BackroomCounts["frame_plastic_square"]);
            Assert.AreEqual(3, loadedProgression.BackroomCounts["acc_microfiber"]);
        }

        [Test]
        public void Given_FullSchemaV1GameState_When_SavedAndLoaded_Then_RestoresWalletDebtReputationPricingRivalProgressionAndExcludesTransientSabotage()
        {
            var storage = new MockStoragePort();
            var serializer = new DeepCloneTestSerializer();

            var dayCycle = new DayCycleAggregate(4);
            dayCycle.TransitionToOpen();
            dayCycle.Tick(120f, 1);

            var wallet = new Wallet(345.50m, 48.00m);
            wallet.Credit(45.00m, TransactionType.SaleFrame, "Plastic frame sale");

            var reputation = new ReputationEngine(850); // Lv 3
            reputation.AddXP(800, "Open phase XP crossing Lv 4", DayPhase.Open); // CurrentLevel 3, PendingLevel 4

            var pricing = new PricingMatrix();
            pricing.SetPrice("frame_plastic_square", 41m);

            var rival = new RivalShop(
                initialVitality: 40f,
                buyoutComplete: false,
                lastIncomingAttackDay: 3,
                completedSabotages: new[] { SabotageType.SprayPaintFacade });
            rival.Attacks.ApplyGraffiti(3);
            rival.AuthorizeSabotageTonight(SabotageType.BlockEntrance, currentRepLevel: 3);
            Assert.IsTrue(rival.IsSabotageAuthorizedTonight(SabotageType.BlockEntrance));

            var progression = new ShopProgressionState();
            progression.UnlockUpgrade("upgrade_cutter_carbide");
            progression.UnlockUpgrade("upgrade_auto_phoropter");
            progression.SetSeatingExpansions(2);
            progression.SetSkipGuidedPrompts(true);
            progression.SetTutorialFlag("day1_checklist_done", true);
            progression.SetInstalledCutterHead(new TestinaHead(TestinaType.Carbide, 7));
            progression.SetSpareCutterHeads(new[]
            {
                new TestinaHead(TestinaType.Steel, 9),
                new TestinaHead(TestinaType.Diamond, 10)
            });
            progression.SetShelfSlots(new[] { new ShelfSlotRecord("shelf_1", 0, "frame_metal_square", 4) });
            progression.SetBackroomCounts(new Dictionary<string, int> { { "lens_bluecut", 6 } });
            progression.SetImpulseRackSlots(new[] { new ImpulseRackSlotRecord(0, "acc_microfiber", 8) });
            progression.SetPendingOrders(new Dictionary<string, int> { { "frame_acetate_square", 5 } });
            progression.AddFinancialReport(new DailyFinancialReportRecord(
                3, 740.00m, 32.50m, 725.25m, 180.00m, 450.00m, 25.00m, 117.50m, 8, 2, 165, 390.50m, 48.00m));
            progression.SetPlacedFurnitureLayout(new[]
            {
                new PlacedFurnitureRecord("furn_01", "display_shelf", 2, -3, 90, 1.0f, 0f, -1.5f)
            });

            var saveUseCase = new SaveGameUseCase(
                new TestDayCycleRepo(dayCycle),
                new TestWalletRepo(wallet),
                new TestRepRepo(reputation),
                new TestPricingRepo(pricing),
                new TestRivalRepo(rival),
                new MockWorkbenchSafetyService(),
                storage, serializer, null,
                new TestProgressionRepo(progression));

            var saveResult = saveUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveResult.IsSuccess);

            // Load into completely fresh repositories
            var loadedDayCycle = new DayCycleAggregate(1);
            var loadedWallet = new Wallet();
            var loadedRep = new ReputationEngine();
            var loadedPricing = new PricingMatrix();
            var loadedRival = new RivalShop();
            var loadedProg = new ShopProgressionState();

            var loadUseCase = new LoadGameUseCase(
                new TestDayCycleRepo(loadedDayCycle),
                new TestWalletRepo(loadedWallet),
                new TestRepRepo(loadedRep),
                new TestPricingRepo(loadedPricing),
                new TestRivalRepo(loadedRival),
                storage, serializer, null,
                new TestProgressionRepo(loadedProg));

            var loadResult = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadResult.IsSuccess);
            Assert.IsFalse(loadResult.Value.RecoveredFromBackup);

            // DayCycle
            Assert.AreEqual(4, loadedDayCycle.CurrentDay);
            Assert.AreEqual(DayPhase.Open, loadedDayCycle.CurrentPhase);
            Assert.AreEqual(360f, loadedDayCycle.OperationalTimerRemaining, 0.01f);

            // Wallet + Debt + Transactions
            Assert.AreEqual(390.50m, loadedWallet.Balance);
            Assert.AreEqual(48.00m, loadedWallet.OutstandingCreditDebt);
            Assert.AreEqual(1, loadedWallet.History.Count);
            Assert.AreEqual(TransactionType.SaleFrame, loadedWallet.History[0].Type);

            // Reputation
            Assert.AreEqual(3, loadedRep.CurrentLevel);
            Assert.AreEqual(1650, loadedRep.CurrentXP);
            Assert.AreEqual(4, loadedRep.PendingLevel);

            // Pricing
            Assert.AreEqual(41m, loadedPricing.GetPrice("frame_plastic_square"));

            // Rival (persistent vs transient D26 flags)
            Assert.AreEqual(40f, loadedRival.Vitality, 0.01f);
            Assert.AreEqual(3, loadedRival.LastIncomingAttackDay);
            Assert.IsTrue(loadedRival.Attacks.HasGraffiti);
            Assert.AreEqual(3, loadedRival.Attacks.GraffitiCount);
            Assert.IsTrue(loadedRival.IsSabotageCompleted(SabotageType.SprayPaintFacade));
            Assert.IsFalse(loadedRival.IsSabotageAuthorizedTonight(SabotageType.BlockEntrance), "Transient SabotageAuthorizedTonight must NOT persist.");
            Assert.IsFalse(loadedRival.SabotageCompletedToday, "Transient SabotageCompletedToday must NOT persist.");

            // Progression, heads, inventory pools, reports, furniture
            Assert.IsTrue(loadedProg.HasUpgrade("upgrade_cutter_carbide"));
            Assert.IsTrue(loadedProg.HasUpgrade("upgrade_auto_phoropter"));
            Assert.AreEqual(2, loadedProg.SeatingExpansions);
            Assert.AreEqual(8, loadedProg.StoreCustomerCap);
            Assert.IsTrue(loadedProg.SkipGuidedPrompts);
            Assert.IsTrue(loadedProg.GetTutorialFlag("day1_checklist_done"));
            Assert.AreEqual(TestinaType.Carbide, loadedProg.InstalledCutterHead.Type);
            Assert.AreEqual(7, loadedProg.InstalledCutterHead.CutsRemaining);
            Assert.AreEqual(2, loadedProg.SpareCutterHeads.Count);
            Assert.AreEqual(1, loadedProg.ShelfSlots.Count);
            Assert.AreEqual(6, loadedProg.BackroomCounts["lens_bluecut"]);
            Assert.AreEqual(8, loadedProg.ImpulseRackSlots[0].Quantity);
            Assert.AreEqual(5, loadedProg.PendingOrders["frame_acetate_square"]);
            Assert.AreEqual(1, loadedProg.FinancialReportHistory.Count);
            Assert.AreEqual(740.00m, loadedProg.FinancialReportHistory[0].CoreServiceRevenue);
            Assert.AreEqual(1, loadedProg.PlacedFurnitureLayout.Count);
            Assert.AreEqual(90, loadedProg.PlacedFurnitureLayout[0].RotationDegrees);
        }

        [Test]
        public void Given_BuyoutCompletedState_When_SavedAndLoaded_Then_PersistsBuyoutCompleteAcrossRivalAndProgression()
        {
            var storage = new MockStoragePort();
            var serializer = new DeepCloneTestSerializer();

            var rival = new RivalShop(initialVitality: 0f);
            var acquireRes = rival.AcquireShop(RivalShop.COMMERCIAL_BUYOUT_PRICE, currentRepLevel: 6);
            Assert.IsTrue(acquireRes.IsSuccess);

            var progression = new ShopProgressionState();
            var saveUseCase = new SaveGameUseCase(
                new TestDayCycleRepo(new DayCycleAggregate(12)),
                new TestWalletRepo(new Wallet(1250m)),
                new TestRepRepo(new ReputationEngine(5200)),
                new TestPricingRepo(new PricingMatrix()),
                new TestRivalRepo(rival),
                null, storage, serializer, null,
                new TestProgressionRepo(progression));

            Assert.IsTrue(saveUseCase.Execute("save_slot_01").IsSuccess);

            var loadedRival = new RivalShop();
            var loadedProgression = new ShopProgressionState();
            var loadUseCase = new LoadGameUseCase(
                new TestDayCycleRepo(new DayCycleAggregate(1)),
                new TestWalletRepo(new Wallet()),
                new TestRepRepo(new ReputationEngine()),
                new TestPricingRepo(new PricingMatrix()),
                new TestRivalRepo(loadedRival),
                storage, serializer, null,
                new TestProgressionRepo(loadedProgression));

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess);
            Assert.IsTrue(loadedRival.BuyoutComplete);
            Assert.IsTrue(loadedProgression.BuyoutComplete);
        }

        [Test]
        public void Given_PrimarySaveFailsSchemaValidation_When_BackupValid_Then_LoadGameUseCaseRecoversFromBackupWithDiagnostics()
        {
            var storage = new MockStoragePort();
            var serializer = new DeepCloneTestSerializer();

            var saveUseCase = new SaveGameUseCase(
                new TestDayCycleRepo(new DayCycleAggregate(5)),
                new TestWalletRepo(new Wallet(420.00m)),
                new TestRepRepo(new ReputationEngine(350)),
                new TestPricingRepo(new PricingMatrix()),
                new TestRivalRepo(new RivalShop()),
                null, storage, serializer, null,
                new TestProgressionRepo(new ShopProgressionState()));

            // Save v1 (becomes .bak after second save)
            Assert.IsTrue(saveUseCase.Execute("save_slot_01").IsSuccess);

            // Save v2
            Assert.IsTrue(saveUseCase.Execute("save_slot_01").IsSuccess);

            // Corrupt primary with "{}" (SchemaVersion == 0)
            storage.CorruptPrimary("save_slot_01", "{}");

            var loadedDayCycle = new DayCycleAggregate(1);
            var loadedWallet = new Wallet();
            var loadUseCase = new LoadGameUseCase(
                new TestDayCycleRepo(loadedDayCycle),
                new TestWalletRepo(loadedWallet),
                new TestRepRepo(new ReputationEngine()),
                new TestPricingRepo(new PricingMatrix()),
                new TestRivalRepo(new RivalShop()),
                storage, serializer, null,
                new TestProgressionRepo(new ShopProgressionState()));

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess);
            Assert.IsTrue(loadRes.Value.RecoveredFromBackup);
            Assert.IsFalse(string.IsNullOrEmpty(loadRes.Value.RecoveryDiagnostic));
            Assert.AreEqual(5, loadedDayCycle.CurrentDay);
            Assert.AreEqual(420.00m, loadedWallet.Balance);
        }

        private class TestDayCycleRepo : IDayCycleRepository
        {
            private DayCycleAggregate _dc;
            public TestDayCycleRepo(DayCycleAggregate dc) => _dc = dc;
            public DayCycleAggregate GetDayCycle() => _dc;
            public void SaveDayCycle(DayCycleAggregate dayCycle) => _dc = dayCycle;
        }

        private class TestWalletRepo : IWalletRepository
        {
            private Wallet _w;
            public TestWalletRepo(Wallet w) => _w = w;
            public Wallet GetWallet() => _w;
            public void SaveWallet(Wallet wallet) => _w = wallet;
        }

        private class TestRepRepo : IReputationRepository
        {
            private ReputationEngine _re;
            public TestRepRepo(ReputationEngine re) => _re = re;
            public ReputationEngine GetReputationEngine() => _re;
            public void SaveReputationEngine(ReputationEngine engine) => _re = engine;
        }

        private class TestPricingRepo : IPricingRepository
        {
            private PricingMatrix _pm;
            public TestPricingRepo(PricingMatrix pm) => _pm = pm;
            public PricingMatrix GetPricingMatrix() => _pm;
            public void SavePricingMatrix(PricingMatrix pm) => _pm = pm;
        }

        private class TestRivalRepo : IRivalShopRepository
        {
            private RivalShop _rs;
            public TestRivalRepo(RivalShop rs) => _rs = rs;
            public RivalShop GetRivalShop() => _rs;
            public void SaveRivalShop(RivalShop rs) => _rs = rs;
        }

        private class TestProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _state;
            public TestProgressionRepo(ShopProgressionState state) => _state = state;
            public ShopProgressionState GetProgression() => _state;
            public void SaveProgression(ShopProgressionState state) => _state = state;
        }
    }
}
