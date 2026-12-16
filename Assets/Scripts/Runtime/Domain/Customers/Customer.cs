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

        public bool IsFinished => CurrentState == CustomerStateId.ExitSatisfied || CurrentState == CustomerStateId.ExitAngry;
        public bool IsWaitingForGlasses => CurrentState == CustomerStateId.WaitingForGlasses;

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
        /// Executes the Pre-Service Price Sensitivity Gate at the Front Desk before service begins (GDD Section 6).
        /// </summary>
        public PriceSensitivityCategory EvaluatePriceAtDesk(decimal framePrice, decimal lensPrice, decimal accessoryPrice, ICatalogProvider catalogProvider = null)
        {
            // Determine baseline suggested retail Psug for ordered products
            decimal suggestedTotal = 0m;
            if (!string.IsNullOrEmpty(OrderRequest.FrameItemId) && TryGetCatalogItem(OrderRequest.FrameItemId, catalogProvider, out var frameItem))
                suggestedTotal += frameItem.SuggestedRetail;

            if (!string.IsNullOrEmpty(OrderRequest.LensItemId) && TryGetCatalogItem(OrderRequest.LensItemId, catalogProvider, out var lensItem))
                suggestedTotal += lensItem.SuggestedRetail;

            if (!string.IsNullOrEmpty(OrderRequest.ImpulseAccessoryId) && TryGetCatalogItem(OrderRequest.ImpulseAccessoryId, catalogProvider, out var accItem))
                suggestedTotal += accItem.SuggestedRetail;

            // Actual player prices
            QuotedPriceTotal = framePrice + lensPrice + accessoryPrice;

            // Calculate customer max budget using archetype multiplier
            CustomerBudgetMax = suggestedTotal * Archetype.BudgetMultiplierMax;

            PriceSensitivityCategory sensitivity;
            if (QuotedPriceTotal > CustomerBudgetMax)
            {
                sensitivity = PriceSensitivityCategory.OverBudget;
            }
            else if (QuotedPriceTotal < 0.90m * suggestedTotal)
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

            // Apply GDD v3.0 immediate patience/reaction effects
            switch (sensitivity)
            {
                case PriceSensitivityCategory.SuperDeal:
                    Patience.AddPatience(15f); // +15 patience restored
                    break;
                case PriceSensitivityCategory.AcceptedMarkup:
                    Patience.ApplyPercentagePenalty(0.15f); // -15% instant patience penalty
                    break;
                case PriceSensitivityCategory.OverBudget:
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

