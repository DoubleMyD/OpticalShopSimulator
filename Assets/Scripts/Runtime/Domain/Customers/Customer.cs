using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Customer Aggregate Root executing the FSM, pre-service price gate,
    /// stock-checked order generation, patience depletion, and 4 distinct exit states per GDD Section 6.
    /// Pure C# domain model.
    /// </summary>
    public class Customer : Entity<Guid>
    {
        public CustomerArchetype Archetype { get; }
        public CustomerOrderRequest OrderRequest { get; private set; }
        public Prescription Prescription { get; private set; }
        public CompletedRepairResult CompletedRepair { get; private set; }
        public CustomerPatience Patience { get; }
        public CustomerStateId CurrentState { get; private set; }
        public PriceSensitivityCategory? EvaluatedPriceSensitivity { get; private set; }
        public decimal QuotedPriceTotal { get; private set; }
        public decimal CustomerBudgetMax { get; private set; }
        public bool IsTipEligible { get; private set; } = true;
        public bool IsImpulseEligible { get; private set; } = true;
        public bool HasWalkoutPenaltyApplied { get; private set; }

        public bool IsFinished =>
            CurrentState == CustomerStateId.ExitSatisfied
            || CurrentState == CustomerStateId.ExitNeutral
            || CurrentState == CustomerStateId.ExitAngry
            || CurrentState == CustomerStateId.ExitWalkout;

        public bool IsWaitingForGlasses => CurrentState == CustomerStateId.WaitingForGlasses;
        public bool IsWaitingForRepair => CurrentState == CustomerStateId.WaitingForRepair;
        public bool IsRepairCustomer => OrderRequest.IsRepair;
        public bool IsActiveRepairCustomer => IsRepairCustomer && !IsFinished;

        public decimal CalculateOpticalPerfectFitTip(decimal baseOpticalServiceTotal, bool isPerfectFit)
        {
            if (!isPerfectFit || !IsTipEligible || baseOpticalServiceTotal <= 0m)
                return 0m;

            return Math.Round(baseOpticalServiceTotal * 0.50m, 2, MidpointRounding.AwayFromZero);
        }

        public float GetImpulsePurchaseChance(bool isPerfectFit)
        {
            if (!IsImpulseEligible || OrderRequest.ImpulseOverride == ImpulseOverrideMode.Disabled)
                return 0f;

            if (OrderRequest.ImpulseOverride == ImpulseOverrideMode.GuaranteedIfInStock)
                return 1.0f;

            if (OrderRequest.IsRepair)
                return 0.45f;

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
            IsImpulseEligible = OrderRequest.ImpulseOverride != ImpulseOverrideMode.Disabled;
        }

        /// <summary>
        /// Transitions the customer along the FSM.
        /// </summary>
        public Result TransitionTo(CustomerStateId nextState)
        {
            return TransitionToInternal(nextState, exitReason: null);
        }

        private Result TransitionToInternal(CustomerStateId nextState, string exitReason)
        {
            if (IsFinished)
                return Result.Failure($"Customer {Id} is already in terminal state '{CurrentState}'.");

            if (nextState == CurrentState)
                return Result.Success();

            var prev = CurrentState;
            CurrentState = nextState;

            bool isSeatedState = CurrentState == CustomerStateId.AtSnellenExam
                              || CurrentState == CustomerStateId.WaitingForRepair
                              || CurrentState == CustomerStateId.WaitingForGlasses;
            Patience.SetSeated(isSeatedState);

            // Cutter interaction freeze applies strictly to WaitingForGlassesState (GDD §6)
            if (CurrentState != CustomerStateId.WaitingForGlasses)
            {
                Patience.SetFrozen(false);
            }

            AddDomainEvent(new CustomerStateChangedDomainEvent(Id, prev, CurrentState));

            if (IsFinished)
            {
                AddDomainEvent(new CustomerExitedDomainEvent(Id, CurrentState, exitReason ?? CurrentState.ToString()));
            }

            return Result.Success();
        }

        /// <summary>
        /// Generates the optical order (frame + lens SKUs) when entering FrontDeskOrderState
        /// filtered to unlocked SKUs with &gt;= 1 unit on hand (GDD §§6, 20.2, D9).
        /// Transitions to ExitNeutralState (0 XP, Lost Sale) if either frame or lens has 0 unlocked in-stock SKUs.
        /// </summary>
        public bool TryGenerateOpticalOrderAtFrontDesk(
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            IReadOnlyDictionary<string, int> onHandStock,
            ICatalogProvider catalogProvider = null)
        {
            Func<string, int> stockLookup = onHandStock == null
                ? null
                : (Func<string, int>)(id => onHandStock.TryGetValue(id, out int qty) ? qty : 0);

            return TryGenerateOpticalOrderAtFrontDesk(snapshottedRepLevel, randomProvider, stockLookup, catalogProvider);
        }

        /// <summary>
        /// Generates the optical order (frame + lens SKUs) when entering FrontDeskOrderState
        /// filtered to unlocked SKUs with &gt;= 1 unit on hand (GDD §§6, 20.2, D9).
        /// Transitions to ExitNeutralState (0 XP, Lost Sale) if either frame or lens has 0 unlocked in-stock SKUs.
        /// </summary>
        public bool TryGenerateOpticalOrderAtFrontDesk(
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            Func<string, int> getOnHandStock,
            ICatalogProvider catalogProvider = null)
        {
            if (IsFinished)
                return false;

            if (CurrentState != CustomerStateId.AtFrontDesk)
            {
                var moveResult = TransitionTo(CustomerStateId.AtFrontDesk);
                if (moveResult.IsFailure)
                    return false;
            }

            if (OrderRequest.IsRepair)
                return true;

            if (OrderRequest.HasGeneratedOpticalOrder)
            {
                if (getOnHandStock != null &&
                    (getOnHandStock(OrderRequest.FrameItemId) <= 0 || getOnHandStock(OrderRequest.LensItemId) <= 0))
                {
                    ExitOutOfStock("Requested optical SKU out of stock");
                    return false;
                }

                if (Prescription == null && randomProvider != null)
                {
                    Prescription = CustomerGenerator.RollBaselinePrescription(
                        snapshottedRepLevel,
                        OrderRequest.ForceSphereOnlyExam,
                        randomProvider);
                }

                return true;
            }

            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            if (!CustomerGenerator.TryRollOpticalSkus(
                    Archetype.Type,
                    snapshottedRepLevel,
                    randomProvider,
                    catalogProvider,
                    getOnHandStock,
                    out string frameId,
                    out string lensId))
            {
                ExitOutOfStock("No eligible unlocked in-stock frame or lens SKU");
                return false;
            }

            OrderRequest = OrderRequest.WithOpticalSkus(frameId, lensId);
            if (Prescription == null)
            {
                Prescription = CustomerGenerator.RollBaselinePrescription(
                    snapshottedRepLevel,
                    OrderRequest.ForceSphereOnlyExam,
                    randomProvider);
            }

            return true;
        }

        /// <summary>
        /// Executes the Pre-Service Price Sensitivity Gate at the Front Desk before service begins (GDD Sections 3 &amp; 6).
        /// Evaluates ONLY Frame + Lens P and Psug (impulse accessories are explicitly excluded from BudgetMax).
        /// Repair jobs bypass this price gate; Day 1 scripted C2/C3 force Fair Price regardless of Price Matrix edits.
        /// </summary>
        public PriceSensitivityCategory EvaluatePriceAtDesk(decimal framePrice, decimal lensPrice, decimal accessoryPrice = 0m, ICatalogProvider catalogProvider = null)
        {
            if (OrderRequest.IsRepair)
            {
                EvaluatedPriceSensitivity = PriceSensitivityCategory.FairPrice;
                QuotedPriceTotal = 0m;
                CustomerBudgetMax = 0m;
                IsTipEligible = true;
                IsImpulseEligible = OrderRequest.ImpulseOverride != ImpulseOverrideMode.Disabled;
                AddDomainEvent(new CustomerPriceEvaluatedDomainEvent(Id, PriceSensitivityCategory.FairPrice, 0m, 0m));
                return PriceSensitivityCategory.FairPrice;
            }

            decimal suggestedTotal = 0m;
            if (!string.IsNullOrEmpty(OrderRequest.FrameItemId) && TryGetCatalogItem(OrderRequest.FrameItemId, catalogProvider, out var frameItem))
                suggestedTotal += frameItem.SuggestedRetail;

            if (!string.IsNullOrEmpty(OrderRequest.LensItemId) && TryGetCatalogItem(OrderRequest.LensItemId, catalogProvider, out var lensItem))
                suggestedTotal += lensItem.SuggestedRetail;

            CustomerBudgetMax = suggestedTotal * Archetype.BudgetMultiplierMax;

            if (OrderRequest.ForceFairPrice)
            {
                QuotedPriceTotal = suggestedTotal;
                EvaluatedPriceSensitivity = PriceSensitivityCategory.FairPrice;
                IsTipEligible = true;
                IsImpulseEligible = OrderRequest.ImpulseOverride != ImpulseOverrideMode.Disabled;
                AddDomainEvent(new CustomerPriceEvaluatedDomainEvent(Id, PriceSensitivityCategory.FairPrice, QuotedPriceTotal, CustomerBudgetMax));
                return PriceSensitivityCategory.FairPrice;
            }

            // Actual player prices for optical order only (impulse accessoryPrice excluded from gate)
            QuotedPriceTotal = framePrice + lensPrice;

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
                    IsImpulseEligible = OrderRequest.ImpulseOverride != ImpulseOverrideMode.Disabled;
                    break;
                case PriceSensitivityCategory.FairPrice:
                    IsTipEligible = true;
                    IsImpulseEligible = OrderRequest.ImpulseOverride != ImpulseOverrideMode.Disabled;
                    break;
                case PriceSensitivityCategory.AcceptedMarkup:
                    Patience.SubtractPatience(15f); // -15 patience units (floored at 0)
                    IsTipEligible = false;          // Disables Cash Tips (does not remove +15 XP Perfect Fit)
                    IsImpulseEligible = false;      // ImpulseChance = 0%
                    break;
                case PriceSensitivityCategory.OverBudget:
                    IsTipEligible = false;
                    IsImpulseEligible = false;
                    TransitionToInternal(CustomerStateId.ExitAngry, "Over budget price rejection");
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
        /// Attaches the completed repair ticket and transitions the customer to Checkout Register.
        /// </summary>
        public Result RecordCompletedRepair(RepairBenchSession completedSession)
        {
            if (completedSession == null || !completedSession.IsSuccess)
                return Result.Failure("Completed repair session is required.");

            return RecordCompletedRepair(completedSession.ToCompletedTicket());
        }

        /// <summary>
        /// Attaches a completed repair ticket and transitions the customer to Checkout Register.
        /// </summary>
        public Result RecordCompletedRepair(CompletedRepairResult ticket)
        {
            if (ticket == null)
                return Result.Failure("Completed repair ticket cannot be null.");

            if (IsFinished)
                return Result.Failure($"Customer {Id} is already in terminal state '{CurrentState}'.");

            CompletedRepair = ticket;
            return TransitionTo(CustomerStateId.AtCheckoutRegister);
        }

        /// <summary>
        /// Ticks customer patience for the given duration with explicit Lens Cutter freeze state.
        /// Transitions depleted customers to ExitWalkoutState.
        /// </summary>
        public void TickPatience(
            float deltaTime,
            bool isLensCutterOperating,
            bool hasGraffiti,
            bool hasBlockedLanes,
            bool isClosingGrace)
        {
            if (IsFinished || CurrentState == CustomerStateId.AtCheckoutRegister || deltaTime <= 0f)
                return;

            Patience.SetFrozen(CurrentState == CustomerStateId.WaitingForGlasses && isLensCutterOperating);
            Patience.Tick(deltaTime, hasGraffiti, hasBlockedLanes, isClosingGrace);

            if (Patience.IsDepleted)
            {
                TriggerWalkout("Patience depleted");
            }
        }

        /// <summary>
        /// Ticks customer patience for the given frame/duration.
        /// If patience depletes, triggers walkout (ExitWalkoutState).
        /// </summary>
        public void TickPatience(float deltaTime, bool hasGraffiti, bool hasClutter, bool isPostGrace)
        {
            if (IsFinished || CurrentState == CustomerStateId.AtCheckoutRegister || deltaTime <= 0f)
                return;

            if (CurrentState != CustomerStateId.WaitingForGlasses)
            {
                Patience.SetFrozen(false);
            }

            Patience.Tick(deltaTime, hasGraffiti, hasClutter, isPostGrace);

            if (Patience.IsDepleted)
            {
                TriggerWalkout("Patience depleted");
            }
        }

        public bool TriggerWalkout(string reason = "Patience depleted")
        {
            if (IsFinished)
                return false;

            AddDomainEvent(new CustomerPatienceDepletedDomainEvent(Id, CurrentState));
            TransitionToInternal(CustomerStateId.ExitWalkout, reason);
            return true;
        }

        public bool ForceClosingWalkout()
        {
            return TriggerWalkout("Forced closing at 540s");
        }

        public Result ExitOutOfStock(string reason = "Out of stock")
        {
            return TransitionToInternal(CustomerStateId.ExitNeutral, reason);
        }

        public Result ExitFailedRepair(string reason = "Failed repair (2nd strike)")
        {
            return TransitionToInternal(CustomerStateId.ExitAngry, reason);
        }

        /// <summary>
        /// Marks the -15 XP walkout penalty as applied at most once per customer (GDD §3).
        /// </summary>
        public bool TryMarkWalkoutPenaltyApplied()
        {
            if (CurrentState != CustomerStateId.ExitWalkout || HasWalkoutPenaltyApplied)
                return false;

            HasWalkoutPenaltyApplied = true;
            return true;
        }
    }
}
