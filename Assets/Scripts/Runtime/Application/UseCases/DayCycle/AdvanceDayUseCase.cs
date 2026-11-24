using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.DayCycle
{
    public class AdvanceDayUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;

        public AdvanceDayUseCase(IDayCycleRepository dayCycleRepository, IDomainEventBus eventBus)
        {
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
        }

        public Result Execute()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null)
                return Result.Failure("Day cycle instance not found.");

            var result = dayCycle.AdvanceToNextDay();
            if (result.IsFailure)
                return result;

            _dayCycleRepository.SaveDayCycle(dayCycle);

            foreach (var domainEvent in dayCycle.DomainEvents)
            {
                _eventBus?.Publish(domainEvent);
            }
            dayCycle.ClearDomainEvents();

            return Result.Success();
        }
    }
}

