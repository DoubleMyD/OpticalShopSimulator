using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    /// <summary>
    /// Decision D26: Authorizes a one-time night sabotage prank node via the Laptop Hub.
    /// Sets transient in-memory authorization for the current Night Phase without debiting cash
    /// or marking permanent completion.
    /// </summary>
    public class AuthorizeNightSabotageUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;

        public AuthorizeNightSabotageUseCase(
            IRivalShopRepository rivalRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus = null)
        {
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _eventBus = eventBus;
        }

        public Result Execute(SabotageType sabotageType)
        {
            var rival = _rivalRepository.GetRivalShop();
            var rep = _reputationRepository.GetReputationEngine();
            if (rival == null || rep == null)
                return Result.Failure("Rival shop or reputation aggregate not found.");

            var result = rival.AuthorizeSabotageTonight(sabotageType, rep.CurrentLevel);
            if (result.IsFailure)
                return result;

            _rivalRepository.SaveRivalShop(rival);
            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();
            return Result.Success();
        }

        public Result Abort(SabotageType sabotageType, string reason = "Sabotage attempt cancelled")
        {
            var rival = _rivalRepository.GetRivalShop();
            if (rival == null)
                return Result.Failure("Rival shop aggregate not found.");

            rival.AbortSabotageAttempt(sabotageType, reason);
            _rivalRepository.SaveRivalShop(rival);
            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();
            return Result.Success();
        }
    }
}
