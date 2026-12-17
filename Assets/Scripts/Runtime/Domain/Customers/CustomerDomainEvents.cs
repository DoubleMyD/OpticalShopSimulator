using System;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Explicit FSM States + 4 Distinct Exit States for Customer AI matching GDD Section 6.
    /// </summary>
    public enum CustomerStateId
    {
        Spawned,
        LobbyQueuing,
        AtFrontDesk,
        AtSnellenExam,
        WaitingForRepair,
        WaitingForGlasses,
        AtCheckoutRegister,
        ExitSatisfied,
        ExitNeutral,
        ExitAngry,
        ExitWalkout
    }

    public class CustomerStateChangedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public CustomerStateId PreviousState { get; }
        public CustomerStateId NewState { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public CustomerStateChangedDomainEvent(Guid customerId, CustomerStateId previousState, CustomerStateId newState)
        {
            CustomerId = customerId;
            PreviousState = previousState;
            NewState = newState;
        }
    }

    public class CustomerPriceEvaluatedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public PriceSensitivityCategory Sensitivity { get; }
        public decimal TotalQuotedPrice { get; }
        public decimal BudgetMax { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public CustomerPriceEvaluatedDomainEvent(Guid customerId, PriceSensitivityCategory sensitivity, decimal totalQuotedPrice, decimal budgetMax)
        {
            CustomerId = customerId;
            Sensitivity = sensitivity;
            TotalQuotedPrice = totalQuotedPrice;
            BudgetMax = budgetMax;
        }
    }

    public class CustomerPatienceDepletedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public CustomerStateId StateAtDepletion { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public CustomerPatienceDepletedDomainEvent(Guid customerId, CustomerStateId stateAtDepletion)
        {
            CustomerId = customerId;
            StateAtDepletion = stateAtDepletion;
        }
    }

    public class CustomerServedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public decimal TotalPaid { get; }
        public decimal TipPaid { get; }
        public bool IsPerfectFit { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public CustomerServedDomainEvent(Guid customerId, decimal totalPaid, decimal tipPaid, bool isPerfectFit)
        {
            CustomerId = customerId;
            TotalPaid = totalPaid;
            TipPaid = tipPaid;
            IsPerfectFit = isPerfectFit;
        }
    }

    public class CustomerExitedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public CustomerStateId ExitState { get; }
        public string Reason { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public CustomerExitedDomainEvent(Guid customerId, CustomerStateId exitState, string reason)
        {
            CustomerId = customerId;
            ExitState = exitState;
            Reason = reason ?? string.Empty;
        }
    }
}

