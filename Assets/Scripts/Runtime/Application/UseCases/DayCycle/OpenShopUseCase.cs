using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.DayCycle
{
    public class OpenShopUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;
        private readonly IReputationRepository _reputationRepository;

        public OpenShopUseCase(
            IDayCycleRepository dayCycleRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null,
            IReputationRepository reputationRepository = null)
        {
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
            _reputationRepository = reputationRepository;
        }

        public Result Execute()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null)
                return Result.Failure("Day cycle instance not found.");

            if (_reputationRepository != null)
            {
                var rep = _reputationRepository.GetReputationEngine();
                dayCycle.SnapshotOpenReputationLevel(rep?.CurrentLevel ?? 1);
            }

            var result = dayCycle.TransitionToOpen();
            if (result.IsFailure)
                return result;

            _dayCycleRepository.SaveDayCycle(dayCycle);

            foreach (var domainEvent in dayCycle.DomainEvents)
            {
                _eventBus?.Publish(domainEvent);
            }
            dayCycle.ClearDomainEvents();

            _audioPort?.PlayCue(SoundCueId.DoorBellChime);

            return Result.Success();
        }
    }
}

