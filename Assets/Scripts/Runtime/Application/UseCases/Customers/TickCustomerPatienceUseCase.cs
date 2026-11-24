using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Customers
{
    public class TickCustomerPatienceUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;

        public TickCustomerPatienceUseCase(
            ICustomerRepository customerRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus)
        {
            _customerRepository = customerRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
        }

        public void Execute(
            float deltaTime,
            bool isLensCutterOperating,
            bool hasActiveGraffiti,
            bool hasBoxClutterInLane,
            bool isPostClosingGrace)
        {
            var activeCustomers = _customerRepository.GetActiveCustomers();
            if (activeCustomers == null || activeCustomers.Count == 0) return;

            var reputation = _reputationRepository.GetReputationEngine();

            for (int i = 0; i < activeCustomers.Count; i++)
            {
                var customer = activeCustomers[i];
                if (customer.IsFinished) continue;

                // GDD Section 6: Patience Freeze rule
                // Customer patience is 100% frozen while in WaitingForGlassesState while player operates Lens Cutter
                bool shouldFreeze = customer.IsWaitingForGlasses && isLensCutterOperating;
                customer.Patience.SetFrozen(shouldFreeze);

                customer.TickPatience(deltaTime, hasActiveGraffiti, hasBoxClutterInLane, isPostClosingGrace);

                // If patience depleted and walked out, record angry walkout (-15 XP) per GDD Section 3 & 6
                if (customer.CurrentState == CustomerStateId.ExitAngry && customer.Patience.IsDepleted)
                {
                    reputation?.RecordAngryWalkout("Patience depleted");
                }

                foreach (var ev in customer.DomainEvents)
                {
                    _eventBus?.Publish(ev);
                }
                customer.ClearDomainEvents();
            }

            if (reputation != null)
            {
                _reputationRepository.SaveReputationEngine(reputation);
            }
        }
    }
}

