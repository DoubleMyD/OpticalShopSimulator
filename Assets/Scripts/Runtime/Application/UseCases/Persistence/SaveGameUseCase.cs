using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.UseCases.Persistence
{
    /// <summary>
    /// Coordinates full atomic game persistence per GDD Section 12 & 15.3.
    /// Triggered when the player sleeps in the Office Bed during the Night Phase.
    /// Guarantees the Workbench Safety Rule by clearing active Lens Cutter slots to storage shelves
    /// before serializing multi-subsystem states.
    /// Pure C# application service.
    /// </summary>
    public class SaveGameUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IPricingRepository _pricingRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWorkbenchSafetyService _workbenchSafetyService;
        private readonly ISaveStoragePort _storagePort;
        private readonly IJsonSerializerPort _serializerPort;
        private readonly IDomainEventBus _eventBus;

        public SaveGameUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IPricingRepository pricingRepository,
            IRivalShopRepository rivalRepository,
            IWorkbenchSafetyService workbenchSafetyService,
            ISaveStoragePort storagePort,
            IJsonSerializerPort serializerPort,
            IDomainEventBus eventBus)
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
        }

        public Result<SaveSlotMetadata> Execute(string slotKey = "save_slot_01")
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                return Result.Failure<SaveSlotMetadata>("Slot key cannot be empty.");

            // 1. Enforce Lens Cutter Workbench Safety Rule (GDD Section 12)
            int clearedLenses = 0;
            int clearedFrames = 0;
            if (_workbenchSafetyService != null)
            {
                var safetyResult = _workbenchSafetyService.EjectActiveSlotsToShelves();
                clearedLenses = safetyResult.ClearedLenses;
                clearedFrames = safetyResult.ClearedFrames;
            }

            // 2. Fetch current domain states
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();
            var pricing = _pricingRepository.GetPricingMatrix();
            var rival = _rivalRepository.GetRivalShop();

            // 3. Assemble GameStateSaveData DTO
            var saveData = new GameStateSaveData
            {
                SchemaVersion = 1,
                SaveSlotKey = slotKey,
                SavedTimestampUtc = DateTime.UtcNow,
                DayCycle = new DayCycleSaveData
                {
                    CurrentDay = dayCycle.CurrentDay,
                    CurrentPhase = dayCycle.CurrentPhase.ToString(),
                    OperationalTimerRemaining = dayCycle.OperationalTimerRemaining,
                    ClosingGraceTimerRemaining = dayCycle.ClosingGraceTimerRemaining
                },
                Wallet = new WalletSaveData
                {
                    Balance = wallet.Balance,
                    Transactions = new List<WalletTransactionSaveData>()
                },
                Reputation = new ReputationSaveData
                {
                    CurrentXP = reputation.CurrentXP,
                    CurrentLevel = reputation.CurrentLevel
                },
                Pricing = new PricingSaveData
                {
                    CustomPrices = new List<ProductPriceSaveData>()
                },
                RivalShop = new RivalShopSaveData
                {
                    Id = rival.Id,
                    ShopName = rival.ShopName,
                    Vitality = rival.Vitality,
                    State = rival.State.ToString(),
                    IsAcquired = rival.IsAcquired,
                    HasGraffiti = rival.Attacks.HasGraffiti,
                    GraffitiCount = rival.Attacks.GraffitiCount,
                    HasRivalBouncer = rival.Attacks.HasRivalBouncer
                },
                WorkbenchSafety = new WorkbenchSafetySaveData
                {
                    ClearedLensCount = clearedLenses,
                    ClearedFrameCount = clearedFrames,
                    SafetyResetPerformed = true
                }
            };

            // Map Wallet transactions (most recent 50)
            int txStart = Math.Max(0, wallet.History.Count - 50);
            for (int i = txStart; i < wallet.History.Count; i++)
            {
                var tx = wallet.History[i];
                saveData.Wallet.Transactions.Add(new WalletTransactionSaveData
                {
                    TransactionId = tx.TransactionId.ToString(),
                    TimestampUtc = tx.TimestampUtc,
                    Amount = tx.Amount,
                    Type = tx.Type.ToString(),
                    Description = tx.Description,
                    BalanceAfter = tx.BalanceAfter
                });
            }

            // Map custom pricing
            foreach (var kvp in pricing.PlayerPrices)
            {
                saveData.Pricing.CustomPrices.Add(new ProductPriceSaveData
                {
                    ProductId = kvp.Key,
                    RetailPrice = kvp.Value
                });
            }

            // 4. Serialize to JSON
            string json;
            try
            {
                json = _serializerPort.Serialize(saveData);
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
                $"Giorno {dayCycle.CurrentDay} - Livello {reputation.CurrentLevel}",
                dayCycle.CurrentDay,
                wallet.Balance,
                reputation.CurrentLevel,
                reputation.CurrentXP,
                saveData.SavedTimestampUtc
            );

            _eventBus?.Publish(new GameSavedDomainEvent(slotKey, dayCycle.CurrentDay, clearedLenses + clearedFrames));

            return Result.Success(metadata);
        }
    }
}
