using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.CashRegister
{
    public enum PaymentChannel
    {
        Cash,
        ContactlessPOS
    }

    /// <summary>
    /// Domain event fired when a checkout session successfully completes (sale + tip collected).
    /// Pure C# domain event per GDD Section 7.4 verification criteria.
    /// </summary>
    public class SaleCompletedDomainEvent : IDomainEvent
    {
        public Guid CustomerId { get; }
        public decimal SaleAmount { get; }
        public decimal TipAmount { get; }
        public decimal TotalCollected { get; }
        public PaymentChannel Channel { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public SaleCompletedDomainEvent(Guid customerId, decimal saleAmount, decimal tipAmount, decimal totalCollected, PaymentChannel channel)
        {
            CustomerId = customerId;
            SaleAmount = saleAmount;
            TipAmount = tipAmount;
            TotalCollected = totalCollected;
            Channel = channel;
        }
    }

    /// <summary>
    /// Checkout Counter & Cash Register minigame session matching GDD Section 7.4 & Decision D6.
    /// Pure C# domain model.
    /// </summary>
    public class CashRegisterSession : IStationSession
    {
        public bool IsActive { get; private set; }
        public PaymentChannel Channel { get; }

        public decimal TotalSaleAmount { get; }
        public decimal TipAmount { get; }
        public decimal TotalDue => TotalSaleAmount + TipAmount;

        public decimal CashTenderedByCustomer { get; }
        public decimal ChangeDue => Math.Max(0m, CashTenderedByCustomer - TotalDue);
        public decimal AssembledChange { get; private set; }

        public bool IsDrawerOpen { get; private set; }
        public bool IsReceiptPrinted { get; private set; }

        public bool CanPrintReceipt =>
            Channel == PaymentChannel.ContactlessPOS ||
            (IsDrawerOpen && Math.Abs(AssembledChange - ChangeDue) < 0.01m);

        public CashRegisterSession(
            decimal totalSaleAmount,
            decimal tipAmount,
            PaymentChannel channel,
            decimal cashTendered = 0m)
        {
            TotalSaleAmount = Math.Max(0m, totalSaleAmount);
            TipAmount = Math.Max(0m, tipAmount);
            Channel = channel;

            if (channel == PaymentChannel.Cash)
            {
                // Customer tenders cash rounded up to the nearest $5, $10, $20, $50 or $100
                CashTenderedByCustomer = cashTendered > 0m ? cashTendered : CalculateDefaultTender(TotalDue);
            }
            else
            {
                CashTenderedByCustomer = TotalDue;
            }

            AssembledChange = 0m;
            IsDrawerOpen = false;
            IsReceiptPrinted = false;
            IsActive = true;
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
            if (!IsDrawerOpen || Channel != PaymentChannel.Cash) return;
            AssembledChange += denomination;
        }

        public void RemoveChange(decimal denomination)
        {
            if (!IsDrawerOpen || Channel != PaymentChannel.Cash) return;
            AssembledChange = Math.Max(0m, AssembledChange - denomination);
        }

        public Result PrintReceipt()
        {
            if (Channel == PaymentChannel.Cash && IsDrawerOpen && Math.Abs(AssembledChange - ChangeDue) > 0.01m)
                return Result.Failure("Resto non corrisponde all'importo dovuto.");

            if (!CanPrintReceipt)
                return Result.Failure($"Cannot print receipt. Assembled change: ${AssembledChange:F2}, Change due: ${ChangeDue:F2}.");

            IsReceiptPrinted = true;
            IsActive = false;
            return Result.Success();
        }

        private static decimal CalculateDefaultTender(decimal totalDue)
        {
            decimal[] bills = { 10m, 20m, 50m, 100m, 200m };
            foreach (var bill in bills)
            {
                if (bill >= totalDue) return bill;
            }
            return Math.Ceiling(totalDue / 50m) * 50m;
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
