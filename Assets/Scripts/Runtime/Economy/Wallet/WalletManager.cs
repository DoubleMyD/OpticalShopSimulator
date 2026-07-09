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

    public bool Spend(float amount)
    {
        if (Balance < amount) return false;

        var tx = new WalletTransaction(-amount, ItemCategory.Other, "Expense");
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
            int index = (_ringIndex - 1 - i + RingBufferSize) % RingBufferSize;
            if (_ringBuffer[index].Amount != 0)
                total += _ringBuffer[index].Amount;
        }
        return total;
    }

    public WalletTransaction[] GetRecentTransactions(int count)
    {
        int checks = Math.Min(count, RingBufferSize);
        var result = new WalletTransaction[checks];
        for (int i = 0; i < checks; i++)
        {
            int index = (_ringIndex - 1 - i + RingBufferSize) % RingBufferSize;
            result[i] = _ringBuffer[index];
        }
        return result;
    }

    public void LoadBalance(float balance)
    {
        Balance = balance;
    }
}
