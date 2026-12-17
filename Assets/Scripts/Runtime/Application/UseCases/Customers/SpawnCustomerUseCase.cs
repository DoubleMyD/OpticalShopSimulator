using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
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
        private readonly ICatalogProvider _catalogProvider;
        private readonly ShopCapacityTracker _capacityTracker;

        public SpawnCustomerUseCase(
            ICustomerRepository customerRepository,
            IReputationRepository reputationRepository,
            IDayCycleRepository dayCycleRepository,
            IDomainEventBus eventBus,
            IRandomProvider randomProvider = null,
            ICatalogProvider catalogProvider = null,
            ShopCapacityTracker capacityTracker = null)
        {
            _customerRepository = customerRepository;
            _reputationRepository = reputationRepository;
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
            _randomProvider = randomProvider ?? new DefaultRandomProvider();
            _catalogProvider = catalogProvider;
            _capacityTracker = capacityTracker;
        }

        public Result<Customer> Execute()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || !dayCycle.IsOpen || dayCycle.IsGraceWindowActive)
                return Result<Customer>.Failure("Customers only spawn during active Open Shop hours before closing grace.");

            int effectiveCap = _capacityTracker?.StoreCap ?? DayCycleAggregate.STORE_CUSTOMER_CAP;
            if (_capacityTracker == null && _customerRepository.ActiveCount >= effectiveCap)
                return Result<Customer>.Failure($"Store hard cap reached ({effectiveCap} customers).");

            var reputation = _reputationRepository.GetReputationEngine();
            int repLevel = reputation?.CurrentLevel ?? 1;

            var customer = CustomerGenerator.GenerateCustomer(repLevel, _randomProvider, _catalogProvider);
            customer.TransitionTo(CustomerStateId.LobbyQueuing);
            _capacityTracker?.RegisterArrival(customer.Id);
            _customerRepository.AddCustomer(customer);

            PublishAndClearEvents(customer);
            return Result<Customer>.Success(customer);
        }

        /// <summary>
        /// Spawns a scheduled roster entry into LobbyQueueState and registers them with ShopCapacityTracker
        /// (admitting up to StoreCap inside, or FIFO exterior queue when inside is full).
        /// </summary>
        public Result<Customer> ExecuteFromRosterEntry(
            ScheduledCustomerEntry entry,
            int snapshottedRepLevel,
            Func<string, int> getOnHandStock = null,
            bool deferOrderUntilFrontDesk = true)
        {
            if (entry == null)
                return Result<Customer>.Failure("Scheduled roster entry cannot be null.");

            var dayCycle = _dayCycleRepository?.GetDayCycle();
            if (dayCycle != null && (!dayCycle.IsOpen || dayCycle.IsGraceWindowActive))
                return Result<Customer>.Failure("Customers only spawn during active Open Shop hours before closing grace.");

            var customer = CustomerGenerator.GenerateFromRosterEntry(
                entry,
                snapshottedRepLevel,
                _randomProvider,
                _catalogProvider,
                getOnHandStock,
                deferOrderUntilFrontDesk);

            customer.TransitionTo(CustomerStateId.LobbyQueuing);
            _capacityTracker?.RegisterArrival(customer.Id);
            _customerRepository.AddCustomer(customer);

            PublishAndClearEvents(customer);
            return Result<Customer>.Success(customer);
        }

        private void PublishAndClearEvents(Customer customer)
        {
            foreach (var ev in customer.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            customer.ClearDomainEvents();
        }
    }
}
