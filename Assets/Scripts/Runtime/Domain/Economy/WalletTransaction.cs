using System;

namespace OpticalShop.Domain.Economy
{
    public enum TransactionType
    {
        SaleFrame,
        SaleLens,
        SaleAccessory,
        RepairFee,
        TipPerfectFit,
        StockProcurement,
        EmergencyCreditProcurement,
        TestinaReplacement,
        MachineUpgrade,
        FurniturePurchase,
        SabotageDeployment,
        NightPatrolBribe,
        CommercialBuyoutDeed,
        EyeExam,
        CreditDebtRepayment,
        UltrasonicSurcharge
    }

    public class WalletTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();
        public DateTime TimestampUtc { get; } = DateTime.UtcNow;
        public decimal Amount { get; }
        public TransactionType Type { get; }
        public string Description { get; }
        public decimal BalanceAfter { get; }

        public WalletTransaction(decimal amount, TransactionType type, string description, decimal balanceAfter)
        {
            Amount = amount;
            Type = type;
            Description = description;
            BalanceAfter = balanceAfter;
        }

        /// <summary>
        /// Restores a persisted wallet transaction with its original ID and UTC timestamp.
        /// </summary>
        public WalletTransaction(
            Guid transactionId,
            DateTime timestampUtc,
            decimal amount,
            TransactionType type,
            string description,
            decimal balanceAfter)
        {
            TransactionId = transactionId == Guid.Empty ? Guid.NewGuid() : transactionId;
            TimestampUtc = timestampUtc.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(timestampUtc, DateTimeKind.Utc)
                : timestampUtc.ToUniversalTime();
            Amount = amount;
            Type = type;
            Description = description;
            BalanceAfter = balanceAfter;
        }
    }
}

