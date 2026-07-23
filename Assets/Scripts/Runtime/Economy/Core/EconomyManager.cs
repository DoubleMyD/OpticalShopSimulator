using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [SerializeField] private SWalletDefaults _walletDefaults;
    [SerializeField] private SItemCatalog _itemCatalog;
    [SerializeField] private SReputationTable _reputationTable;

    private WalletManager _wallet;
    private PricingManager _pricing;
    private ReputationManager _reputation;

    public event System.Action<float> OnWalletChanged;
    public event System.Action<RepData> OnRepChanged;

    public bool IsReady => _reputation != null;

    public float WalletBalance => _wallet?.Balance ?? 0f;
    public ReputationManager ReputationManager => _reputation;
    public int ReputationLevel => _reputation?.CurrentLevel ?? 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        _wallet = new WalletManager();
        _wallet.Initialize(_walletDefaults.initialWalletAmount);

        _pricing = new PricingManager();
        _pricing.Initialize(_itemCatalog);

        _reputation = new ReputationManager();
        _reputation.Initialize(_reputationTable);

        // Wire up economy event delegation.
        _wallet.OnWalletChanged += balance => OnWalletChanged?.Invoke(balance);
        _reputation.OnRepChanged += repData => OnRepChanged?.Invoke(repData);

        // Cross-wire: money earned triggers XP progression
        _wallet.OnTransactionRecorded += OnWalletTransaction;
    }

    private void OnWalletTransaction(WalletTransaction tx)
    {
        if (tx.Amount > 0f)
            _reputation.AddXP(tx.Amount * 0.5f);
    }

    // === Wallet API ===

    public bool Spend(float amount, ItemCategory type = ItemCategory.Other, string itemName = "")
    {
        if (!_wallet.Spend(amount)) return false;

        if (!string.IsNullOrEmpty(itemName))
            _wallet.Add(-amount, type, itemName);

        return true;
    }

    public void AddMoney(float amount, ItemCategory type, string itemName)
    {
        _wallet.Add(amount, type, itemName);
    }

    // === Pricing API ===

    public float GetSalePrice(string itemId) => _pricing.GetSalePrice(itemId);

    public float GetMarketSensitivity(string itemId)
    {
        float price = GetSalePrice(itemId);
        return _pricing.GetMarketSensitivity(itemId, price);
    }

    public void SetPlayerPrice(string itemId, float price)
    {
        _pricing.SetPlayerPrice(itemId, price);
    }

    public bool TryGetFairRange(string itemId, out float min, out float max) =>
        _pricing.TryGetFairRange(itemId, out min, out max);

    // === Reputation API ===

    public void AddReputationXP(float xp) => _reputation.AddXP(xp);

    public float GetProgressToNextRepLevel() => _reputation.GetProgressToNextLevel();

    public RepData GetCurrentRepData()
    {
        float xpToNext = _reputation.GetXPForNextLevel();
        float progress = xpToNext <= 0f ? 1f : Mathf.InverseLerp(0f, xpToNext, _reputation.CurrentXP);
        return new RepData(_reputation.CurrentLevel, _reputation.CurrentXP, xpToNext, progress);
    }


    // === Persistence ===


    public Dictionary<string, float> SavePricing() => _pricing.SavePlayerPrices();

    public void LoadPricing(Dictionary<string, float> data)
    {
        _pricing.LoadPlayerPrices(data);
    }

    public float GetWalletBalanceForSave() => _wallet.Balance;

    public void LoadWalletBalance(float balance) => _wallet.LoadBalance(balance);

    public float GetReputationXPForSave() => _reputation.CurrentXP;

    public void LoadReputationXP(float xp) => _reputation.LoadXP(xp);
}
