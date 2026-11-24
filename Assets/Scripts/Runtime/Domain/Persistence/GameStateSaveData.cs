using System;
using System.Collections.Generic;

namespace OpticalShop.Domain.Persistence
{
    /// <summary>
    /// Root DTO representing complete serialized game state.
    /// Free of UnityEngine dependencies.
    /// </summary>
    public class GameStateSaveData
    {
        public int SchemaVersion { get; set; } = 1;
        public string SaveSlotKey { get; set; }
        public DateTime SavedTimestampUtc { get; set; } = DateTime.UtcNow;

        public DayCycleSaveData DayCycle { get; set; } = new DayCycleSaveData();
        public WalletSaveData Wallet { get; set; } = new WalletSaveData();
        public ReputationSaveData Reputation { get; set; } = new ReputationSaveData();
        public PricingSaveData Pricing { get; set; } = new PricingSaveData();
        public RivalShopSaveData RivalShop { get; set; } = new RivalShopSaveData();
        public WorkbenchSafetySaveData WorkbenchSafety { get; set; } = new WorkbenchSafetySaveData();
    }

    public class DayCycleSaveData
    {
        public int CurrentDay { get; set; } = 1;
        public string CurrentPhase { get; set; } = "Morning";
        public float OperationalTimerRemaining { get; set; } = 480f;
        public float ClosingGraceTimerRemaining { get; set; } = 60f;
    }

    public class WalletSaveData
    {
        public decimal Balance { get; set; } = 150.00m;
        public List<WalletTransactionSaveData> Transactions { get; set; } = new List<WalletTransactionSaveData>();
    }

    public class WalletTransactionSaveData
    {
        public string TransactionId { get; set; }
        public DateTime TimestampUtc { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; }
        public string Description { get; set; }
        public decimal BalanceAfter { get; set; }
    }

    public class ReputationSaveData
    {
        public int CurrentXP { get; set; } = 0;
        public int CurrentLevel { get; set; } = 1;
    }

    public class PricingSaveData
    {
        public List<ProductPriceSaveData> CustomPrices { get; set; } = new List<ProductPriceSaveData>();
    }

    public class ProductPriceSaveData
    {
        public string ProductId { get; set; }
        public decimal RetailPrice { get; set; }
    }

    public class RivalShopSaveData
    {
        public string Id { get; set; } = "rival_primary";
        public string ShopName { get; set; } = "Luce & Visione Megastore";
        public float Vitality { get; set; } = 100.0f;
        public string State { get; set; } = "FullOperations";
        public bool IsAcquired { get; set; } = false;
        public bool HasGraffiti { get; set; } = false;
        public int GraffitiCount { get; set; } = 0;
        public bool HasRivalBouncer { get; set; } = false;
    }

    public class WorkbenchSafetySaveData
    {
        public int ClearedLensCount { get; set; } = 0;
        public int ClearedFrameCount { get; set; } = 0;
        public bool SafetyResetPerformed { get; set; } = true;
    }
}
