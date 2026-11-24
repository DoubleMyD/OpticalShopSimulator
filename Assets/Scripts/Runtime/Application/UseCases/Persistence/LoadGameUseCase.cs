using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.UseCases.Persistence
{
    /// <summary>
    /// Restores full multi-subsystem game state from atomic JSON save storage.
    /// Rehydrates domain entities and updates repositories.
    /// Pure C# application service.
    /// </summary>
    public class LoadGameUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IPricingRepository _pricingRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly ISaveStoragePort _storagePort;
        private readonly IJsonSerializerPort _serializerPort;
        private readonly IDomainEventBus _eventBus;

        public LoadGameUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IPricingRepository pricingRepository,
            IRivalShopRepository rivalRepository,
            ISaveStoragePort storagePort,
            IJsonSerializerPort serializerPort,
            IDomainEventBus eventBus)
        {
            _dayCycleRepository = dayCycleRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _pricingRepository = pricingRepository;
            _rivalRepository = rivalRepository;
            _storagePort = storagePort;
            _serializerPort = serializerPort;
            _eventBus = eventBus;
        }

        public Result<SaveSlotMetadata> Execute(string slotKey = "save_slot_01")
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                return Result.Failure<SaveSlotMetadata>("Slot key cannot be empty.");

            if (!_storagePort.Exists(slotKey))
                return Result.Failure<SaveSlotMetadata>($"Save slot '{slotKey}' does not exist.");

            // 1. Read JSON from disk
            string json;
            try
            {
                json = _storagePort.Load(slotKey);
            }
            catch (Exception ex)
            {
                return Result.Failure<SaveSlotMetadata>($"Failed to read save slot '{slotKey}': {ex.Message}");
            }

            // 2. Deserialize
            GameStateSaveData saveData;
            try
            {
                saveData = _serializerPort.Deserialize<GameStateSaveData>(json);
            }
            catch (Exception ex)
            {
                return Result.Failure<SaveSlotMetadata>($"Failed to parse save data JSON: {ex.Message}");
            }

            if (saveData == null)
                return Result.Failure<SaveSlotMetadata>("Parsed save data was null.");

            // 3. Rehydrate Domain Entities
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (!Enum.TryParse<DayPhase>(saveData.DayCycle.CurrentPhase, out var phase))
            {
                phase = DayPhase.Morning;
            }
            bool isGrace = saveData.DayCycle.ClosingGraceTimerRemaining > 0f && saveData.DayCycle.OperationalTimerRemaining <= 0f;
            dayCycle.LoadState(
                saveData.DayCycle.CurrentDay,
                phase,
                saveData.DayCycle.OperationalTimerRemaining,
                isGrace,
                saveData.DayCycle.ClosingGraceTimerRemaining
            );

            var wallet = _walletRepository.GetWallet();
            wallet.LoadBalance(saveData.Wallet.Balance);

            var reputation = _reputationRepository.GetReputationEngine();
            reputation.LoadXP(saveData.Reputation.CurrentXP);

            var pricing = _pricingRepository.GetPricingMatrix();
            var pricesDict = new Dictionary<string, decimal>();
            if (saveData.Pricing?.CustomPrices != null)
            {
                foreach (var cp in saveData.Pricing.CustomPrices)
                {
                    if (!string.IsNullOrEmpty(cp.ProductId))
                    {
                        pricesDict[cp.ProductId] = cp.RetailPrice;
                    }
                }
            }
            pricing.LoadPrices(pricesDict);

            var rival = _rivalRepository.GetRivalShop();
            if (saveData.RivalShop != null)
            {
                rival.LoadState(
                    saveData.RivalShop.Vitality,
                    saveData.RivalShop.IsAcquired,
                    saveData.RivalShop.HasGraffiti,
                    saveData.RivalShop.GraffitiCount,
                    saveData.RivalShop.HasRivalBouncer
                );
            }

            // 4. Save rehydrated entities to repositories
            _dayCycleRepository.SaveDayCycle(dayCycle);
            _walletRepository.SaveWallet(wallet);
            _reputationRepository.SaveReputationEngine(reputation);
            _pricingRepository.SavePricingMatrix(pricing);
            _rivalRepository.SaveRivalShop(rival);

            // 5. Build Metadata & Dispatch Event
            var metadata = new SaveSlotMetadata(
                slotKey,
                $"Giorno {dayCycle.CurrentDay} - Livello {reputation.CurrentLevel}",
                dayCycle.CurrentDay,
                wallet.Balance,
                reputation.CurrentLevel,
                reputation.CurrentXP,
                saveData.SavedTimestampUtc
            );

            _eventBus?.Publish(new GameLoadedDomainEvent(slotKey, dayCycle.CurrentDay, wallet.Balance, reputation.CurrentLevel));

            return Result.Success(metadata);
        }
    }
}
