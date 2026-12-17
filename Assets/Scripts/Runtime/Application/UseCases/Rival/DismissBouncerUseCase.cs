using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    /// <summary>
    /// Dismisses LuxOptic Corp's Sidewalk Promoter either by paying the Shady Contact fee ($100.00)
    /// via the Laptop Hub or by completing 3 Super Deal checkouts while active (GDD Section 8).
    /// </summary>
    public class DismissBouncerUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public DismissBouncerUseCase(
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null)
        {
            _rivalRepository = rivalRepository;
            _walletRepository = walletRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result Execute()
        {
            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();

            if (!rival.Attacks.HasSidewalkPromoter)
            {
                return Result.Failure("No LuxOptic Corp Sidewalk Promoter is currently active outside the shop.");
            }

            decimal fee = IncomingAttackStatus.SHADY_CONTACT_PROMOTER_FEE;
            if (!wallet.CanAfford(fee))
            {
                return Result.Failure($"Insufficient funds to pay Shady Contact. Fee: ${fee:F2}, Available: ${wallet.Balance:F2}.");
            }

            var debitRes = wallet.Debit(fee, TransactionType.SabotageDeployment, "Shady Contact fee to dismiss Sidewalk Promoter");
            if (debitRes.IsFailure) return debitRes;

            rival.Attacks.DismissPromoter();
            _audioPort?.PlayCue(SoundCueId.BouncerLeave);

            _walletRepository.SaveWallet(wallet);
            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            _eventBus?.Publish(new BouncerDismissedDomainEvent(fee, dismissedBySuperDeals: false));

            wallet.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success();
        }

        /// <summary>
        /// Tracks a Super Deal checkout while the Sidewalk Promoter is active.
        /// Returns Result.Success(true) when the 3rd Super Deal dismisses the Promoter with zero cash fee.
        /// </summary>
        public Result<bool> RecordSuperDealCheckout()
        {
            var rival = _rivalRepository.GetRivalShop();
            if (rival == null)
                return Result.Failure<bool>("Rival shop aggregate not found.");

            if (!rival.Attacks.HasSidewalkPromoter)
                return Result.Success(false);

            bool dismissed = rival.Attacks.RecordSuperDealCheckout();
            _rivalRepository.SaveRivalShop(rival);

            if (dismissed)
            {
                _audioPort?.PlayCue(SoundCueId.BouncerLeave);
                _eventBus?.Publish(new BouncerDismissedDomainEvent(0m, dismissedBySuperDeals: true));
            }

            return Result.Success(dismissed);
        }
    }
}
