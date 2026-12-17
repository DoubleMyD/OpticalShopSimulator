using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Customers
{
    public class TransitionCustomerStateUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IReputationRepository _reputationRepository;
        private readonly ICatalogProvider _catalogProvider;

        public TransitionCustomerStateUseCase(
            ICustomerRepository customerRepository,
            IDomainEventBus eventBus,
            IReputationRepository reputationRepository = null,
            ICatalogProvider catalogProvider = null)
        {
            _customerRepository = customerRepository;
            _eventBus = eventBus;
            _reputationRepository = reputationRepository;
            _catalogProvider = catalogProvider;
        }

        public Result Execute(Guid customerId, CustomerStateId nextState)
        {
            var customer = _customerRepository.GetCustomerById(customerId);
            if (customer == null)
                return Result.Failure($"Customer '{customerId}' not found.");

            var result = customer.TransitionTo(nextState);
            if (result.IsFailure)
                return result;

            PublishAndClearEvents(customer);
            return Result.Success();
        }

        /// <summary>
        /// Moves a customer into FrontDeskOrderState and generates an optical order from unlocked in-stock SKUs.
        /// If either frame or lens has zero unlocked in-stock SKUs, transitions to ExitNeutralState (0 XP, Lost Sale).
        /// Returns true when the customer can proceed to service, false when lost to ExitNeutralState.
        /// </summary>
        public Result<bool> ExecuteEnterFrontDesk(
            Guid customerId,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            IReadOnlyDictionary<string, int> onHandStock,
            DayPhase currentPhase = DayPhase.Open)
        {
            Func<string, int> lookup = onHandStock == null
                ? null
                : (Func<string, int>)(id => onHandStock.TryGetValue(id, out int qty) ? qty : 0);

            return ExecuteEnterFrontDesk(customerId, snapshottedRepLevel, randomProvider, lookup, currentPhase);
        }

        public Result<bool> ExecuteEnterFrontDesk(
            Guid customerId,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            Func<string, int> getOnHandStock,
            DayPhase currentPhase = DayPhase.Open)
        {
            var customer = _customerRepository.GetCustomerById(customerId);
            if (customer == null)
                return Result<bool>.Failure($"Customer '{customerId}' not found.");

            if (customer.IsFinished)
                return Result<bool>.Failure($"Customer '{customerId}' is already in terminal state '{customer.CurrentState}'.");

            bool orderReady = customer.TryGenerateOpticalOrderAtFrontDesk(
                snapshottedRepLevel,
                randomProvider,
                getOnHandStock,
                _catalogProvider);

            if (!orderReady && customer.CurrentState == CustomerStateId.ExitNeutral)
            {
                var reputation = _reputationRepository?.GetReputationEngine();
                if (reputation != null)
                {
                    reputation.RecordOutOfStock(currentPhase);
                    _reputationRepository.SaveReputationEngine(reputation);
                }
            }

            PublishAndClearEvents(customer);
            return Result<bool>.Success(orderReady);
        }

        /// <summary>
        /// Transitions a customer to ExitAngryState (-5 XP) after a 2nd-strike repair failure (GDD §§3, 7.3).
        /// </summary>
        public Result ExecuteFailedRepairExit(Guid customerId, DayPhase currentPhase = DayPhase.Open)
        {
            var customer = _customerRepository.GetCustomerById(customerId);
            if (customer == null)
                return Result.Failure($"Customer '{customerId}' not found.");

            var result = customer.ExitFailedRepair("Failed repair (2nd strike)");
            if (result.IsFailure)
                return result;

            var reputation = _reputationRepository?.GetReputationEngine();
            if (reputation != null)
            {
                reputation.RecordRepairJob(customer.OrderRequest.RepairTask, success: false, currentPhase: currentPhase);
                _reputationRepository.SaveReputationEngine(reputation);
            }

            PublishAndClearEvents(customer);
            return Result.Success();
        }

        private void PublishAndClearEvents(Customer customer)
        {
            if (customer == null || customer.DomainEvents.Count == 0)
                return;

            var eventsToPublish = new List<IDomainEvent>(customer.DomainEvents);
            customer.ClearDomainEvents();
            for (int i = 0; i < eventsToPublish.Count; i++)
            {
                _eventBus?.Publish(eventsToPublish[i]);
            }
        }
    }
}
