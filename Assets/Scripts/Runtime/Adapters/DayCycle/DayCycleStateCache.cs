using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

namespace OpticalShop.Adapters.DayCycleLoop
{
    /// <summary>
    /// Main-scene read surface for the clean DayCycle aggregate (wayfinder 05).
    /// Subscribes to the domain-event bus and caches phase/day/timer/progress so
    /// legacy code (DoorSignStation, OfficeBedStation, ClockPhaseBridge) reads the
    /// clean state instead of the retired PhaseManager singleton.
    ///
    /// The cached values are a snapshot; callers wanting a live value should read
    /// GameCompositionRoot.Instance.DayCycleRepository.GetDayCycle() directly.
    /// This exists for the read-only visual/prompt paths that just want "is it Open?".
    /// </summary>
    public class DayCycleStateCache : MonoBehaviour
    {
        public DayPhase CurrentPhase { get; private set; } = DayPhase.Morning;
        public int CurrentDay { get; private set; } = 1;
        public float TimerRemaining { get; private set; } = float.PositiveInfinity;
        public float NormalizedProgress { get; private set; }

        private bool _subscribed;

        private void Awake()
        {
            // Seed from the repository if GCR already initialized (scene order is not guaranteed).
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle != null)
            {
                CurrentPhase = dayCycle.CurrentPhase;
                CurrentDay = dayCycle.CurrentDay;
                TimerRemaining = dayCycle.OperationalTimerRemaining;
                NormalizedProgress = dayCycle.NormalizedOpenProgress;
            }
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus != null && _subscribed)
            {
                eventBus.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
                eventBus.Unsubscribe<OperationalClockTickedDomainEvent>(OnClockTicked);
                eventBus.Unsubscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
                _subscribed = false;
            }
        }

        private void Update()
        {
            // Bus is created in GCR.Awake(); retry subscription until it exists.
            TrySubscribe();
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus == null) return;

            eventBus.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            eventBus.Subscribe<OperationalClockTickedDomainEvent>(OnClockTicked);
            eventBus.Subscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            _subscribed = true;
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            CurrentPhase = evt.NewPhase;
            CurrentDay = evt.DayNumber;

            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle != null)
            {
                TimerRemaining = dayCycle.OperationalTimerRemaining;
                NormalizedProgress = dayCycle.NormalizedOpenProgress;
            }
        }

        private void OnClockTicked(OperationalClockTickedDomainEvent evt)
        {
            TimerRemaining = evt.TimerRemaining;
            NormalizedProgress = evt.NormalizedProgress;
        }

        private void OnDayAdvanced(DayAdvancedDomainEvent evt)
        {
            CurrentDay = evt.NewDay;
        }
    }
}