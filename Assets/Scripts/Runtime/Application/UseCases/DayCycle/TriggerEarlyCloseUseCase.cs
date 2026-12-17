using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;

namespace OpticalShop.Application.UseCases.DayCycle
{
    /// <summary>
    /// Executes [T] Early Close during DayPhase.Open once the full Baseline Roster
    /// (minus Promoter-suppressed entries) has spawned and zero customers or station interactions remain
    /// (Master GDD §§2, 5, 17 D1/D8).
    /// Pure C# application service.
    /// </summary>
    public class TriggerEarlyCloseUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IReputationRepository _reputationRepository;
        private readonly IAudioPort _audioPort;
        private readonly IRivalShopRepository _rivalRepository;

        public TriggerEarlyCloseUseCase(
            IDayCycleRepository dayCycleRepository,
            IDomainEventBus eventBus,
            IReputationRepository reputationRepository = null,
            IAudioPort audioPort = null,
            IRivalShopRepository rivalRepository = null)
        {
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
            _reputationRepository = reputationRepository;
            _audioPort = audioPort;
            _rivalRepository = rivalRepository;
        }

        public bool CanExecute(
            bool isRosterFullySpawned,
            int activeCustomerCount,
            int exteriorQueueCount = 0,
            bool isStationInteractionActive = false)
        {
            var dayCycle = _dayCycleRepository?.GetDayCycle();
            return dayCycle != null && dayCycle.CanTriggerEarlyClose(
                isRosterFullySpawned,
                activeCustomerCount,
                exteriorQueueCount,
                isStationInteractionActive);
        }

        public Result Execute(
            bool isRosterFullySpawned,
            int activeCustomerCount,
            int exteriorQueueCount = 0,
            bool isStationInteractionActive = false)
        {
            var dayCycle = _dayCycleRepository?.GetDayCycle();
            if (dayCycle == null)
                return Result.Failure("Day cycle instance not found.");

            var result = dayCycle.TryEarlyClose(
                isRosterFullySpawned,
                activeCustomerCount,
                exteriorQueueCount,
                isStationInteractionActive);
            if (result.IsFailure)
                return result;

            _dayCycleRepository.SaveDayCycle(dayCycle);

            // Dismiss any lingering Sidewalk Promoter when Open Shop Phase ends (GDD §20.6)
            if (_rivalRepository != null)
            {
                var rival = _rivalRepository.GetRivalShop();
                if (rival != null && rival.Attacks.HasSidewalkPromoter)
                {
                    rival.Attacks.DismissPromoter();
                    _rivalRepository.SaveRivalShop(rival);
                }
            }

            // Apply Night-deferred reputation level-up (Decision D8)
            var reputation = _reputationRepository?.GetReputationEngine();
            if (reputation != null)
            {
                if (reputation.ApplyDeferredLevelUp())
                {
                    _reputationRepository.SaveReputationEngine(reputation);
                }

                foreach (var ev in reputation.DomainEvents)
                {
                    _eventBus?.Publish(ev);
                }
                reputation.ClearDomainEvents();
            }

            foreach (var domainEvent in dayCycle.DomainEvents)
            {
                _eventBus?.Publish(domainEvent);
            }
            dayCycle.ClearDomainEvents();

            _audioPort?.PlayCue(SoundCueId.ClosingBell);

            return Result.Success();
        }
    }
}
