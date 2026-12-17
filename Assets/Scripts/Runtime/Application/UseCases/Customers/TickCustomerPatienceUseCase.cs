using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.Customers
{
    public class TickCustomerPatienceUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IDayCycleRepository _dayCycleRepository;

        public TickCustomerPatienceUseCase(
            ICustomerRepository customerRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            IDayCycleRepository dayCycleRepository = null)
        {
            _customerRepository = customerRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _dayCycleRepository = dayCycleRepository;
        }

        public void Execute(
            float deltaTime,
            bool isLensCutterOperating,
            bool hasActiveGraffiti,
            bool hasBoxClutterInLane,
            bool isPostClosingGrace)
        {
            if (deltaTime <= 0f) return;

            var dayCycle = _dayCycleRepository?.GetDayCycle();
            if (dayCycle != null && dayCycle.IsPaused) return;

            var activeCustomers = _customerRepository.GetActiveCustomers();
            if (activeCustomers == null || activeCustomers.Count == 0) return;

            var reputation = _reputationRepository?.GetReputationEngine();

            for (int i = 0; i < activeCustomers.Count; i++)
            {
                var customer = activeCustomers[i];
                if (customer.IsFinished) continue;

                // GDD Section 6: Cutter interaction freeze overrides all modifiers to 0
                // ONLY for WaitingForGlassesState customers.
                customer.TickPatience(
                    deltaTime,
                    isLensCutterOperating,
                    hasActiveGraffiti,
                    hasBoxClutterInLane,
                    isPostClosingGrace);

                // GDD Section 3 & 6: ExitWalkout (-15 XP) applied once per customer
                if (customer.CurrentState == CustomerStateId.ExitWalkout && customer.TryMarkWalkoutPenaltyApplied())
                {
                    reputation?.RecordAngryWalkout("Patience depleted");
                }

                PublishAndClearEvents(customer);
            }

            if (reputation != null)
            {
                _reputationRepository.SaveReputationEngine(reputation);
            }
        }

        /// <summary>
        /// Forces any remaining unfinished customers to walk out at the 540s hard closing cutoff,
        /// applying the -15 XP walkout penalty at most once per customer (GDD §§3, 6).
        /// </summary>
        public int ForceClosingWalkouts(DayPhase currentPhase = DayPhase.Open)
        {
            var activeCustomers = _customerRepository.GetActiveCustomers();
            if (activeCustomers == null || activeCustomers.Count == 0) return 0;

            var reputation = _reputationRepository?.GetReputationEngine();
            int walkoutCount = 0;

            for (int i = 0; i < activeCustomers.Count; i++)
            {
                var customer = activeCustomers[i];
                if (customer.IsFinished) continue;

                if (customer.ForceClosingWalkout())
                {
                    walkoutCount++;
                    if (customer.TryMarkWalkoutPenaltyApplied())
                    {
                        reputation?.RecordAngryWalkout("Forced closing at 540s", currentPhase);
                    }
                    PublishAndClearEvents(customer);
                }
            }

            if (reputation != null && walkoutCount > 0)
            {
                _reputationRepository.SaveReputationEngine(reputation);
            }

            return walkoutCount;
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
