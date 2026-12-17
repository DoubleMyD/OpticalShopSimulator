using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.DayCycle
{
    public class PhaseChangedDomainEvent : IDomainEvent
    {
        public DayPhase PreviousPhase { get; }
        public DayPhase NewPhase { get; }
        public int DayNumber { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public PhaseChangedDomainEvent(DayPhase previousPhase, DayPhase newPhase, int dayNumber)
        {
            PreviousPhase = previousPhase;
            NewPhase = newPhase;
            DayNumber = dayNumber;
        }
    }

    public class DayAdvancedDomainEvent : IDomainEvent
    {
        public int CompletedDay { get; }
        public int NewDay { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public DayAdvancedDomainEvent(int completedDay, int newDay)
        {
            CompletedDay = completedDay;
            NewDay = newDay;
        }
    }

    public class ClosingGraceStartedDomainEvent : IDomainEvent
    {
        public float GraceDurationSeconds { get; }
        public int DayNumber { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public ClosingGraceStartedDomainEvent(float graceDurationSeconds, int dayNumber)
        {
            GraceDurationSeconds = graceDurationSeconds;
            DayNumber = dayNumber;
        }
    }

    public class OperationalClockTickedDomainEvent : IDomainEvent
    {
        public float TimerRemaining { get; }
        public float NormalizedProgress { get; }
        public bool IsInGraceWindow { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public OperationalClockTickedDomainEvent(float timerRemaining, float normalizedProgress, bool isInGraceWindow)
        {
            TimerRemaining = timerRemaining;
            NormalizedProgress = normalizedProgress;
            IsInGraceWindow = isInGraceWindow;
        }
    }

    public class EarlyCloseTriggeredDomainEvent : IDomainEvent
    {
        public int DayNumber { get; }
        public float RemainingSecondsSkipped { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public EarlyCloseTriggeredDomainEvent(int dayNumber, float remainingSecondsSkipped)
        {
            DayNumber = dayNumber;
            RemainingSecondsSkipped = remainingSecondsSkipped;
        }
    }

    public class ForcedCloseTriggeredDomainEvent : IDomainEvent
    {
        public int DayNumber { get; }
        public int RemainingCustomerCount { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public ForcedCloseTriggeredDomainEvent(int dayNumber, int remainingCustomerCount)
        {
            DayNumber = dayNumber;
            RemainingCustomerCount = remainingCustomerCount;
        }
    }

    public class GamePauseChangedDomainEvent : IDomainEvent
    {
        public bool IsPaused { get; }
        public DayPhase CurrentPhase { get; }
        public int DayNumber { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GamePauseChangedDomainEvent(bool isPaused, DayPhase currentPhase, int dayNumber)
        {
            IsPaused = isPaused;
            CurrentPhase = currentPhase;
            DayNumber = dayNumber;
        }
    }
}

