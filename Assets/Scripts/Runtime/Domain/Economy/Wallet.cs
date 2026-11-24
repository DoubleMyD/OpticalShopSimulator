using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    public class WalletBalanceChangedDomainEvent : IDomainEvent
    {
        public decimal PreviousBalance { get; }
        public decimal NewBalance { get; }
        public WalletTransaction Transaction { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public WalletBalanceChangedDomainEvent(decimal previousBalance, decimal newBalance, WalletTransaction transaction)
        {
            PreviousBalance = previousBalance;
            NewBalance = newBalance;
            Transaction = transaction;
        }
    }

    /// <summary>
    /// Player Wallet Aggregate Root with Bankruptcy Protection per GDD Section 3.
    /// Invariant: Balance cannot drop below $0.00.
    /// Emergency stock procurement at 0 balance is purchased on credit with a 1.2x markup.
    /// </summary>
    public class Wallet : Entity<string>
    {
        public const decimal EMERGENCY_CREDIT_MARKUP = 1.20m; // 1.2x markup on credit (GDD Section 3)

        public decimal Balance { get; private set; }
        public bool IsBankrupt => Balance <= 0.00m;

        private readonly List<WalletTransaction> _history = new List<WalletTransaction>();
        public IReadOnlyList<WalletTransaction> History => _history.AsReadOnly();

        public Wallet(decimal initialBalance = 150.00m) : base("singleton_wallet")
        {
            Balance = Math.Max(0.00m, initialBalance);
        }

        public bool CanAfford(decimal amount)
        {
            return amount >= 0m && Balance >= amount;
        }

        /// <summary>
        /// Adds income to the wallet.
        /// </summary>
        public Result Credit(decimal amount, TransactionType type, string description)
        {
            if (amount < 0m)
                return Result.Failure("Credit amount cannot be negative.");

            decimal previous = Balance;
            Balance += amount;

            var tx = new WalletTransaction(amount, type, description, Balance);
            _history.Add(tx);

            AddDomainEvent(new WalletBalanceChangedDomainEvent(previous, Balance, tx));
            return Result.Success();
        }

        /// <summary>
        /// Spends money from the wallet. Enforces bankruptcy protection floor ($0.00).
        /// </summary>
        public Result Debit(decimal amount, TransactionType type, string description)
        {
            if (amount < 0m)
                return Result.Failure("Debit amount cannot be negative.");

            if (Balance < amount)
                return Result.Failure($"Insufficient funds. Required: ${amount:F2}, Available: ${Balance:F2}.");

            decimal previous = Balance;
            Balance -= amount;

            var tx = new WalletTransaction(-amount, type, description, Balance);
            _history.Add(tx);

            AddDomainEvent(new WalletBalanceChangedDomainEvent(previous, Balance, tx));
            return Result.Success();
        }

        /// <summary>
        /// Emergency stock procurement when wallet is $0.00.
        /// Purchases basic plastic frames and clear lenses on credit at 1.2x markup (GDD Section 3).
        /// </summary>
        public Result ProcureOnCredit(decimal baseCost, string itemName)
        {
            if (Balance > 0m)
                return Result.Failure("Emergency credit is only available when wallet balance is $0.00.");

            decimal creditCost = baseCost * EMERGENCY_CREDIT_MARKUP;
            // Wallet balance stays at 0.00, transaction is recorded for financial audit
            var tx = new WalletTransaction(0m, TransactionType.EmergencyCreditProcurement,
                $"Credit procurement of {itemName} (Cost: ${creditCost:F2} at 1.2x markup)", Balance);
            _history.Add(tx);

            AddDomainEvent(new WalletBalanceChangedDomainEvent(0m, 0m, tx));
            return Result.Success();
        }

        /// <summary>
        /// Restores wallet state from persistence.
        /// </summary>
        public void LoadBalance(decimal balance)
        {
            Balance = Math.Max(0.00m, balance);
        }
    }
}

