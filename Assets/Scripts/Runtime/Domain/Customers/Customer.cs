using System;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Customer Aggregate Root executing the 7-state FSM, pre-service price checks,
    /// patience depletion, and station handoffs per GDD Section 6.
    /// Pure C# domain model.
    /// </summary>
    public class Customer : Entity<Guid>
    {
        public CustomerArchetype Archetype { get; }
        public CustomerOrderRequest OrderRequest { get; private set; }
        public Prescription Prescription { get; private set; }
        public CustomerPatience Patience { get; }
        public CustomerStateId CurrentState { get; private set; }
        public PriceSensitivityCategory? EvaluatedPriceSensitivity { get; private set; }
        public decimal QuotedPriceTotal { get; private set; }
        public decimal CustomerBudgetMax { get; private set; }
        public bool IsTipEligible { get; private set; } = true;
        public bool IsImpulseEligible { get; private set; } = true;

        public bool IsFinished => CurrentState == CustomerStateId.ExitSatisfied || CurrentState == CustomerStateId.ExitAngry;
        public bool IsWaitingForGlasses => CurrentState == CustomerStateId.WaitingForGlasses;

        public decimal CalculateOpticalPerfectFitTip(decimal baseOpticalServiceTotal, bool isPerfectFit)
        {
            if (!isPerfectFit || !IsTipEligible || baseOpticalServiceTotal <= 0m)
                return 0m;

            return Math.Round(baseOpticalServiceTotal * 0.50m, 2, MidpointRounding.AwayFromZero);
        }

        public float GetImpulsePurchaseChance(bool isPerfectFit)
        {
            if (!IsImpulseEligible)
                return 0f;

            return isPerfectFit ? 0.65f : 0.45f;
        }

        public Customer(
            Guid id,
            CustomerArchetype archetype,
            CustomerOrderRequest orderRequest,
            Prescription baselinePrescription = null) : base(id)
        {
            Archetype = archetype ?? CustomerArchetype.Standard;
            OrderRequest = orderRequest ?? throw new ArgumentNullException(nameof(orderRequest));
            Prescription = baselinePrescription;
            Patience = new CustomerPatience(Archetype.BasePatienceDecayRate);
            CurrentState = CustomerStateId.Spawned;
        }

        /// <summary>
        /// Transitions the customer along the FSM.
        /// </summary>
        public Result TransitionTo(CustomerStateId nextState)
        {
            if (IsFinished)
                return Result.Failure($"Customer {Id} is already in terminal state '{CurrentState}'.");

            if (nextState == CurrentState)
                return Result.Success();

            var prev = CurrentState;
            CurrentState = nextState;

            // Handle posture & freeze transitions
            if (CurrentState == CustomerStateId.AtSnellenExam)
            {
                Patience.SetSeated(true);
            }
            else if (CurrentState != CustomerStateId.WaitingForGlasses && CurrentState != CustomerStateId.LobbyQueuing)
            {
                Patience.SetSeated(false);
            }

            AddDomainEvent(new CustomerStateChangedDomainEvent(Id, prev, CurrentState));
            return Result.Success();
        }

        /// <summary>
        /// Executes the Pre-Service Price Sensitivity Gate at the Front Desk before service begins (GDD Sections 3 &amp; 6).
        /// Evaluates ONLY Frame + Lens P and Psug (impulse accessories are explicitly excluded from BudgetMax).
        /// </summary>
        public PriceSensitivityCategory EvaluatePriceAtDesk(decimal framePrice, decimal lensPrice, decimal accessoryPrice = 0m, ICatalogProvider catalogProvider = null)
        {
            // Determine baseline suggested retail Psug for Frame + Lens only (GDD §6 excludes impulse accessories).
            decimal suggestedTotal = 0m;
            if (!string.IsNullOrEmpty(OrderRequest.FrameItemId) && TryGetCatalogItem(OrderRequest.FrameItemId, catalogProvider, out var frameItem))
                suggestedTotal += frameItem.SuggestedRetail;

            if (!string.IsNullOrEmpty(OrderRequest.LensItemId) && TryGetCatalogItem(OrderRequest.LensItemId, catalogProvider, out var lensItem))
                suggestedTotal += lensItem.SuggestedRetail;

            // Actual player prices for optical order only (impulse accessoryPrice excluded from gate)
            QuotedPriceTotal = framePrice + lensPrice;

            // Calculate customer max budget using archetype multiplier
            CustomerBudgetMax = suggestedTotal * Archetype.BudgetMultiplierMax;

            PriceSensitivityCategory sensitivity;
            if (QuotedPriceTotal > CustomerBudgetMax)
            {
                sensitivity = PriceSensitivityCategory.OverBudget;
            }
            else if (QuotedPriceTotal <= 0.90m * suggestedTotal)
            {
                sensitivity = PriceSensitivityCategory.SuperDeal;
            }
            else if (QuotedPriceTotal <= suggestedTotal)
            {
                sensitivity = PriceSensitivityCategory.FairPrice;
            }
            else
            {
                sensitivity = PriceSensitivityCategory.AcceptedMarkup;
            }

            EvaluatedPriceSensitivity = sensitivity;

            // Apply Master GDD §§3 & 6 immediate patience, tip, and impulse eligibility effects
            switch (sensitivity)
            {
                case PriceSensitivityCategory.SuperDeal:
                    Patience.AddPatience(15f); // +15 patience units restored (capped at 100)
                    IsTipEligible = true;
                    IsImpulseEligible = true;
                    break;
                case PriceSensitivityCategory.FairPrice:
                    IsTipEligible = true;
                    IsImpulseEligible = true;
                    break;
                case PriceSensitivityCategory.AcceptedMarkup:
                    Patience.SubtractPatience(15f); // -15 patience units (floored at 0)
                    IsTipEligible = false;          // Disables Cash Tips (does not remove +15 XP Perfect Fit)
                    IsImpulseEligible = false;      // ImpulseChance = 0%
                    break;
                case PriceSensitivityCategory.OverBudget:
                    IsTipEligible = false;
                    IsImpulseEligible = false;
                    TransitionTo(CustomerStateId.ExitAngry);
                    break;
            }

            AddDomainEvent(new CustomerPriceEvaluatedDomainEvent(Id, sensitivity, QuotedPriceTotal, CustomerBudgetMax));
            return sensitivity;
        }

        private static bool TryGetCatalogItem(string itemId, ICatalogProvider catalogProvider, out ProductItem item)
        {
            return catalogProvider != null
                ? catalogProvider.TryGetItem(itemId, out item)
                : CatalogRegistry.TryGetItem(itemId, out item);
        }

        /// <summary>
        /// Completes the Snellen eye test and updates prescription.
        /// </summary>
        public void CompleteEyeExam(Prescription measuredPrescription)
        {
            Prescription = measuredPrescription;
            TransitionTo(CustomerStateId.WaitingForGlasses);
        }

        /// <summary>
        /// Ticks customer patience for the given frame/duration.
        /// If patience depletes, triggers angry walkout.
        /// </summary>
        public void TickPatience(float deltaTime, bool hasGraffiti, bool hasClutter, bool isPostGrace)
        {
            if (IsFinished) return;

            Patience.Tick(deltaTime, hasGraffiti, hasClutter, isPostGrace);

            if (Patience.IsDepleted)
            {
                AddDomainEvent(new CustomerPatienceDepletedDomainEvent(Id, CurrentState));
                TransitionTo(CustomerStateId.ExitAngry);
            }
        }
    }
}

