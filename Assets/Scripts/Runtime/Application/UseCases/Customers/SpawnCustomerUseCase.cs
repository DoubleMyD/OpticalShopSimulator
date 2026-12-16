using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Application.UseCases.Customers
{
    public class SpawnCustomerUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IRandomProvider _randomProvider;

        public SpawnCustomerUseCase(
            ICustomerRepository customerRepository,
            IReputationRepository reputationRepository,
            IDayCycleRepository dayCycleRepository,
            IDomainEventBus eventBus,
            IRandomProvider randomProvider = null)
        {
            _customerRepository = customerRepository;
            _reputationRepository = reputationRepository;
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
            _randomProvider = randomProvider ?? new DefaultRandomProvider();
        }

        public Result<Customer> Execute()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || !dayCycle.IsOpen || dayCycle.IsGraceWindowActive)
                return Result<Customer>.Failure("Customers only spawn during active Open Shop hours before closing grace.");

            // GDD Section 6: Store Hard Cap: Maximum 4 customers active inside concurrently
            if (_customerRepository.ActiveCount >= DayCycleAggregate.STORE_CUSTOMER_CAP)
                return Result<Customer>.Failure($"Store hard cap reached ({DayCycleAggregate.STORE_CUSTOMER_CAP} customers).");

            var reputation = _reputationRepository.GetReputationEngine();
            int repLevel = reputation?.CurrentLevel ?? 1;

            var customer = CustomerGenerator.GenerateCustomer(repLevel, _randomProvider);
            _customerRepository.AddCustomer(customer);

            foreach (var ev in customer.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            customer.ClearDomainEvents();

            return Result<Customer>.Success(customer);
        }
    }
}