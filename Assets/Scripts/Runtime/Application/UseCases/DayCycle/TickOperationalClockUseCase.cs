using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.DayCycle
{
    public class TickOperationalClockUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly ICustomerRepository _customerRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IWorkbenchSafetyService _workbenchSafetyService;
        private readonly IInventoryService _inventoryService;
        private readonly IAudioPort _audioPort;
        private readonly TickCustomerPatienceUseCase _tickPatienceUseCase;
        private readonly IRivalShopRepository _rivalRepository;

        public TickOperationalClockUseCase(
            IDayCycleRepository dayCycleRepository,
            IDomainEventBus eventBus,
            ICustomerRepository customerRepository = null,
            IReputationRepository reputationRepository = null,
            IWorkbenchSafetyService workbenchSafetyService = null,
            IInventoryService inventoryService = null,
            IAudioPort audioPort = null,
            TickCustomerPatienceUseCase tickPatienceUseCase = null,
            IRivalShopRepository rivalRepository = null)
        {
            _dayCycleRepository = dayCycleRepository;
            _eventBus = eventBus;
            _customerRepository = customerRepository;
            _reputationRepository = reputationRepository;
            _workbenchSafetyService = workbenchSafetyService;
            _inventoryService = inventoryService;
            _audioPort = audioPort;
            _tickPatienceUseCase = tickPatienceUseCase;
            _rivalRepository = rivalRepository;
        }

        public void Execute(float deltaTime, int activeCustomerCount)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || dayCycle.IsPaused || !dayCycle.IsOpen || deltaTime <= 0f)
                return;

            bool wasGraceActive = dayCycle.IsGraceWindowActive;
            dayCycle.Tick(deltaTime, activeCustomerCount);

            if (!wasGraceActive && dayCycle.IsGraceWindowActive)
            {
                _audioPort?.PlayCue(SoundCueId.ClosingBell);
            }

            if (dayCycle.CurrentPhase == DayPhase.Night)
            {
                PerformCloseCleanupAndDeferredLevelUp();
                if (dayCycle.LastCloseWasForcedCutoff)
                {
                    _audioPort?.PlayCue(SoundCueId.ClosingBell);
                }
            }

            _dayCycleRepository.SaveDayCycle(dayCycle);

            foreach (var domainEvent in dayCycle.DomainEvents)
            {
                _eventBus?.Publish(domainEvent);
            }
            dayCycle.ClearDomainEvents();
        }

        private void PerformCloseCleanupAndDeferredLevelUp()
        {
            // 1. Force remaining unfinished customers to ExitWalkout (-15 XP once each)
            if (_tickPatienceUseCase != null)
            {
                _tickPatienceUseCase.ForceClosingWalkouts(DayPhase.Open);
            }
            else if (_customerRepository != null)
            {
                var activeCustomers = _customerRepository.GetActiveCustomers();
                var repForWalkouts = _reputationRepository?.GetReputationEngine();
                bool anyWalkout = false;

                if (activeCustomers != null)
                {
                    for (int i = 0; i < activeCustomers.Count; i++)
                    {
                        var customer = activeCustomers[i];
                        if (customer == null || customer.IsFinished)
                            continue;

                        if (customer.ForceClosingWalkout())
                        {
                            anyWalkout = true;
                            if (customer.TryMarkWalkoutPenaltyApplied())
                            {
                                repForWalkouts?.RecordAngryWalkout("Forced closing at 540s", DayPhase.Open);
                            }

                            foreach (var ev in customer.DomainEvents)
                            {
                                _eventBus?.Publish(ev);
                            }
                            customer.ClearDomainEvents();
                        }
                    }
                }

                if (repForWalkouts != null && anyWalkout)
                {
                    _reputationRepository.SaveReputationEngine(repForWalkouts);
                }
            }

            // 2. Return unfinished station items / reserved order stock back to storage
            if (_workbenchSafetyService != null)
            {
                _workbenchSafetyService.EjectActiveSlotsToShelves();
            }
            else if (_inventoryService != null)
            {
                _inventoryService.ReleaseAllReservedOrdersToStorage(out _, out _);
            }

            // 3. Dismiss any active Sidewalk Promoter when Open Shop Phase ends (GDD §20.6)
            if (_rivalRepository != null)
            {
                var rival = _rivalRepository.GetRivalShop();
                if (rival != null && rival.Attacks.HasSidewalkPromoter)
                {
                    rival.Attacks.DismissPromoter();
                    _rivalRepository.SaveRivalShop(rival);
                }
            }

            // 4. Apply Night-deferred reputation level-up (Decision D8)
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
        }
    }
}

