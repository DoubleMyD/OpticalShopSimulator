using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.DayCycle
{
    /// <summary>
    /// Aggregate Root managing the Macro Day Cycle, phase transitions,
    /// operational countdown, and closing grace window per GDD Section 2 and Decision D1.
    /// Pure C# domain model.
    /// </summary>
    public class DayCycle : Entity<string>, ISimulationTickable
    {
        public const float DEFAULT_OPEN_DURATION_SECONDS = 480f; // 8 minutes (GDD Section 2)
        public const float CLOSING_GRACE_DURATION_SECONDS = 60f; // 60 seconds (GDD Section 6 & D19)
        public const int STORE_CUSTOMER_CAP = 4;                 // Max 4 concurrent customers (GDD Section 6)

        public int CurrentDay { get; private set; }
        public DayPhase CurrentPhase { get; private set; }
        public float OperationalTimerRemaining { get; private set; }
        public float OpenDurationConfigured { get; private set; }
        public float ClosingGraceTimerRemaining { get; private set; }
        public bool IsGraceWindowActive { get; private set; }

        public bool IsOpen => CurrentPhase == DayPhase.Open;
        public bool IsMorning => CurrentPhase == DayPhase.Morning;
        public bool IsNight => CurrentPhase == DayPhase.Night;

        public float NormalizedOpenProgress
        {
            get
            {
                if (CurrentPhase == DayPhase.Morning) return 0f;
                if (CurrentPhase == DayPhase.Night) return 1f;
                if (OpenDurationConfigured <= 0f) return 1f;
                return Math.Max(0f, Math.Min(1f, 1f - (OperationalTimerRemaining / OpenDurationConfigured)));
            }
        }

        public DayCycle(int initialDay = 1, float openDuration = DEFAULT_OPEN_DURATION_SECONDS)
            : base("singleton_day_cycle")
        {
            CurrentDay = Math.Max(1, initialDay);
            OpenDurationConfigured = openDuration > 0f ? openDuration : DEFAULT_OPEN_DURATION_SECONDS;
            CurrentPhase = DayPhase.Morning;
            OperationalTimerRemaining = OpenDurationConfigured;
            ClosingGraceTimerRemaining = CLOSING_GRACE_DURATION_SECONDS;
            IsGraceWindowActive = false;
        }

        /// <summary>
        /// Transitions from Morning to Open Shop phase.
        /// Invoked when the player manually flips the entrance Door Sign to "OPEN".
        /// </summary>
        public Result TransitionToOpen()
        {
            if (CurrentPhase != DayPhase.Morning)
                return Result.Failure($"Cannot open shop from phase '{CurrentPhase}'. Must be in Morning phase.");

            var previous = CurrentPhase;
            CurrentPhase = DayPhase.Open;
            OperationalTimerRemaining = OpenDurationConfigured;
            ClosingGraceTimerRemaining = CLOSING_GRACE_DURATION_SECONDS;
            IsGraceWindowActive = false;

            AddDomainEvent(new PhaseChangedDomainEvent(previous, CurrentPhase, CurrentDay));
            return Result.Success();
        }

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, 0);
        }

        /// <summary>
        /// Ticks the operational timer during the Open phase.
        /// When operational timer reaches 0, triggers the 60s Closing Grace window.
        /// When grace window reaches 0 (or all customers served), transitions to Night.
        /// </summary>
        /// <param name="deltaTime">Time step in seconds.</param>
        /// <param name="activeCustomerCount">Number of customers currently inside the shop.</param>
        public void Tick(float deltaTime, int activeCustomerCount)
        {
            if (CurrentPhase != DayPhase.Open || deltaTime <= 0f)
                return;

            if (!IsGraceWindowActive)
            {
                OperationalTimerRemaining -= deltaTime;
                if (OperationalTimerRemaining <= 0f)
                {
                    OperationalTimerRemaining = 0f;
                    IsGraceWindowActive = true;
                    ClosingGraceTimerRemaining = CLOSING_GRACE_DURATION_SECONDS;
                    AddDomainEvent(new ClosingGraceStartedDomainEvent(ClosingGraceTimerRemaining, CurrentDay));
                }
            }
            else
            {
                // During grace window: countdown or early transition if no customers remain
                ClosingGraceTimerRemaining -= deltaTime;
                if (ClosingGraceTimerRemaining <= 0f || activeCustomerCount <= 0)
                {
                    TransitionToNight();
                    return;
                }
            }

            AddDomainEvent(new OperationalClockTickedDomainEvent(
                IsGraceWindowActive ? ClosingGraceTimerRemaining : OperationalTimerRemaining,
                NormalizedOpenProgress,
                IsGraceWindowActive));
        }

        /// <summary>
        /// Transitions to Night phase, concluding open hours.
        /// </summary>
        public Result TransitionToNight()
        {
            if (CurrentPhase != DayPhase.Open)
                return Result.Failure($"Cannot close shop from phase '{CurrentPhase}'. Must be in Open phase.");

            var previous = CurrentPhase;
            CurrentPhase = DayPhase.Night;
            IsGraceWindowActive = false;
            OperationalTimerRemaining = 0f;
            ClosingGraceTimerRemaining = 0f;

            AddDomainEvent(new PhaseChangedDomainEvent(previous, CurrentPhase, CurrentDay));
            return Result.Success();
        }

        /// <summary>
        /// Advances from Night to the next day's Morning phase.
        /// Invoked when the player sleeps in the Office Bed.
        /// </summary>
        public Result AdvanceToNextDay()
        {
            if (CurrentPhase != DayPhase.Night)
                return Result.Failure($"Cannot advance to next day from phase '{CurrentPhase}'. Must be in Night phase.");

            int completedDay = CurrentDay;
            CurrentDay++;

            var previous = CurrentPhase;
            CurrentPhase = DayPhase.Morning;
            OperationalTimerRemaining = OpenDurationConfigured;
            ClosingGraceTimerRemaining = CLOSING_GRACE_DURATION_SECONDS;
            IsGraceWindowActive = false;

            AddDomainEvent(new DayAdvancedDomainEvent(completedDay, CurrentDay));
            AddDomainEvent(new PhaseChangedDomainEvent(previous, CurrentPhase, CurrentDay));

            return Result.Success();
        }

        /// <summary>
        /// Restores state from persistence.
        /// </summary>
        public void LoadState(int day, DayPhase phase, float timerRemaining, bool isGraceActive, float graceRemaining)
        {
            CurrentDay = Math.Max(1, day);
            CurrentPhase = phase;
            OperationalTimerRemaining = timerRemaining;
            IsGraceWindowActive = isGraceActive;
            ClosingGraceTimerRemaining = graceRemaining;
        }
    }
}

