using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Application.UseCases.Persistence
{
    /// <summary>
    /// Restores full Schema v1 multi-subsystem game state from atomic JSON save storage.
    /// Automatically recovers from `.bak` backup on both I/O errors and corrupt/invalid primary saves,
    /// returning structured Result diagnostics without throwing unhandled exceptions.
    /// Pure C# application service.
    /// </summary>
    public class LoadGameUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IPricingRepository _pricingRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly ISaveStoragePort _storagePort;
        private readonly IJsonSerializerPort _serializerPort;
        private readonly IDomainEventBus _eventBus;
        private readonly IInventoryService _inventoryService;

        public LoadGameUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IPricingRepository pricingRepository,
            IRivalShopRepository rivalRepository,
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
            _storagePort = storagePort;
            _serializerPort = serializerPort;
            _eventBus = eventBus;
            _progressionRepository = progressionRepository;
            _inventoryService = inventoryService;
        }

        public Result<SaveSlotMetadata> Execute(string slotKey = "save_slot_01")
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                return Result.Failure<SaveSlotMetadata>("Slot key cannot be empty.");

            bool primaryExists = _storagePort.Exists(slotKey);
            bool backupExists = _storagePort.BackupExists(slotKey);

            if (!primaryExists && !backupExists)
                return Result.Failure<SaveSlotMetadata>($"Save slot '{slotKey}' does not exist.");

            GameStateSaveData saveData = null;
            bool recoveredFromBackup = false;
            string recoveryDiagnostic = string.Empty;
            string primaryError = primaryExists ? string.Empty : $"Primary save '{slotKey}' is missing.";

            bool primaryLoaded = primaryExists && TryLoadAndValidate(fromBackup: false, slotKey, out saveData, out primaryError);

            if (!primaryLoaded)
            {
                if (!backupExists)
                {
                    return Result.Failure<SaveSlotMetadata>(
                        $"Failed to load save slot '{slotKey}': {primaryError} (no backup available).");
                }

                if (!TryLoadAndValidate(fromBackup: true, slotKey, out saveData, out string backupError))
                {
                    return Result.Failure<SaveSlotMetadata>(
                        $"Failed to load save slot '{slotKey}' from both primary ({primaryError}) and backup ({backupError}).");
                }

                recoveredFromBackup = true;
                recoveryDiagnostic = $"Primary save '{slotKey}' failed ({primaryError}); recovered from backup (.bak).";
            }

            // Rehydrate Domain Entities
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (!Enum.TryParse<DayPhase>(saveData.DayCycle.CurrentPhase, out var phase))
            {
                phase = DayPhase.Morning;
            }

            bool isGrace = saveData.DayCycle.IsGraceWindowActive
                || (saveData.DayCycle.ClosingGraceTimerRemaining > 0f && saveData.DayCycle.OperationalTimerRemaining <= 0f);

            dayCycle.LoadState(
                saveData.DayCycle.CurrentDay,
                phase,
                saveData.DayCycle.OperationalTimerRemaining,
                isGrace,
                saveData.DayCycle.ClosingGraceTimerRemaining
            );

            var wallet = _walletRepository.GetWallet();
            decimal balance = SaveDataFormat.ParseDecimalOrDefault(saveData.Wallet.Balance, Wallet.DEFAULT_STARTING_BALANCE);
            decimal debt = SaveDataFormat.ParseDecimalOrDefault(saveData.Wallet.OutstandingCreditDebt, 0m);
            var restoredTransactions = new List<WalletTransaction>();
            if (saveData.Wallet.Transactions != null)
            {
                foreach (var txDto in saveData.Wallet.Transactions)
                {
                    if (txDto == null) continue;
                    Guid txId = Guid.TryParse(txDto.TransactionId, out var parsedId) ? parsedId : Guid.NewGuid();
                    DateTime txTime = SaveDataFormat.ParseUtcTimestampOrDefault(txDto.TimestampUtc, DateTime.UtcNow);
                    decimal txAmount = SaveDataFormat.ParseDecimalOrDefault(txDto.Amount, 0m);
                    decimal txBalanceAfter = SaveDataFormat.ParseDecimalOrDefault(txDto.BalanceAfter, balance);
                    if (!Enum.TryParse<TransactionType>(txDto.Type, out var txType))
                        txType = TransactionType.SaleFrame;

                    restoredTransactions.Add(new WalletTransaction(
                        txId,
                        txTime,
                        txAmount,
                        txType,
                        txDto.Description ?? string.Empty,
                        txBalanceAfter));
                }
            }
            wallet.LoadState(balance, debt, restoredTransactions);

            var reputation = _reputationRepository.GetReputationEngine();
            reputation.LoadState(
                saveData.Reputation.CurrentXP,
                saveData.Reputation.CurrentLevel,
                saveData.Reputation.PendingLevel);

            var pricing = _pricingRepository.GetPricingMatrix();
            var pricesDict = new Dictionary<string, decimal>();
            if (saveData.Pricing?.CustomPrices != null)
            {
                foreach (var cp in saveData.Pricing.CustomPrices)
                {
                    if (cp != null && !string.IsNullOrEmpty(cp.ProductId)
                        && SaveDataFormat.TryParseDecimal(cp.RetailPrice, out decimal price))
                    {
                        pricesDict[cp.ProductId] = price;
                    }
                }
            }
            pricing.LoadPrices(pricesDict);

            var rival = _rivalRepository.GetRivalShop();
            if (saveData.RivalShop != null)
            {
                var completedSabotages = new List<SabotageType>();
                if (saveData.RivalShop.SabotageCompleted != null)
                {
                    foreach (var sabotageName in saveData.RivalShop.SabotageCompleted)
                    {
                        if (Enum.TryParse<SabotageType>(sabotageName, out var parsedSabotage))
                            completedSabotages.Add(parsedSabotage);
                    }
                }

                rival.LoadState(
                    saveData.RivalShop.Vitality,
                    saveData.BuyoutComplete,
                    saveData.RivalShop.HasGraffiti,
                    saveData.RivalShop.ActiveGraffitiCount,
                    saveData.RivalShop.HasSidewalkPromoter,
                    saveData.RivalShop.LastIncomingAttackDay,
                    completedSabotages
                );
            }

            if (_progressionRepository != null)
            {
                var progression = _progressionRepository.GetProgression();
                RehydrateProgression(progression, saveData);
                _progressionRepository.SaveProgression(progression);
                _inventoryService?.RestoreFromProgression(progression);
            }
            else if (_inventoryService != null)
            {
                var transientProgression = new ShopProgressionState();
                RehydrateProgression(transientProgression, saveData);
                _inventoryService.RestoreFromProgression(transientProgression);
            }

            // Save rehydrated entities to repositories
            _dayCycleRepository.SaveDayCycle(dayCycle);
            _walletRepository.SaveWallet(wallet);
            _reputationRepository.SaveReputationEngine(reputation);
            _pricingRepository.SavePricingMatrix(pricing);
            _rivalRepository.SaveRivalShop(rival);

            DateTime savedUtc = SaveDataFormat.ParseUtcTimestampOrDefault(saveData.SavedTimestampUtc, DateTime.UtcNow);
            var metadata = new SaveSlotMetadata(
                slotKey,
                $"Day {dayCycle.CurrentDay} - Level {reputation.CurrentLevel}",
                dayCycle.CurrentDay,
                wallet.Balance,
                reputation.CurrentLevel,
                reputation.CurrentXP,
                savedUtc,
                recoveredFromBackup,
                recoveryDiagnostic
            );

            _eventBus?.Publish(new GameLoadedDomainEvent(slotKey, dayCycle.CurrentDay, wallet.Balance, reputation.CurrentLevel));

            return Result.Success(metadata);
        }

        private bool TryLoadAndValidate(bool fromBackup, string slotKey, out GameStateSaveData saveData, out string error)
        {
            saveData = null;
            string json;
            try
            {
                json = fromBackup ? _storagePort.LoadBackup(slotKey) : _storagePort.Load(slotKey);
            }
            catch (Exception ex)
            {
                error = $"I/O error: {ex.Message}";
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Save file is empty.";
                return false;
            }

            try
            {
                saveData = _serializerPort.Deserialize<GameStateSaveData>(json);
            }
            catch (Exception ex)
            {
                error = $"JSON parse error: {ex.Message}";
                return false;
            }

            if (saveData == null)
            {
                error = "Deserialized save data was null.";
                return false;
            }

            var validation = saveData.ValidateSchemaV1();
            if (validation.IsFailure)
            {
                error = validation.Error;
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static void RehydrateProgression(ShopProgressionState progression, GameStateSaveData saveData)
        {
            if (progression == null || saveData == null)
                return;

            var tutorialFlags = new Dictionary<string, bool>(StringComparer.Ordinal);
            if (saveData.Progression?.Day1TutorialFlags != null)
            {
                foreach (var entry in saveData.Progression.Day1TutorialFlags)
                {
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.Key))
                        tutorialFlags[entry.Key] = entry.Value;
                }
            }

            TestinaHead installedHead = ParseTestinaHead(saveData.CutterHeads?.InstalledHead) ?? new TestinaHead(TestinaType.Steel);
            var spareHeads = new List<TestinaHead>();
            if (saveData.CutterHeads?.SpareHeads != null)
            {
                foreach (var spareDto in saveData.CutterHeads.SpareHeads)
                {
                    var parsed = ParseTestinaHead(spareDto);
                    if (parsed != null)
                        spareHeads.Add(parsed);
                }
            }

            var shelfSlots = new List<ShelfSlotRecord>();
            if (saveData.Inventory?.ShelfSlots != null)
            {
                foreach (var s in saveData.Inventory.ShelfSlots)
                {
                    if (s != null && !string.IsNullOrWhiteSpace(s.ItemId) && s.Quantity > 0)
                        shelfSlots.Add(new ShelfSlotRecord(s.ShelfId, s.SlotIndex, s.ItemId, s.Quantity));
                }
            }

            var backroomCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (saveData.Inventory?.BackroomCounts != null)
            {
                foreach (var entry in saveData.Inventory.BackroomCounts)
                {
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.Key) && entry.Value > 0)
                        backroomCounts[entry.Key] = entry.Value;
                }
            }

            var impulseSlots = new List<ImpulseRackSlotRecord>();
            if (saveData.Inventory?.ImpulseRackSlots != null)
            {
                foreach (var s in saveData.Inventory.ImpulseRackSlots)
                {
                    if (s != null && !string.IsNullOrWhiteSpace(s.ItemId) && s.Quantity > 0)
                        impulseSlots.Add(new ImpulseRackSlotRecord(s.SlotIndex, s.ItemId, s.Quantity));
                }
            }

            var pendingOrders = new Dictionary<string, int>(StringComparer.Ordinal);
            if (saveData.Inventory?.PendingOrders != null)
            {
                foreach (var entry in saveData.Inventory.PendingOrders)
                {
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.Key) && entry.Value > 0)
                        pendingOrders[entry.Key] = entry.Value;
                }
            }

            var reportHistory = new List<DailyFinancialReportRecord>();
            if (saveData.FinancialReportHistory != null)
            {
                foreach (var r in saveData.FinancialReportHistory)
                {
                    if (r == null) continue;
                    reportHistory.Add(new DailyFinancialReportRecord(
                        r.Day,
                        SaveDataFormat.ParseDecimalOrDefault(r.CoreServiceRevenue),
                        SaveDataFormat.ParseDecimalOrDefault(r.AncillaryRevenue),
                        SaveDataFormat.ParseDecimalOrDefault(r.TargetGrossRevenue),
                        SaveDataFormat.ParseDecimalOrDefault(r.StockProcurementExpenses),
                        SaveDataFormat.ParseDecimalOrDefault(r.UpgradeAndFixtureExpenses),
                        SaveDataFormat.ParseDecimalOrDefault(r.SabotageAndFineExpenses),
                        SaveDataFormat.ParseDecimalOrDefault(r.NetProfit),
                        r.CompletedSalesCount,
                        r.CompletedRepairsCount,
                        r.XpEarned,
                        SaveDataFormat.ParseDecimalOrDefault(r.EndingBalance),
                        SaveDataFormat.ParseDecimalOrDefault(r.EndingCreditDebt)));
                }
            }

            var furnitureLayout = new List<PlacedFurnitureRecord>();
            if (saveData.PlacedFurnitureLayout != null)
            {
                foreach (var f in saveData.PlacedFurnitureLayout)
                {
                    if (f != null && !string.IsNullOrWhiteSpace(f.FurnitureId))
                    {
                        furnitureLayout.Add(new PlacedFurnitureRecord(
                            f.InstanceId,
                            f.FurnitureId,
                            f.GridX,
                            f.GridZ,
                            f.RotationDegrees,
                            f.PosX,
                            f.PosY,
                            f.PosZ));
                    }
                }
            }

            progression.LoadState(
                saveData.Progression?.UnlockedUpgrades,
                saveData.Progression?.SeatingExpansions ?? 0,
                saveData.BuyoutComplete,
                saveData.Progression?.SkipGuidedPrompts ?? false,
                tutorialFlags,
                installedHead,
                spareHeads,
                shelfSlots,
                backroomCounts,
                impulseSlots,
                pendingOrders,
                reportHistory,
                furnitureLayout,
                saveData.Progression?.LifetimePerfectFitCount ?? 0,
                saveData.Progression?.SeenOnboardingTips);
        }

        private static TestinaHead ParseTestinaHead(TestinaHeadSaveData dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.HeadType))
                return null;

            if (!Enum.TryParse<TestinaType>(dto.HeadType, out var headType))
                headType = TestinaType.Steel;

            return new TestinaHead(headType, dto.UsesRemaining);
        }
    }
}
