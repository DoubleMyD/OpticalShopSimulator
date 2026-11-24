using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    /// <summary>
    /// Dismisses a rival bouncer blocking the storefront by paying the Shady Contact fee ($150.00)
    /// via the Laptop Hub per GDD Section 8.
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

            if (!rival.Attacks.HasRivalBouncer)
            {
                return Result.Failure("No rival bouncer is currently stationed outside the shop.");
            }

            decimal fee = IncomingAttackStatus.SHADY_CONTACT_BOUNCER_FEE;
            if (!wallet.CanAfford(fee))
            {
                return Result.Failure($"Insufficient funds to pay Shady Contact. Fee: ${fee:F2}, Available: ${wallet.Balance:F2}.");
            }

            var debitRes = wallet.Debit(fee, TransactionType.SabotageDeployment, "Shady Contact fee to dismiss rival bouncer");
            if (debitRes.IsFailure) return debitRes;

            rival.Attacks.DismissBouncer();
            _audioPort?.PlayCue(SoundCueId.BouncerLeave);

            _walletRepository.SaveWallet(wallet);
            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            _eventBus?.Publish(new BouncerDismissedDomainEvent(fee));

            wallet.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success();
        }
    }
}
