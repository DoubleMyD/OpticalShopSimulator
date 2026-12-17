using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;
using OpticalShop.Domain.Stations.Snellen;

namespace OpticalShop.Domain.Stations.CashRegister
{
    public enum PaymentChannel
    {
        Cash,
        ContactlessPOS
    }

    /// <summary>
    /// Domain event fired when a checkout session successfully completes (core + ancillary collected).
    /// Pure C# domain event per Master GDD §7.4.
    /// </summary>
    public class SaleCompletedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public decimal SaleAmount { get; }
        public decimal TipAmount { get; }
        public decimal TotalCollected { get; }
        public decimal CoreServiceAmount { get; }
        public decimal AncillaryAmount { get; }
        public PaymentChannel Channel { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public SaleCompletedDomainEvent(
            Guid customerId,
            decimal saleAmount,
            decimal tipAmount,
            decimal totalCollected,
            PaymentChannel channel,
            decimal? coreServiceAmount = null,
            decimal? ancillaryAmount = null)
        {
            CustomerId = customerId;
            SaleAmount = saleAmount;
            TipAmount = tipAmount;
            TotalCollected = totalCollected;
            Channel = channel;
            CoreServiceAmount = coreServiceAmount ?? saleAmount;
            AncillaryAmount = ancillaryAmount ?? tipAmount;
        }
    }

    /// <summary>
    /// Checkout Counter &amp; Cash Register minigame session matching Master GDD §§3, 7.1, 7.4, 10, 17 (D6/D16/D20), 20.9.
    /// Pure C# domain model.
    /// </summary>
    public class CashRegisterSession : IStationSession, ISimulationTickable
    {
        public const int CARD_POS_CHANCE_PERCENT = 30;
        public const int IMPULSE_BASE_CHANCE_PERCENT = 45;
        public const int IMPULSE_PERFECT_OPTICAL_CHANCE_PERCENT = 65;
        public const float POS_APPROVAL_DURATION_SECONDS = 2.0f;

        /// <summary>Exact 8 cash register denominations per GDD §7.4 (no nickels or pennies).</summary>
        public static readonly decimal[] SupportedDenominations =
        {
            50.00m, 20.00m, 10.00m, 5.00m, 1.00m, 0.50m, 0.25m, 0.10m
        };

        private readonly List<decimal> _assembledDenominations = new List<decimal>();

        public bool IsActive { get; private set; }
        public PaymentChannel Channel { get; }
        public bool HasSmartRegister { get; }

        public decimal CoreServiceAmount { get; }
        public decimal ImpulseAmount { get; }
        public string ImpulseItemId { get; }
        public decimal UltrasonicSurcharge { get; }
        public decimal TipAmount { get; }

        public decimal TotalSaleAmount => CoreServiceAmount + ImpulseAmount + UltrasonicSurcharge;
        public decimal AncillaryAmount => TipAmount + ImpulseAmount + UltrasonicSurcharge;
        public decimal TotalDue => TotalSaleAmount + TipAmount;

        public bool IsRepairCheckout { get; }
        public RepairTaskType RepairTaskType { get; }
        public bool IsFirstAttemptPerfectRepair { get; }
        public bool IsPerfectFitOptical { get; }
        public bool IsSloppyFitOptical { get; }
        public bool IsSuperDealOptical { get; }
        public bool IsAcceptedMarkupOptical { get; }
        public bool IsImpulseStockDeducted { get; private set; }

        public decimal CashOfferStep { get; }
        public decimal CashTenderedByCustomer { get; }
        public decimal ChangeDue => Channel == PaymentChannel.Cash
            ? Math.Max(0m, CashTenderedByCustomer - TotalDue)
            : 0m;
        public decimal AssembledChange { get; private set; }
        public IReadOnlyList<decimal> AssembledDenominations => _assembledDenominations.AsReadOnly();

        public bool IsDrawerOpen { get; private set; }
        public bool IsReceiptPrinted { get; private set; }
        public bool IsPosProcessing { get; private set; }
        public bool IsPosApproved { get; private set; }
        public float PosApprovalElapsed { get; private set; }
        public float PosApprovalProgress => Math.Max(0f, Math.Min(1f, PosApprovalElapsed / POS_APPROVAL_DURATION_SECONDS));

        public bool CanPrintReceipt =>
            IsActive &&
            ((Channel == PaymentChannel.ContactlessPOS && !IsPosProcessing) ||
            (IsDrawerOpen && Math.Abs(AssembledChange - ChangeDue) < 0.005m));

        public CashRegisterSession(
            decimal totalSaleAmount,
            decimal tipAmount,
            PaymentChannel channel,
            decimal cashTendered = 0m,
            bool hasSmartRegister = false,
            IRandomProvider randomProvider = null,
            decimal impulseAmount = 0m,
            string impulseItemId = null,
            decimal ultrasonicSurcharge = 0m,
            bool isRepairCheckout = false,
            RepairTaskType repairTaskType = RepairTaskType.LooseScrew,
            bool isFirstAttemptPerfectRepair = false,
            decimal? coreServiceAmountOverride = null,
            bool isPerfectFitOptical = false,
            bool isSloppyFitOptical = false,
            bool isSuperDealOptical = false,
            bool isAcceptedMarkupOptical = false)
        {
            CoreServiceAmount = Math.Max(0m, coreServiceAmountOverride ?? totalSaleAmount);
            ImpulseAmount = Math.Max(0m, impulseAmount);
            ImpulseItemId = impulseItemId;
            UltrasonicSurcharge = Math.Max(0m, ultrasonicSurcharge);
            TipAmount = Math.Max(0m, tipAmount);
            Channel = channel;
            HasSmartRegister = hasSmartRegister;
            IsRepairCheckout = isRepairCheckout;
            RepairTaskType = repairTaskType;
            IsFirstAttemptPerfectRepair = isFirstAttemptPerfectRepair;
            IsPerfectFitOptical = !isRepairCheckout && isPerfectFitOptical && !isSloppyFitOptical;
            IsSloppyFitOptical = !isRepairCheckout && isSloppyFitOptical;
            IsSuperDealOptical = !isRepairCheckout && isSuperDealOptical;
            IsAcceptedMarkupOptical = !isRepairCheckout && isAcceptedMarkupOptical;

            if (channel == PaymentChannel.Cash)
            {
                if (cashTendered > 0m)
                {
                    CashTenderedByCustomer = cashTendered;
                    CashOfferStep = 0m;
                }
                else if (TotalDue > 0m)
                {
                    IRandomProvider rng = randomProvider ?? new DefaultRandomProvider();
                    CashTenderedByCustomer = RollCashOffer(TotalDue, rng, out decimal step);
                    CashOfferStep = step;
                }
                else
                {
                    CashTenderedByCustomer = 0m;
                    CashOfferStep = 0m;
                }
            }
            else
            {
                CashTenderedByCustomer = TotalDue;
                CashOfferStep = 0m;
            }

            AssembledChange = 0m;
            IsDrawerOpen = false;
            IsReceiptPrinted = false;
            IsActive = true;
        }

        public static CashRegisterSession CreateForOpticalCheckout(
            decimal configuredFrameAndLensPrice,
            decimal suggestedFrameAndLensPrice,
            decimal wholesaleFrameAndLensCost,
            bool isSloppyFit,
            bool isPerfectFit,
            bool isTipEligible,
            bool isAcceptedMarkup,
            ImpulseOverrideMode impulseOverride,
            ForcedPaymentMethod forcedPayment,
            IReadOnlyList<ProductItem> stockedImpulseSlots,
            IRandomProvider randomProvider,
            bool hasSmartRegister = false,
            bool isSuperDeal = false)
        {
            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            decimal coreAmount = SnellenExamSession.CalculateCheckoutOpticalPrice(
                configuredFrameAndLensPrice,
                suggestedFrameAndLensPrice,
                wholesaleFrameAndLensCost,
                isSloppyFit);

            decimal tipAmount = (!isSloppyFit && isPerfectFit && isTipEligible && !isAcceptedMarkup && coreAmount > 0m)
                ? Math.Round(coreAmount * 0.50m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            TryRollImpulsePurchase(
                isRepairCustomer: false,
                isPerfectFitOptical: isPerfectFit && !isSloppyFit,
                isAcceptedMarkup: isAcceptedMarkup,
                impulseOverride: impulseOverride,
                stockedImpulseSlots: stockedImpulseSlots,
                randomProvider: randomProvider,
                out ProductItem pickedImpulse);

            PaymentChannel channel = RollPaymentChannel(randomProvider, forcedPayment);

            return new CashRegisterSession(
                totalSaleAmount: coreAmount,
                tipAmount: tipAmount,
                channel: channel,
                cashTendered: 0m,
                hasSmartRegister: hasSmartRegister,
                randomProvider: randomProvider,
                impulseAmount: pickedImpulse?.SuggestedRetail ?? 0m,
                impulseItemId: pickedImpulse?.Id,
                ultrasonicSurcharge: 0m,
                isRepairCheckout: false,
                coreServiceAmountOverride: coreAmount,
                isPerfectFitOptical: isPerfectFit && !isSloppyFit,
                isSloppyFitOptical: isSloppyFit,
                isSuperDealOptical: isSuperDeal,
                isAcceptedMarkupOptical: isAcceptedMarkup);
        }

        public static CashRegisterSession CreateForRepairCheckout(
            RepairBenchSession repairSession,
            ImpulseOverrideMode impulseOverride,
            ForcedPaymentMethod forcedPayment,
            IReadOnlyList<ProductItem> stockedImpulseSlots,
            IRandomProvider randomProvider,
            bool hasSmartRegister = false)
        {
            if (repairSession == null)
                throw new ArgumentNullException(nameof(repairSession));

            return CreateForRepairCheckoutCore(
                repairSession.TaskType,
                repairSession.BaseFeeEarned,
                repairSession.PerfectTipEarned,
                repairSession.UltrasonicSurchargeEarned,
                repairSession.IsPerfectRepair,
                impulseOverride,
                forcedPayment,
                stockedImpulseSlots,
                randomProvider,
                hasSmartRegister);
        }

        public static CashRegisterSession CreateForRepairCheckout(
            CompletedRepairResult repairTicket,
            ImpulseOverrideMode impulseOverride,
            ForcedPaymentMethod forcedPayment,
            IReadOnlyList<ProductItem> stockedImpulseSlots,
            IRandomProvider randomProvider,
            bool hasSmartRegister = false)
        {
            if (repairTicket == null)
                throw new ArgumentNullException(nameof(repairTicket));

            return CreateForRepairCheckoutCore(
                repairTicket.TaskType,
                repairTicket.BaseFee,
                repairTicket.PerfectTip,
                repairTicket.UltrasonicSurcharge,
                repairTicket.IsFirstAttemptBullseye,
                impulseOverride,
                forcedPayment,
                stockedImpulseSlots,
                randomProvider,
                hasSmartRegister);
        }

        private static CashRegisterSession CreateForRepairCheckoutCore(
            RepairTaskType taskType,
            decimal baseFee,
            decimal perfectTip,
            decimal ultrasonicSurcharge,
            bool isFirstAttemptPerfectRepair,
            ImpulseOverrideMode impulseOverride,
            ForcedPaymentMethod forcedPayment,
            IReadOnlyList<ProductItem> stockedImpulseSlots,
            IRandomProvider randomProvider,
            bool hasSmartRegister)
        {
            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            TryRollImpulsePurchase(
                isRepairCustomer: true,
                isPerfectFitOptical: false,
                isAcceptedMarkup: false,
                impulseOverride: impulseOverride,
                stockedImpulseSlots: stockedImpulseSlots,
                randomProvider: randomProvider,
                out ProductItem pickedImpulse);

            PaymentChannel channel = RollPaymentChannel(randomProvider, forcedPayment);

            return new CashRegisterSession(
                totalSaleAmount: baseFee,
                tipAmount: perfectTip,
                channel: channel,
                cashTendered: 0m,
                hasSmartRegister: hasSmartRegister,
                randomProvider: randomProvider,
                impulseAmount: pickedImpulse?.SuggestedRetail ?? 0m,
                impulseItemId: pickedImpulse?.Id,
                ultrasonicSurcharge: ultrasonicSurcharge,
                isRepairCheckout: true,
                repairTaskType: taskType,
                isFirstAttemptPerfectRepair: isFirstAttemptPerfectRepair,
                coreServiceAmountOverride: baseFee);
        }

        /// <summary>
        /// Draws payment method per GDD §§7.4 &amp; 20.9: 30% Card/POS, 70% Cash (honoring Day 1 scripted overrides).
        /// </summary>
        public static PaymentChannel RollPaymentChannel(
            IRandomProvider randomProvider,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None)
        {
            if (forcedPayment == ForcedPaymentMethod.Cash)
                return PaymentChannel.Cash;
            if (forcedPayment == ForcedPaymentMethod.CardPos)
                return PaymentChannel.ContactlessPOS;

            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            return randomProvider.Next(0, 100) < CARD_POS_CHANCE_PERCENT
                ? PaymentChannel.ContactlessPOS
                : PaymentChannel.Cash;
        }

        /// <summary>
        /// Draws cash offer step per GDD §20.9: $10 (50%), $20 (25%), $50 (15%), $100 (10%).
        /// </summary>
        public static decimal RollCashOfferStep(IRandomProvider randomProvider)
        {
            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            int roll = randomProvider.Next(0, 100);
            if (roll < 50) return 10.00m;
            if (roll < 75) return 20.00m;
            if (roll < 90) return 50.00m;
            return 100.00m;
        }

        /// <summary>
        /// Computes A = (floor(T / step) + 1) * step per GDD §20.9 (strictly above total T).
        /// </summary>
        public static decimal CalculateCashOffer(decimal totalDue, decimal step)
        {
            if (totalDue <= 0m) return 0m;
            if (step <= 0m) throw new ArgumentOutOfRangeException(nameof(step));
            return (Math.Floor(totalDue / step) + 1m) * step;
        }

        public static decimal RollCashOffer(decimal totalDue, IRandomProvider randomProvider, out decimal step)
        {
            step = RollCashOfferStep(randomProvider);
            return CalculateCashOffer(totalDue, step);
        }

        /// <summary>
        /// Evaluates and rolls an impulse accessory pickup per GDD §7.4:
        /// 0% on Accepted Markup, empty rack, or Disabled override; 100% on GuaranteedIfInStock;
        /// 65% on Perfect Fit optical; 45% base (Fair/SuperDeal/Sloppy optical or Repair).
        /// Chooses uniformly at random among stocked rack slots.
        /// </summary>
        public static bool TryRollImpulsePurchase(
            bool isRepairCustomer,
            bool isPerfectFitOptical,
            bool isAcceptedMarkup,
            ImpulseOverrideMode impulseOverride,
            IReadOnlyList<ProductItem> stockedImpulseSlots,
            IRandomProvider randomProvider,
            out ProductItem pickedAccessory)
        {
            pickedAccessory = null;

            if (stockedImpulseSlots == null || stockedImpulseSlots.Count == 0)
                return false;

            if (isAcceptedMarkup || impulseOverride == ImpulseOverrideMode.Disabled)
                return false;

            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            int chancePercent = impulseOverride == ImpulseOverrideMode.GuaranteedIfInStock
                ? 100
                : (isRepairCustomer
                    ? IMPULSE_BASE_CHANCE_PERCENT
                    : (isPerfectFitOptical ? IMPULSE_PERFECT_OPTICAL_CHANCE_PERCENT : IMPULSE_BASE_CHANCE_PERCENT));

            if (chancePercent < 100 && randomProvider.Next(0, 100) >= chancePercent)
                return false;

            int index = stockedImpulseSlots.Count == 1 ? 0 : randomProvider.Next(0, stockedImpulseSlots.Count);
            pickedAccessory = stockedImpulseSlots[index];
            return pickedAccessory != null;
        }

        public static bool IsSupportedDenomination(decimal value)
        {
            for (int i = 0; i < SupportedDenominations.Length; i++)
            {
                if (Math.Abs(SupportedDenominations[i] - value) < 0.0001m)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Exact minimum-count change assembly using ONLY {$50, $20, $10, $5, $1, 50¢, 25¢, 10¢} (no nickels or pennies).
        /// Avoids naive greedy failure on 30¢/40¢/80¢/90¢ (e.g., 30¢ = 3x10¢ rather than 25¢ + 5¢).
        /// </summary>
        public static bool TryAssembleExactChange(decimal amount, out IReadOnlyList<decimal> denominations)
        {
            var result = new List<decimal>();
            denominations = result;

            if (amount < 0m)
                return false;

            decimal rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(amount - rounded) > 0.0001m)
                return false;

            int totalCents = (int)Math.Round(rounded * 100m, MidpointRounding.AwayFromZero);
            int dollars = totalCents / 100;
            int cents = totalCents % 100;

            int bestC50 = -1;
            int bestC25 = -1;
            int bestC10 = -1;
            int bestCount = int.MaxValue;

            for (int c50 = 0; c50 <= 1; c50++)
            {
                for (int c25 = 0; c25 <= 3; c25++)
                {
                    int rem = cents - (50 * c50) - (25 * c25);
                    if (rem < 0 || rem % 10 != 0)
                        continue;

                    int c10 = rem / 10;
                    int count = c50 + c25 + c10;
                    if (count < bestCount)
                    {
                        bestCount = count;
                        bestC50 = c50;
                        bestC25 = c25;
                        bestC10 = c10;
                    }
                }
            }

            if (bestC50 < 0)
                return false;

            int[] billValues = { 50, 20, 10, 5, 1 };
            for (int i = 0; i < billValues.Length; i++)
            {
                int bill = billValues[i];
                while (dollars >= bill)
                {
                    result.Add(bill);
                    dollars -= bill;
                }
            }

            for (int i = 0; i < bestC50; i++) result.Add(0.50m);
            for (int i = 0; i < bestC25; i++) result.Add(0.25m);
            for (int i = 0; i < bestC10; i++) result.Add(0.10m);

            return true;
        }

        public void OpenCashDrawer()
        {
            if (Channel == PaymentChannel.Cash)
            {
                IsDrawerOpen = true;
            }
        }

        public void AddChange(decimal denomination)
        {
            if (!IsActive || !IsDrawerOpen || Channel != PaymentChannel.Cash) return;

            for (int i = 0; i < SupportedDenominations.Length; i++)
            {
                if (Math.Abs(SupportedDenominations[i] - denomination) < 0.0001m)
                {
                    _assembledDenominations.Add(SupportedDenominations[i]);
                    AssembledChange = SumAssembled();
                    return;
                }
            }
        }

        public bool TryRemoveLastChange(out decimal removedDenomination)
        {
            removedDenomination = 0m;
            if (!IsActive || !IsDrawerOpen || Channel != PaymentChannel.Cash || _assembledDenominations.Count == 0)
                return false;

            int lastIndex = _assembledDenominations.Count - 1;
            removedDenomination = _assembledDenominations[lastIndex];
            _assembledDenominations.RemoveAt(lastIndex);
            AssembledChange = SumAssembled();
            return true;
        }

        public void RemoveChange(decimal denomination)
        {
            if (!IsActive || !IsDrawerOpen || Channel != PaymentChannel.Cash) return;

            for (int i = _assembledDenominations.Count - 1; i >= 0; i--)
            {
                if (Math.Abs(_assembledDenominations[i] - denomination) < 0.0001m)
                {
                    _assembledDenominations.RemoveAt(i);
                    AssembledChange = SumAssembled();
                    return;
                }
            }
        }

        public void ClearAssembledChange()
        {
            if (!IsActive || Channel != PaymentChannel.Cash) return;
            _assembledDenominations.Clear();
            AssembledChange = 0m;
        }

        /// <summary>
        /// Smart Register one-click exact change assembly per Master GDD §10 &amp; §20.9.
        /// </summary>
        public Result ApplySmartRegisterExactChange()
        {
            if (!IsActive || Channel != PaymentChannel.Cash)
                return Result.Failure("Smart Register only applies to active cash checkouts.");
            if (!HasSmartRegister)
                return Result.Failure("Smart Register upgrade is not installed.");

            OpenCashDrawer();

            if (!TryAssembleExactChange(ChangeDue, out IReadOnlyList<decimal> exactDenominations))
                return Result.Failure($"Exact change ${ChangeDue:F2} cannot be represented with register denominations.");

            _assembledDenominations.Clear();
            _assembledDenominations.AddRange(exactDenominations);
            AssembledChange = SumAssembled();
            return Result.Success();
        }

        private decimal SumAssembled()
        {
            decimal sum = 0m;
            for (int i = 0; i < _assembledDenominations.Count; i++)
            {
                sum += _assembledDenominations[i];
            }
            return Math.Round(sum, 2, MidpointRounding.AwayFromZero);
        }

        public void MarkImpulseStockDeducted()
        {
            IsImpulseStockDeducted = true;
        }

        /// <summary>
        /// Starts the 2-second contactless POS approval timer per GDD §7.4.
        /// </summary>
        public Result StartPosApproval()
        {
            if (!IsActive || Channel != PaymentChannel.ContactlessPOS)
                return Result.Failure("POS approval only applies to active contactless card checkouts.");
            if (IsPosApproved)
                return Result.Success();
            if (IsPosProcessing)
                return Result.Failure("Contactless POS approval is already in progress.");

            IsPosProcessing = true;
            PosApprovalElapsed = 0f;
            return Result.Success();
        }

        /// <summary>
        /// Advances the 2-second contactless POS timer; returns true on the tick it completes approval.
        /// </summary>
        public bool TickPosApproval(float deltaTime)
        {
            if (!IsActive || Channel != PaymentChannel.ContactlessPOS || !IsPosProcessing || deltaTime <= 0f)
                return false;

            PosApprovalElapsed = Math.Min(POS_APPROVAL_DURATION_SECONDS, PosApprovalElapsed + deltaTime);
            if (PosApprovalElapsed >= POS_APPROVAL_DURATION_SECONDS)
            {
                IsPosProcessing = false;
                IsPosApproved = true;
                return true;
            }

            return false;
        }

        public void Tick(float deltaTime)
        {
            TickPosApproval(deltaTime);
        }

        public Result PrintReceipt()
        {
            if (!IsActive)
                return Result.Failure("Checkout session is not active.");

            if (Channel == PaymentChannel.Cash && IsDrawerOpen && Math.Abs(AssembledChange - ChangeDue) >= 0.005m)
                return Result.Failure($"Assembled change does not match change due. Assembled: ${AssembledChange:F2}, Due: ${ChangeDue:F2}.");

            if (!CanPrintReceipt)
                return Result.Failure($"Cannot print receipt. Assembled change: ${AssembledChange:F2}, Change due: ${ChangeDue:F2}.");

            IsReceiptPrinted = true;
            IsActive = false;
            return Result.Success();
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
