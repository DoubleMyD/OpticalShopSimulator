using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.DayCycle
{
    public class TickOperationalClockUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;

        public TickOperationalClockUseCase(IDayCycleRepository dayCycleRepository, IDomainEventBus eventBus)
        {
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
        }

        public void Execute(float deltaTime, int activeCustomerCount)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || !dayCycle.IsOpen) return;

            dayCycle.Tick(deltaTime, activeCustomerCount);
            _dayCycleRepository.SaveDayCycle(dayCycle);

            foreach (var domainEvent in dayCycle.DomainEvents)
            {
                _eventBus?.Publish(domainEvent);
            }
            dayCycle.ClearDomainEvents();
        }
    }
}

