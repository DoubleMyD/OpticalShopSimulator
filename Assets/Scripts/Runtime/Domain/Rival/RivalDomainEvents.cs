using System;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Rival
{
    public class RivalVitalityChangedDomainEvent : IDomainEvent
    {
        public string RivalShopId { get; }
        public float PreviousVitality { get; }
        public float NewVitality { get; }
        public float Delta { get; }
        public string Reason { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public RivalVitalityChangedDomainEvent(string rivalShopId, float previousVitality, float newVitality, float delta, string reason)
        {
            RivalShopId = rivalShopId;
            PreviousVitality = previousVitality;
            NewVitality = newVitality;
            Delta = delta;
            Reason = reason;
        }
    }

    public class RivalStateChangedDomainEvent : IDomainEvent
    {
        public string RivalShopId { get; }
        public RivalVitalityState PreviousState { get; }
        public RivalVitalityState NewState { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public RivalStateChangedDomainEvent(string rivalShopId, RivalVitalityState previousState, RivalVitalityState newState)
        {
            RivalShopId = rivalShopId;
            PreviousState = previousState;
            NewState = newState;
        }
    }

    public class RivalAcquiredDomainEvent : IDomainEvent
    {
        public string RivalShopId { get; }
        public decimal BuyoutPrice { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public RivalAcquiredDomainEvent(string rivalShopId, decimal buyoutPrice)
        {
            RivalShopId = rivalShopId;
            BuyoutPrice = buyoutPrice;
        }
    }

    public class SabotageExecutedDomainEvent : IDomainEvent
    {
        public SabotageType Type { get; }
        public bool Succeeded { get; }
        public bool CaughtByPatrol { get; }
        public decimal BribePaid { get; }
        public int PenaltyXPIssued { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public SabotageExecutedDomainEvent(SabotageType type, bool succeeded, bool caughtByPatrol, decimal bribePaid, int penaltyXPIssued)
        {
            Type = type;
            Succeeded = succeeded;
            CaughtByPatrol = caughtByPatrol;
            BribePaid = bribePaid;
            PenaltyXPIssued = penaltyXPIssued;
        }
    }

    public class IncomingAttackTriggeredDomainEvent : IDomainEvent
    {
        public IncomingAttackType AttackType { get; }
        public string Description { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public IncomingAttackTriggeredDomainEvent(IncomingAttackType attackType, string description)
        {
            AttackType = attackType;
            Description = description;
        }
    }

    public class BouncerDismissedDomainEvent : IDomainEvent
    {
        public decimal FeePaid { get; }
        public bool DismissedBySuperDeals { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public BouncerDismissedDomainEvent(decimal feePaid, bool dismissedBySuperDeals = false)
        {
            FeePaid = feePaid;
            DismissedBySuperDeals = dismissedBySuperDeals;
        }
    }

    public class SabotageAuthorizedDomainEvent : IDomainEvent
    {
        public SabotageType Type { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public SabotageAuthorizedDomainEvent(SabotageType type)
        {
            Type = type;
        }
    }

    public class SabotageAttemptAbortedDomainEvent : IDomainEvent
    {
        public SabotageType Type { get; }
        public string Reason { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public SabotageAttemptAbortedDomainEvent(SabotageType type, string reason)
        {
            Type = type;
            Reason = reason;
        }
    }

    public class GuardCatchDomainEvent : IDomainEvent
    {
        public SabotageType Type { get; }
        public decimal FinePaid { get; }
        public int PenaltyXPIssued { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GuardCatchDomainEvent(SabotageType type, decimal finePaid, int penaltyXPIssued)
        {
            Type = type;
            FinePaid = finePaid;
            PenaltyXPIssued = penaltyXPIssued;
        }
    }

    public class GraffitiCleanedDomainEvent : IDomainEvent
    {
        public int RemainingGraffitiCount { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GraffitiCleanedDomainEvent(int remainingGraffitiCount)
        {
            RemainingGraffitiCount = remainingGraffitiCount;
        }
    }
}
