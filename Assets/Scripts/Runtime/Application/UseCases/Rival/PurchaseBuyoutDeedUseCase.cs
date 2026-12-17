using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class BuyoutPurchaseResult
    {
        public decimal PricePaid { get; }
        public bool BuyoutComplete { get; }
        public string Message { get; }

        public BuyoutPurchaseResult(decimal pricePaid, bool buyoutComplete, string message)
        {
            PricePaid = pricePaid;
            BuyoutComplete = buyoutComplete;
            Message = message;
        }
    }

    /// <summary>
    /// Executes the $10,000.00 Commercial Buyout Deed via the Laptop Hub per Master GDD §§1, 9, 13, 20.13.
    /// Requires Reputation Level 6, LuxOptic Corp Vitality == 0%, and !BuyoutComplete.
    /// </summary>
    public class PurchaseBuyoutDeedUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;
        private readonly IShopProgressionRepository _progressionRepository;

        public PurchaseBuyoutDeedUseCase(
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus = null,
            IAudioPort audioPort = null,
            IShopProgressionRepository progressionRepository = null)
        {
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _eventBus = eventBus;
            _audioPort = audioPort;
            _progressionRepository = progressionRepository;
        }

        public Result<BuyoutPurchaseResult> Execute()
        {
            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            if (rival == null || wallet == null || rep == null)
                return Result.Failure<BuyoutPurchaseResult>("Rival, wallet, or reputation aggregate not found.");

            if (rival.BuyoutComplete)
                return Result.Failure<BuyoutPurchaseResult>("Commercial Buyout Deed has already been purchased.");

            if (rep.CurrentLevel < RivalShop.COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL)
            {
                return Result.Failure<BuyoutPurchaseResult>(
                    $"Commercial Buyout requires Reputation Level {RivalShop.COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL} (Current: {rep.CurrentLevel}).");
            }

            if (rival.Vitality > 0.0f)
            {
                return Result.Failure<BuyoutPurchaseResult>(
                    $"Commercial Buyout requires LuxOptic Corp Vitality to be 0% (Current: {rival.Vitality:F1}%).");
            }

            decimal price = RivalShop.COMMERCIAL_BUYOUT_PRICE;
            if (!wallet.CanAfford(price))
            {
                return Result.Failure<BuyoutPurchaseResult>(
                    $"Insufficient funds for Commercial Buyout Deed. Cost: ${price:F2}, Wallet: ${wallet.Balance:F2}.");
            }

            var debitRes = wallet.Debit(price, TransactionType.CommercialBuyoutDeed, "Commercial Buyout Deed purchase");
            if (debitRes.IsFailure)
                return Result.Failure<BuyoutPurchaseResult>(debitRes.Error);

            var acquireRes = rival.AcquireShop(price, rep.CurrentLevel);
            if (acquireRes.IsFailure)
                return Result.Failure<BuyoutPurchaseResult>(acquireRes.Error);

            _audioPort?.PlayCue(SoundCueId.SabotageSuccess);

            _walletRepository.SaveWallet(wallet);
            _rivalRepository.SaveRivalShop(rival);

            if (_progressionRepository != null)
            {
                var progression = _progressionRepository.GetProgression();
                if (progression != null)
                {
                    progression.SetBuyoutComplete(true);
                    _progressionRepository.SaveProgression(progression);
                }
            }

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            wallet.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success(new BuyoutPurchaseResult(
                price,
                rival.BuyoutComplete,
                "Commercial Buyout Deed acquired! LuxOptic Corp permanently annexed."));
        }
    }
}
