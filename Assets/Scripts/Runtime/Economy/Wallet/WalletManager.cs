using System;

public class WalletManager
{
    public float Balance { get; private set; }
    public event Action<float> OnWalletChanged;
    public event Action<WalletTransaction> OnTransactionRecorded;

    private const int RingBufferSize = 50;
    private readonly WalletTransaction[] _ringBuffer = new WalletTransaction[RingBufferSize];
    private int _ringIndex;

    public void Initialize(float initialAmount)
    {
        Balance = initialAmount;
    }

    public bool Spend(float amount, ItemCategory type = ItemCategory.Other, string itemName = "Expense")
    {
        if (Balance < amount) return false;

        var tx = new WalletTransaction(-amount, type, itemName);
        RecordTransaction(tx);
        return true;
    }

    public void Add(float amount, ItemCategory type, string itemName)
    {
        var tx = new WalletTransaction(amount, type, itemName);
        RecordTransaction(tx);
    }

    private void RecordTransaction(WalletTransaction tx)
    {
        Balance += tx.Amount;
        _ringBuffer[_ringIndex] = tx;
        _ringIndex = (_ringIndex + 1) % RingBufferSize;

        OnWalletChanged?.Invoke(Balance);
        OnTransactionRecorded?.Invoke(tx);
    }

    public float GetRecentTotal(ItemCategory type, int count)
    {
        float total = 0f;
        int checks = Math.Min(count, RingBufferSize);
        for (int i = 0; i < checks; i++)
        {
            var tx = GetTransactionAt(_ringIndex - 1 - i);
            if (tx.ItemType == type)
                total += tx.Amount;
        }
        return total;
    }

    public WalletTransaction[] GetRecentTransactions(int count)
    {
        int checks = Math.Min(count, RingBufferSize);
        var result = new WalletTransaction[checks];
        for (int i = 0; i < checks; i++)
            result[i] = GetTransactionAt(_ringIndex - 1 - i);
        return result;
    }

    private WalletTransaction GetTransactionAt(int backwardsOffset) =>
        _ringBuffer[(_ringIndex + backwardsOffset + RingBufferSize) % RingBufferSize];

    public void LoadBalance(float balance)
    {
        Balance = balance;
    }
}
