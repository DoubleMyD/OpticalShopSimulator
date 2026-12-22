using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.UseCases.Persistence
{
    /// <summary>
    /// Coordinates full atomic game persistence per GDD Section 12 &amp; 20.10.
    /// Triggered when the player sleeps in the Office Bed during the Night Phase.
    /// Enforces Workbench Safety ejection and Bedtime Box Sweep before capturing the Schema v1 snapshot,
    /// and excludes transient sabotage authorization flags (Decision D26).
    /// Pure C# application service.
    /// </summary>
    public class SaveGameUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IPricingRepository _pricingRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IWorkbenchSafetyService _workbenchSafetyService;
        private readonly ISaveStoragePort _storagePort;
        private readonly IJsonSerializerPort _serializerPort;
        private readonly IDomainEventBus _eventBus;
        private readonly IInventoryService _inventoryService;

        public SaveGameUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IPricingRepository pricingRepository,
            IRivalShopRepository rivalRepository,
            IWorkbenchSafetyService workbenchSafetyService,
            ISaveStoragePort storagePort,
            IJsonSerializerPort serializerPort,
            IDomainEventBus eventBus,
            IShopProgressionRepository progressionRepository = null,
            IInventoryService inventoryService = null)
        {
            _dayCycleRepository = dayCycleRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _pricingRepository = pricingRepository;
            _rivalRepository = rivalRepository;
            _workbenchSafetyService = workbenchSafetyService;
            _storagePort = storagePort;
            _serializerPort = serializerPort;
            _eventBus = eventBus;
            _progressionRepository = progressionRepository;
            _inventoryService = inventoryService;
        }

        public Result<SaveSlotMetadata> Execute(string slotKey = "save_slot_01")
        {
            return Execute(slotKey, runBedtimeSafetySweep: true, preCapturedSafetyResult: null);
        }

        public Result<SaveSlotMetadata> Execute(
            string slotKey,
            bool runBedtimeSafetySweep,
            WorkbenchSafetyResetResult preCapturedSafetyResult = null)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                return Result.Failure<SaveSlotMetadata>("Slot key cannot be empty.");

            // 1. Enforce Lens Cutter / Desk Safety Ejection & Bedtime Floor Box Sweep BEFORE snapshot (GDD §12)
            int clearedLenses = preCapturedSafetyResult?.ClearedLenses ?? 0;
            int clearedFrames = preCapturedSafetyResult?.ClearedFrames ?? 0;
            int sweptBoxes = preCapturedSafetyResult?.SweptBoxCount ?? 0;
            int sweptBoxUnits = preCapturedSafetyResult?.SweptBoxUnits ?? 0;
            if (runBedtimeSafetySweep)
            {
                if (_workbenchSafetyService != null)
                {
                    var safetyResult = _workbenchSafetyService.EjectActiveSlotsToShelves();
                    if (safetyResult != null)
                    {
                        clearedLenses += safetyResult.ClearedLenses;
                        clearedFrames += safetyResult.ClearedFrames;
                    }

                    var sweepResult = _workbenchSafetyService.SweepBedtimeFloorBoxes();
                    if (sweepResult != null)
                    {
                        sweptBoxes += sweepResult.SweptBoxCount;
                        sweptBoxUnits += sweepResult.SweptBoxUnits;
                    }
                }

                // Fallback safety when called without a scene WorkbenchSafetyService
                if (_inventoryService != null)
                {
                    int released = _inventoryService.ReleaseAllReservedOrdersToStorage(out int extraFrames, out int extraLenses);
                    if (released > 0)
                    {
                        clearedFrames += extraFrames;
                        clearedLenses += extraLenses;
                    }

                    var extraSweep = _inventoryService.SweepBoxedToBackroom();
                    if (extraSweep != null && extraSweep.SweptUnitCount > 0)
                    {
                        sweptBoxes += extraSweep.SweptBoxCount;
                        sweptBoxUnits += extraSweep.SweptUnitCount;
                    }
                }
            }

            // 2. Fetch current domain states
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();
            var pricing = _pricingRepository.GetPricingMatrix();
            var rival = _rivalRepository.GetRivalShop();
            var progression = _progressionRepository?.GetProgression();

            if (_inventoryService != null && progression != null)
            {
                _inventoryService.CaptureToProgression(progression);
                _progressionRepository.SaveProgression(progression);
            }

            DateTime savedUtc = DateTime.UtcNow;
            float elapsedSeconds = dayCycle.CurrentPhase == DayPhase.Morning
                ? 0f
                : (dayCycle.CurrentPhase == DayPhase.Night
                    ? dayCycle.OpenDurationConfigured
                    : Math.Max(0f, dayCycle.OpenDurationConfigured - dayCycle.OperationalTimerRemaining));

            bool buyoutComplete = rival.BuyoutComplete || (progression != null && progression.BuyoutComplete);

            // 3. Assemble Schema v1 GameStateSaveData DTO
            var saveData = new GameStateSaveData
            {
                SchemaVersion = GameStateSaveData.CURRENT_SCHEMA_VERSION,
                SaveSlotKey = slotKey,
                SavedTimestampUtc = SaveDataFormat.FormatUtcTimestamp(savedUtc),
                BuyoutComplete = buyoutComplete,
                DayCycle = new DayCycleSaveData
                {
                    CurrentDay = dayCycle.CurrentDay,
                    CurrentPhase = dayCycle.CurrentPhase.ToString(),
                    ElapsedTimeSeconds = elapsedSeconds,
                    OperationalTimerRemaining = dayCycle.OperationalTimerRemaining,
                    ClosingGraceTimerRemaining = dayCycle.ClosingGraceTimerRemaining,
                    IsGraceWindowActive = dayCycle.IsGraceWindowActive
                },
                Wallet = new WalletSaveData
                {
                    Balance = SaveDataFormat.FormatDecimal(wallet.Balance),
                    OutstandingCreditDebt = SaveDataFormat.FormatDecimal(wallet.OutstandingCreditDebt),
                    Transactions = new List<WalletTransactionSaveData>()
                },
                Reputation = new ReputationSaveData
                {
                    CurrentLevel = reputation.CurrentLevel,
                    CurrentXP = reputation.CurrentXP,
                    PendingLevel = reputation.PendingLevel
                },
                Pricing = new PricingSaveData
                {
                    CustomPrices = new List<ProductPriceSaveData>()
                },
                Progression = new ProgressionSaveData(),
                Inventory = new InventorySaveData(),
                CutterHeads = new CutterHeadsSaveData(),
                RivalShop = new RivalShopSaveData
                {
                    Id = rival.Id,
                    ShopName = rival.ShopName,
                    Vitality = rival.Vitality,
                    State = rival.State.ToString(),
                    LastIncomingAttackDay = rival.LastIncomingAttackDay,
                    HasGraffiti = rival.Attacks.HasGraffiti,
                    ActiveGraffitiCount = rival.Attacks.GraffitiCount,
                    HasSidewalkPromoter = rival.Attacks.HasSidewalkPromoter,
                    SabotageCompleted = new List<string>()
                },
                FinancialReportHistory = new List<FinancialReportSaveData>(),
                PlacedFurnitureLayout = new List<PlacedFurnitureSaveData>(),
                WorkbenchSafety = new WorkbenchSafetySaveData
                {
                    ClearedLensCount = clearedLenses,
                    ClearedFrameCount = clearedFrames,
                    SweptBoxCount = sweptBoxes,
                    SweptBoxItemUnits = sweptBoxUnits,
                    SafetyResetPerformed = true
                }
            };

            // Map completed one-time sabotage flags (never transient SabotageAuthorizedTonight or SabotageCompletedToday)
            foreach (var completed in rival.CompletedSabotages)
            {
                saveData.RivalShop.SabotageCompleted.Add(completed.ToString());
            }

            // Map Wallet transactions (most recent 50)
            int txStart = Math.Max(0, wallet.History.Count - 50);
            for (int i = txStart; i < wallet.History.Count; i++)
            {
                var tx = wallet.History[i];
                saveData.Wallet.Transactions.Add(new WalletTransactionSaveData
                {
                    TransactionId = tx.TransactionId.ToString(),
                    TimestampUtc = SaveDataFormat.FormatUtcTimestamp(tx.TimestampUtc),
                    Amount = SaveDataFormat.FormatDecimal(tx.Amount),
                    Type = tx.Type.ToString(),
                    Description = tx.Description ?? string.Empty,
                    BalanceAfter = SaveDataFormat.FormatDecimal(tx.BalanceAfter)
                });
            }

            // Map custom pricing
            foreach (var kvp in pricing.PlayerPrices)
            {
                saveData.Pricing.CustomPrices.Add(new ProductPriceSaveData
                {
                    ProductId = kvp.Key,
                    RetailPrice = SaveDataFormat.FormatDecimal(kvp.Value)
                });
            }

            // Map ShopProgressionState (upgrades, seating, Day 1 flags, inventory pools, TestinaHeads, reports, furniture)
            if (progression != null)
            {
                foreach (var upgrade in progression.UnlockedUpgrades)
                {
                    saveData.Progression.UnlockedUpgrades.Add(upgrade);
                }

                saveData.Progression.SeatingExpansions = progression.SeatingExpansions;
                saveData.Progression.SkipGuidedPrompts = progression.SkipGuidedPrompts;
                saveData.Progression.LifetimePerfectFitCount = progression.LifetimePerfectFitCount;

                foreach (var flag in progression.Day1TutorialFlags)
                {
                    saveData.Progression.Day1TutorialFlags.Add(new KeyBoolEntryDto
                    {
                        Key = flag.Key,
                        Value = flag.Value
                    });
                }

                foreach (var tipId in progression.SeenOnboardingTips)
                {
                    if (!string.IsNullOrWhiteSpace(tipId))
                    {
                        saveData.Progression.SeenOnboardingTips.Add(tipId);
                    }
                }

                foreach (var shelf in progression.ShelfSlots)
                {
                    saveData.Inventory.ShelfSlots.Add(new ShelfSlotSaveData
                    {
                        ShelfId = shelf.ShelfId,
                        SlotIndex = shelf.SlotIndex,
                        ItemId = shelf.ItemId,
                        Quantity = shelf.Quantity
                    });
                }

                foreach (var backroom in progression.BackroomCounts)
                {
                    saveData.Inventory.BackroomCounts.Add(new KeyIntEntryDto
                    {
                        Key = backroom.Key,
                        Value = backroom.Value
                    });
                }

                foreach (var impulse in progression.ImpulseRackSlots)
                {
                    saveData.Inventory.ImpulseRackSlots.Add(new ImpulseRackSlotSaveData
                    {
                        SlotIndex = impulse.SlotIndex,
                        ItemId = impulse.ItemId,
                        Quantity = impulse.Quantity
                    });
                }

                foreach (var order in progression.PendingOrders)
                {
                    saveData.Inventory.PendingOrders.Add(new KeyIntEntryDto
                    {
                        Key = order.Key,
                        Value = order.Value
                    });
                }

                if (progression.InstalledCutterHead != null)
                {
                    saveData.CutterHeads.InstalledHead = new TestinaHeadSaveData
                    {
                        HeadType = progression.InstalledCutterHead.Type.ToString(),
                        UsesRemaining = progression.InstalledCutterHead.CutsRemaining
                    };
                }

                foreach (var spare in progression.SpareCutterHeads)
                {
                    saveData.CutterHeads.SpareHeads.Add(new TestinaHeadSaveData
                    {
                        HeadType = spare.Type.ToString(),
                        UsesRemaining = spare.CutsRemaining
                    });
                }

                foreach (var report in progression.FinancialReportHistory)
                {
                    saveData.FinancialReportHistory.Add(new FinancialReportSaveData
                    {
                        Day = report.Day,
                        CoreServiceRevenue = SaveDataFormat.FormatDecimal(report.CoreServiceRevenue),
                        AncillaryRevenue = SaveDataFormat.FormatDecimal(report.AncillaryRevenue),
                        TargetGrossRevenue = SaveDataFormat.FormatDecimal(report.TargetGrossRevenue),
                        StockProcurementExpenses = SaveDataFormat.FormatDecimal(report.StockProcurementExpenses),
                        UpgradeAndFixtureExpenses = SaveDataFormat.FormatDecimal(report.UpgradeAndFixtureExpenses),
                        SabotageAndFineExpenses = SaveDataFormat.FormatDecimal(report.SabotageAndFineExpenses),
                        NetProfit = SaveDataFormat.FormatDecimal(report.NetProfit),
                        CompletedSalesCount = report.CompletedSalesCount,
                        CompletedRepairsCount = report.CompletedRepairsCount,
                        XpEarned = report.XpEarned,
                        EndingBalance = SaveDataFormat.FormatDecimal(report.EndingBalance),
                        EndingCreditDebt = SaveDataFormat.FormatDecimal(report.EndingCreditDebt)
                    });
                }

                foreach (var furniture in progression.PlacedFurnitureLayout)
                {
                    saveData.PlacedFurnitureLayout.Add(new PlacedFurnitureSaveData
                    {
                        InstanceId = furniture.InstanceId,
                        FurnitureId = furniture.FurnitureId,
                        GridX = furniture.GridX,
                        GridZ = furniture.GridZ,
                        RotationDegrees = furniture.RotationDegrees,
                        PosX = furniture.PosX,
                        PosY = furniture.PosY,
                        PosZ = furniture.PosZ
                    });
                }
            }
            else if (_inventoryService != null)
            {
                foreach (var shelf in _inventoryService.GetShelfSlots())
                {
                    saveData.Inventory.ShelfSlots.Add(new ShelfSlotSaveData
                    {
                        ShelfId = shelf.ShelfId,
                        SlotIndex = shelf.SlotIndex,
                        ItemId = shelf.ItemId,
                        Quantity = shelf.Quantity
                    });
                }

                foreach (var backroom in _inventoryService.GetBackroomQuantities())
                {
                    saveData.Inventory.BackroomCounts.Add(new KeyIntEntryDto
                    {
                        Key = backroom.Key,
                        Value = backroom.Value
                    });
                }

                foreach (var impulse in _inventoryService.GetImpulseRackSlots())
                {
                    saveData.Inventory.ImpulseRackSlots.Add(new ImpulseRackSlotSaveData
                    {
                        SlotIndex = impulse.SlotIndex,
                        ItemId = impulse.ItemId,
                        Quantity = impulse.Quantity
                    });
                }

                foreach (var order in _inventoryService.GetInTransitQuantities())
                {
                    saveData.Inventory.PendingOrders.Add(new KeyIntEntryDto
                    {
                        Key = order.Key,
                        Value = order.Value
                    });
                }
            }

            // 4. Serialize to JSON
            string json;
            try
            {
                json = _serializerPort.Serialize(saveData);
                if (string.IsNullOrWhiteSpace(json))
                    return Result.Failure<SaveSlotMetadata>("Failed to serialize game state: serialized output was empty.");
            }
            catch (Exception ex)
            {
                return Result.Failure<SaveSlotMetadata>($"Failed to serialize game state: {ex.Message}");
            }

            // 5. Write atomically via temporary file
            try
            {
                _storagePort.SaveAtomic(slotKey, json);
            }
            catch (Exception ex)
            {
                return Result.Failure<SaveSlotMetadata>($"Failed to write save file atomically: {ex.Message}");
            }

            // 6. Create Metadata & Dispatch Domain Event
            var metadata = new SaveSlotMetadata(
                slotKey,
                $"Day {dayCycle.CurrentDay} - Level {reputation.CurrentLevel}",
                dayCycle.CurrentDay,
                wallet.Balance,
                reputation.CurrentLevel,
                reputation.CurrentXP,
                savedUtc
            );

            _eventBus?.Publish(new GameSavedDomainEvent(slotKey, dayCycle.CurrentDay, clearedLenses + clearedFrames));

            return Result.Success(metadata);
        }
    }
}
