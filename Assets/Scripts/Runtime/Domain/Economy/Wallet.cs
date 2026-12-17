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
    /// Player Wallet Aggregate Root with Bankruptcy Protection per GDD Sections 3, 17 (D14), and 20.1.
    /// Invariant: Balance cannot drop below $0.00.
    /// Emergency Tier 1 optical stock procurement applies cash on hand first and adds 1.2x shortfall to OutstandingCreditDebt.
    /// </summary>
    public class Wallet : Entity<string>
    {
        public const decimal DEFAULT_STARTING_BALANCE = 250.00m;
        public const decimal EMERGENCY_CREDIT_MARKUP = 1.20m; // 1.2x markup on shortfall (GDD Section 3)

        public decimal Balance { get; private set; }
        public decimal OutstandingCreditDebt { get; private set; }
        public bool IsBankrupt => Balance <= 0.00m;

        private readonly List<WalletTransaction> _history = new List<WalletTransaction>();
        public IReadOnlyList<WalletTransaction> History => _history.AsReadOnly();

        public Wallet(decimal initialBalance = DEFAULT_STARTING_BALANCE, decimal initialCreditDebt = 0.00m) : base("singleton_wallet")
        {
            Balance = Math.Max(0.00m, initialBalance);
            OutstandingCreditDebt = Math.Max(0.00m, initialCreditDebt);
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
        /// Returns true if the catalog item is eligible for emergency credit (Tier 1 Frame or Lens only per GDD §3).
        /// </summary>
        public static bool IsEmergencyCreditEligible(string itemId, ICatalogProvider catalogProvider = null)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;

            bool found = catalogProvider != null
                ? catalogProvider.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);

            return found
                && item != null
                && (item.Category == ItemCategory.Frame || item.Category == ItemCategory.Lens)
                && item.Tier == 1;
        }

        /// <summary>
        /// Emergency stock procurement for Tier 1 optical stock (Plastic Frames / Clear Lenses) per GDD §3 & D14.
        /// Applies available Wallet Balance at face value first and adds 1.2x of any shortfall to OutstandingCreditDebt.
        /// </summary>
        public Result ProcureEmergencyOnCredit(string itemId, decimal totalCost, string description, ICatalogProvider catalogProvider = null)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return Result.Failure("Item ID is required for emergency credit procurement.");

            if (totalCost <= 0m)
                return Result.Failure("Emergency procurement cost must be positive.");

            bool found = catalogProvider != null
                ? catalogProvider.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);

            if (!found || item == null)
                return Result.Failure($"Unknown item '{itemId}' is not eligible for emergency credit.");

            if ((item.Category != ItemCategory.Frame && item.Category != ItemCategory.Lens) || item.Tier != 1)
                return Result.Failure($"Item '{itemId}' is not eligible for emergency credit (Tier 1 optical frames/lenses only).");

            decimal previous = Balance;
            decimal cashApplied = Math.Min(Balance, totalCost);
            decimal shortfall = Math.Max(0m, totalCost - Balance);
            decimal debtAdded = Math.Round(shortfall * EMERGENCY_CREDIT_MARKUP, 2, MidpointRounding.AwayFromZero);

            Balance -= cashApplied;
            OutstandingCreditDebt += debtAdded;

            string label = string.IsNullOrWhiteSpace(description)
                ? $"Emergency credit procurement: {item.DisplayName}"
                : description;

            var tx = new WalletTransaction(
                -cashApplied,
                TransactionType.EmergencyCreditProcurement,
                $"{label} (Cash: ${cashApplied:F2}, Shortfall: ${shortfall:F2}, Debt added: ${debtAdded:F2} at 1.2x)",
                Balance);
            _history.Add(tx);

            AddDomainEvent(new WalletBalanceChangedDomainEvent(previous, Balance, tx));
            return Result.Success();
        }

        /// <summary>
        /// Repays outstanding emergency credit debt from available cash (no interest in MVP per GDD §3).
        /// </summary>
        public Result RepayCreditDebt(decimal amount)
        {
            if (amount <= 0m)
                return Result.Failure("Repayment amount must be positive.");

            if (OutstandingCreditDebt <= 0m)
                return Result.Failure("No outstanding credit debt to repay.");

            if (amount > OutstandingCreditDebt)
                return Result.Failure($"Repayment amount ${amount:F2} exceeds outstanding credit debt ${OutstandingCreditDebt:F2}.");

            if (Balance < amount)
                return Result.Failure($"Insufficient funds to repay credit debt. Required: ${amount:F2}, Available: ${Balance:F2}.");

            decimal previous = Balance;
            Balance -= amount;
            OutstandingCreditDebt -= amount;

            var tx = new WalletTransaction(
                -amount,
                TransactionType.CreditDebtRepayment,
                $"Credit debt repayment (Remaining debt: ${OutstandingCreditDebt:F2})",
                Balance);
            _history.Add(tx);

            AddDomainEvent(new WalletBalanceChangedDomainEvent(previous, Balance, tx));
            return Result.Success();
        }

        /// <summary>
        /// Restores wallet state from persistence.
        /// </summary>
        public void LoadBalance(decimal balance, decimal outstandingCreditDebt = 0.00m)
        {
            Balance = Math.Max(0.00m, balance);
            OutstandingCreditDebt = Math.Max(0.00m, outstandingCreditDebt);
        }

        /// <summary>
        /// Restores full wallet state including transaction history from persistence.
        /// </summary>
        public void LoadState(decimal balance, decimal outstandingCreditDebt, IEnumerable<WalletTransaction> transactions)
        {
            LoadBalance(balance, outstandingCreditDebt);
            _history.Clear();
            if (transactions == null)
                return;

            foreach (var tx in transactions)
            {
                if (tx != null)
                    _history.Add(tx);
            }
        }
    }
}

