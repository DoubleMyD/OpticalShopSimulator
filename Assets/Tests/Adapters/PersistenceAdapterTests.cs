using System;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Inventory;
using NUnit.Framework;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.Services;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    public class PersistenceAdapterTests
    {
        private string _tempDirectory;
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
            _tempDirectory = Path.Combine(Path.GetTempPath(), "OpticalShopPersistenceTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();

            if (!string.IsNullOrEmpty(_tempDirectory) && Directory.Exists(_tempDirectory))
            {
                try
                {
                    Directory.Delete(_tempDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort temp folder cleanup
                }
            }

            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_FullSchemaV1SaveData_When_SerializedWithRealJsonUtility_Then_RoundTripsAllFieldsIncludingDecimalsAndLists()
        {
            var serializer = new JsonSerializerAdapter(prettyPrint: true);
            DateTime timestampUtc = new DateTime(2026, 12, 17, 21, 30, 45, DateTimeKind.Utc);

            var original = new GameStateSaveData
            {
                SchemaVersion = GameStateSaveData.CURRENT_SCHEMA_VERSION,
                SaveSlotKey = "save_slot_01",
                SavedTimestampUtc = SaveDataFormat.FormatUtcTimestamp(timestampUtc),
                BuyoutComplete = true,
                DayCycle = new DayCycleSaveData
                {
                    CurrentDay = 7,
                    CurrentPhase = "Night",
                    ElapsedTimeSeconds = 480f,
                    OperationalTimerRemaining = 0f,
                    ClosingGraceTimerRemaining = 0f,
                    IsGraceWindowActive = false
                },
                Wallet = new WalletSaveData
                {
                    Balance = SaveDataFormat.FormatDecimal(1234.56m),
                    OutstandingCreditDebt = SaveDataFormat.FormatDecimal(78.90m),
                    Transactions = new List<WalletTransactionSaveData>
                    {
                        new WalletTransactionSaveData
                        {
                            TransactionId = "11111111-1111-1111-1111-111111111111",
                            TimestampUtc = SaveDataFormat.FormatUtcTimestamp(timestampUtc),
                            Amount = SaveDataFormat.FormatDecimal(85.00m),
                            Type = "SaleFrame",
                            Description = "Metal square frame sale",
                            BalanceAfter = SaveDataFormat.FormatDecimal(1234.56m)
                        }
                    }
                },
                Reputation = new ReputationSaveData
                {
                    CurrentLevel = 4,
                    CurrentXP = 1750,
                    PendingLevel = 5
                },
                Pricing = new PricingSaveData
                {
                    CustomPrices = new List<ProductPriceSaveData>
                    {
                        new ProductPriceSaveData
                        {
                            ProductId = "frame_metal_square",
                            RetailPrice = SaveDataFormat.FormatDecimal(90m)
                        }
                    }
                },
                Progression = new ProgressionSaveData
                {
                    UnlockedUpgrades = new List<string> { "upgrade_cutter_carbide", "upgrade_smart_register" },
                    SeatingExpansions = 2,
                    SkipGuidedPrompts = true,
                    Day1TutorialFlags = new List<KeyBoolEntryDto>
                    {
                        new KeyBoolEntryDto { Key = "opened_laptop_day1", Value = true }
                    }
                },
                Inventory = new InventorySaveData
                {
                    ShelfSlots = new List<ShelfSlotSaveData>
                    {
                        new ShelfSlotSaveData { ShelfId = "shelf_01", SlotIndex = 2, ItemId = "lens_bluecut", Quantity = 6 }
                    },
                    BackroomCounts = new List<KeyIntEntryDto>
                    {
                        new KeyIntEntryDto { Key = "frame_plastic_square", Value = 12 }
                    },
                    ImpulseRackSlots = new List<ImpulseRackSlotSaveData>
                    {
                        new ImpulseRackSlotSaveData { SlotIndex = 1, ItemId = "acc_spray", Quantity = 10 }
                    },
                    PendingOrders = new List<KeyIntEntryDto>
                    {
                        new KeyIntEntryDto { Key = "lens_photochromic", Value = 4 }
                    }
                },
                CutterHeads = new CutterHeadsSaveData
                {
                    InstalledHead = new TestinaHeadSaveData { HeadType = "Diamond", UsesRemaining = 8 },
                    SpareHeads = new List<TestinaHeadSaveData>
                    {
                        new TestinaHeadSaveData { HeadType = "Carbide", UsesRemaining = 5 }
                    }
                },
                RivalShop = new RivalShopSaveData
                {
                    Id = "rival_primary",
                    ShopName = "LuxOptic Corp",
                    Vitality = 0f,
                    State = "Bankrupt",
                    LastIncomingAttackDay = 5,
                    HasGraffiti = false,
                    ActiveGraffitiCount = 0,
                    HasSidewalkPromoter = false,
                    SabotageCompleted = new List<string> { nameof(SabotageType.SprayPaintFacade), nameof(SabotageType.SwapDisplayLenses) }
                },
                FinancialReportHistory = new List<FinancialReportSaveData>
                {
                    new FinancialReportSaveData
                    {
                        Day = 6,
                        CoreServiceRevenue = SaveDataFormat.FormatDecimal(1180.50m),
                        AncillaryRevenue = SaveDataFormat.FormatDecimal(44.00m),
                        TargetGrossRevenue = SaveDataFormat.FormatDecimal(1175.25m),
                        StockProcurementExpenses = SaveDataFormat.FormatDecimal(320.50m),
                        UpgradeAndFixtureExpenses = SaveDataFormat.FormatDecimal(450.00m),
                        SabotageAndFineExpenses = SaveDataFormat.FormatDecimal(120.00m),
                        NetProfit = SaveDataFormat.FormatDecimal(334.00m),
                        CompletedSalesCount = 9,
                        CompletedRepairsCount = 2,
                        XpEarned = 240,
                        EndingBalance = SaveDataFormat.FormatDecimal(1234.56m),
                        EndingCreditDebt = SaveDataFormat.FormatDecimal(78.90m)
                    }
                },
                PlacedFurnitureLayout = new List<PlacedFurnitureSaveData>
                {
                    new PlacedFurnitureSaveData
                    {
                        InstanceId = "furn_01",
                        FurnitureId = "luxury_sofa",
                        GridX = -2,
                        GridZ = 4,
                        RotationDegrees = 180,
                        PosX = -1.0f,
                        PosY = 0f,
                        PosZ = 2.0f
                    }
                },
                WorkbenchSafety = new WorkbenchSafetySaveData
                {
                    ClearedLensCount = 1,
                    ClearedFrameCount = 1,
                    SweptBoxCount = 2,
                    SweptBoxItemUnits = 5,
                    SafetyResetPerformed = true
                }
            };

            string json = serializer.Serialize(original);

            Assert.IsFalse(string.IsNullOrWhiteSpace(json));
            Assert.AreNotEqual("{}", json);
            StringAssert.DoesNotContain("SabotageAuthorizedTonight", json);
            StringAssert.DoesNotContain("SabotageCompletedToday", json);

            var roundTripped = serializer.Deserialize<GameStateSaveData>(json);
            Assert.IsNotNull(roundTripped);
            Assert.IsTrue(roundTripped.ValidateSchemaV1().IsSuccess);

            Assert.AreEqual(1, roundTripped.SchemaVersion);
            Assert.AreEqual("save_slot_01", roundTripped.SaveSlotKey);
            Assert.AreEqual(timestampUtc, SaveDataFormat.ParseUtcTimestampOrDefault(roundTripped.SavedTimestampUtc, DateTime.MinValue));
            Assert.IsTrue(roundTripped.BuyoutComplete);

            Assert.AreEqual(7, roundTripped.DayCycle.CurrentDay);
            Assert.AreEqual("Night", roundTripped.DayCycle.CurrentPhase);
            Assert.AreEqual(1234.56m, SaveDataFormat.ParseDecimalOrDefault(roundTripped.Wallet.Balance));
            Assert.AreEqual(78.90m, SaveDataFormat.ParseDecimalOrDefault(roundTripped.Wallet.OutstandingCreditDebt));
            Assert.AreEqual(1, roundTripped.Wallet.Transactions.Count);
            Assert.AreEqual(85.00m, SaveDataFormat.ParseDecimalOrDefault(roundTripped.Wallet.Transactions[0].Amount));

            Assert.AreEqual(4, roundTripped.Reputation.CurrentLevel);
            Assert.AreEqual(1750, roundTripped.Reputation.CurrentXP);
            Assert.AreEqual(5, roundTripped.Reputation.PendingLevel);
            Assert.AreEqual(90m, SaveDataFormat.ParseDecimalOrDefault(roundTripped.Pricing.CustomPrices[0].RetailPrice));

            Assert.AreEqual(2, roundTripped.Progression.UnlockedUpgrades.Count);
            Assert.AreEqual(2, roundTripped.Progression.SeatingExpansions);
            Assert.IsTrue(roundTripped.Progression.SkipGuidedPrompts);
            Assert.IsTrue(roundTripped.Progression.Day1TutorialFlags[0].Value);

            Assert.AreEqual(6, roundTripped.Inventory.ShelfSlots[0].Quantity);
            Assert.AreEqual(12, roundTripped.Inventory.BackroomCounts[0].Value);
            Assert.AreEqual(10, roundTripped.Inventory.ImpulseRackSlots[0].Quantity);
            Assert.AreEqual(4, roundTripped.Inventory.PendingOrders[0].Value);

            Assert.AreEqual("Diamond", roundTripped.CutterHeads.InstalledHead.HeadType);
            Assert.AreEqual(8, roundTripped.CutterHeads.InstalledHead.UsesRemaining);
            Assert.AreEqual("Carbide", roundTripped.CutterHeads.SpareHeads[0].HeadType);

            Assert.AreEqual(5, roundTripped.RivalShop.LastIncomingAttackDay);
            Assert.AreEqual(2, roundTripped.RivalShop.SabotageCompleted.Count);
            Assert.AreEqual(1180.50m, SaveDataFormat.ParseDecimalOrDefault(roundTripped.FinancialReportHistory[0].CoreServiceRevenue));
            Assert.AreEqual("luxury_sofa", roundTripped.PlacedFurnitureLayout[0].FurnitureId);
            Assert.AreEqual(5, roundTripped.WorkbenchSafety.SweptBoxItemUnits);
        }

        [Test]
        public void Given_ExistingSave_When_AtomicSaveSucceeds_Then_UpdatesTargetCreatesBackupAndRemovesTmp()
        {
            var storage = new LocalLowSaveStorageAdapter(_tempDirectory);
            string primaryPath = Path.Combine(_tempDirectory, "save_slot_01.json");
            string backupPath = primaryPath + ".bak";
            string tempPath = primaryPath + ".tmp";

            storage.SaveAtomic("save_slot_01", "{\"SchemaVersion\":1,\"Tag\":\"v1\"}");

            Assert.IsTrue(File.Exists(primaryPath), "Primary save must reside directly at <basePath>/save_slot_01.json (not under Saves/).");
            Assert.IsFalse(Directory.Exists(Path.Combine(_tempDirectory, "Saves")), "Legacy Saves/ subdirectory must not be created.");
            Assert.IsFalse(File.Exists(tempPath), "No .tmp file may remain after initial save.");

            storage.SaveAtomic("save_slot_01", "{\"SchemaVersion\":1,\"Tag\":\"v2\"}");

            Assert.IsTrue(File.Exists(primaryPath));
            Assert.IsTrue(File.Exists(backupPath), "Replacing an existing save must create .bak.");
            Assert.IsFalse(File.Exists(tempPath), "No .tmp file may remain after File.Replace.");
            StringAssert.Contains("\"v2\"", File.ReadAllText(primaryPath));
            StringAssert.Contains("\"v1\"", File.ReadAllText(backupPath));
        }

        [Test]
        public void Given_CorruptedPrimarySaveAndValidBackup_When_Loaded_Then_RecoversFromBackup()
        {
            var storage = new LocalLowSaveStorageAdapter(_tempDirectory);
            var serializer = new JsonSerializerAdapter();

            var dayCycleRepo = new InMemoryDayCycleRepository();
            dayCycleRepo.GetDayCycle().LoadState(2, DayPhase.Night, 0f, false, 0f);
            var walletRepo = new InMemoryWalletRepository();
            walletRepo.GetWallet().LoadBalance(500.25m, 12.50m);
            var repRepo = new InMemoryReputationRepository();
            repRepo.GetReputationEngine().LoadXP(350);
            var pricingRepo = new InMemoryPricingRepository();
            var rivalRepo = new InMemoryRivalShopRepository();
            var progressionRepo = new InMemoryShopProgressionRepository();

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo, walletRepo, repRepo, pricingRepo, rivalRepo,
                null, storage, serializer, null, progressionRepo);

            // First save (Day 2, $500.25)
            Assert.IsTrue(saveUseCase.Execute("save_slot_01").IsSuccess);

            // Second save (Day 3, $777.50) -> moves Day 2 save into .bak
            dayCycleRepo.GetDayCycle().LoadState(3, DayPhase.Night, 0f, false, 0f);
            walletRepo.GetWallet().LoadBalance(777.50m, 0m);
            Assert.IsTrue(saveUseCase.Execute("save_slot_01").IsSuccess);

            // Case 1: Malformed JSON primary
            string primaryPath = storage.GetPrimaryFilePath("save_slot_01");
            File.WriteAllText(primaryPath, "{not-valid-json");

            var freshDayCycleRepo = new InMemoryDayCycleRepository();
            var freshWalletRepo = new InMemoryWalletRepository();
            var loadUseCase = new LoadGameUseCase(
                freshDayCycleRepo, freshWalletRepo, new InMemoryReputationRepository(),
                new InMemoryPricingRepository(), new InMemoryRivalShopRepository(),
                storage, serializer, null, new InMemoryShopProgressionRepository());

            var resMalformed = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(resMalformed.IsSuccess);
            Assert.IsTrue(resMalformed.Value.RecoveredFromBackup);
            Assert.IsFalse(string.IsNullOrEmpty(resMalformed.Value.RecoveryDiagnostic));
            Assert.AreEqual(2, freshDayCycleRepo.GetDayCycle().CurrentDay);
            Assert.AreEqual(500.25m, freshWalletRepo.GetWallet().Balance);
            Assert.AreEqual(12.50m, freshWalletRepo.GetWallet().OutstandingCreditDebt);

            // Case 2: Valid JSON "{}" failing Schema v1 check
            File.WriteAllText(primaryPath, "{}");
            var freshDayCycleRepo2 = new InMemoryDayCycleRepository();
            var freshWalletRepo2 = new InMemoryWalletRepository();
            var loadUseCase2 = new LoadGameUseCase(
                freshDayCycleRepo2, freshWalletRepo2, new InMemoryReputationRepository(),
                new InMemoryPricingRepository(), new InMemoryRivalShopRepository(),
                storage, serializer, null, new InMemoryShopProgressionRepository());

            var resEmptySchema = loadUseCase2.Execute("save_slot_01");
            Assert.IsTrue(resEmptySchema.IsSuccess);
            Assert.IsTrue(resEmptySchema.Value.RecoveredFromBackup);
            Assert.AreEqual(2, freshDayCycleRepo2.GetDayCycle().CurrentDay);
            Assert.AreEqual(500.25m, freshWalletRepo2.GetWallet().Balance);
        }

        [Test]
        public void Given_CorruptedPrimaryAndBackup_When_Loaded_Then_ReturnsFailureWithoutThrowing()
        {
            var storage = new LocalLowSaveStorageAdapter(_tempDirectory);
            var serializer = new JsonSerializerAdapter();

            File.WriteAllText(storage.GetPrimaryFilePath("save_slot_01"), "{corrupt-primary");
            File.WriteAllText(storage.GetBackupFilePath("save_slot_01"), "{}");

            var loadUseCase = new LoadGameUseCase(
                new InMemoryDayCycleRepository(), new InMemoryWalletRepository(), new InMemoryReputationRepository(),
                new InMemoryPricingRepository(), new InMemoryRivalShopRepository(),
                storage, serializer, null, new InMemoryShopProgressionRepository());

            var result = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(result.IsFailure);
            StringAssert.Contains("primary", result.Error.ToLowerInvariant());
            StringAssert.Contains("backup", result.Error.ToLowerInvariant());
        }

        [Test]
        public void Given_FloorBoxesAndBoxedInventory_When_WorkbenchSafetyAdapterSweeps_Then_UnpacksIntoBackroomWithoutErrors()
        {
            var inventory = new InventoryService(null);
            Assert.IsTrue(inventory.OrderItems("lens_clear", 4));
            inventory.ProcessDeliveriesImmediate();

            var boxGo = new GameObject("TestDeliveryBox");
            _createdObjects.Add(boxGo);
            var box = boxGo.AddComponent<DeliveryBox>();
            box.AssignContents("frame_plastic_square", 3);

            var progressionRepo = new InMemoryShopProgressionRepository();
            var safetyAdapter = new WorkbenchSafetyAdapter(inventory, progressionRepo);

            var ejectResult = safetyAdapter.EjectActiveSlotsToShelves();
            var sweepResult = safetyAdapter.SweepBedtimeFloorBoxes();

            Assert.AreEqual(0, ejectResult.TotalCleared);
            Assert.AreEqual(1, sweepResult.SweptBoxCount);
            Assert.AreEqual(7, sweepResult.SweptBoxUnits);
            Assert.AreEqual(0, inventory.GetBoxedQuantity("lens_clear"));

            var backroom = progressionRepo.GetProgression().BackroomCounts;
            Assert.AreEqual(3, backroom["frame_plastic_square"]);
            Assert.AreEqual(4, backroom["lens_clear"]);
        }
    }
}
