using System;
using System.Collections.Generic;
using System.Globalization;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Persistence
{
    /// <summary>
    /// Culture-invariant serialization helpers for decimal and UTC DateTime fields stored in JsonUtility DTOs.
    /// </summary>
    public static class SaveDataFormat
    {
        public static string FormatDecimal(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryParseDecimal(string raw, out decimal value)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                value = 0m;
                return false;
            }

            return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        public static decimal ParseDecimalOrDefault(string raw, decimal fallback = 0m)
        {
            return TryParseDecimal(raw, out decimal parsed) ? parsed : fallback;
        }

        public static string FormatUtcTimestamp(DateTime utc)
        {
            DateTime normalized = utc.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(utc, DateTimeKind.Utc)
                : utc.ToUniversalTime();
            return normalized.ToString("O", CultureInfo.InvariantCulture);
        }

        public static bool TryParseUtcTimestamp(string raw, out DateTime utc)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                utc = DateTime.MinValue;
                return false;
            }

            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            {
                utc = parsed.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
                    : parsed.ToUniversalTime();
                return true;
            }

            utc = DateTime.MinValue;
            return false;
        }

        public static DateTime ParseUtcTimestampOrDefault(string raw, DateTime fallbackUtc)
        {
            return TryParseUtcTimestamp(raw, out var parsed) ? parsed : fallbackUtc;
        }
    }

    /// <summary>
    /// Root DTO representing complete Master GDD §12 Schema v1 serialized game state.
    /// All nested DTOs use [Serializable] public fields only for UnityEngine.JsonUtility compatibility
    /// (zero auto-properties, zero Dictionary&lt;K,V&gt;, zero raw decimal/DateTime fields).
    /// Free of UnityEngine references.
    /// </summary>
    [Serializable]
    public class GameStateSaveData
    {
        public const int CURRENT_SCHEMA_VERSION = 1;

        // Intentionally defaults to 0 so deserializing "{}" fails ValidateSchemaV1() and triggers .bak recovery.
        public int SchemaVersion;
        public string SaveSlotKey = string.Empty;
        public string SavedTimestampUtc = string.Empty;
        public bool BuyoutComplete;

        public DayCycleSaveData DayCycle = new DayCycleSaveData();
        public WalletSaveData Wallet = new WalletSaveData();
        public ReputationSaveData Reputation = new ReputationSaveData();
        public PricingSaveData Pricing = new PricingSaveData();
        public ProgressionSaveData Progression = new ProgressionSaveData();
        public InventorySaveData Inventory = new InventorySaveData();
        public CutterHeadsSaveData CutterHeads = new CutterHeadsSaveData();
        public RivalShopSaveData RivalShop = new RivalShopSaveData();
        public List<FinancialReportSaveData> FinancialReportHistory = new List<FinancialReportSaveData>();
        public List<PlacedFurnitureSaveData> PlacedFurnitureLayout = new List<PlacedFurnitureSaveData>();
        public WorkbenchSafetySaveData WorkbenchSafety = new WorkbenchSafetySaveData();

        public static GameStateSaveData CreateDefault(string slotKey = "save_slot_01")
        {
            return new GameStateSaveData
            {
                SchemaVersion = CURRENT_SCHEMA_VERSION,
                SaveSlotKey = slotKey ?? "save_slot_01",
                SavedTimestampUtc = SaveDataFormat.FormatUtcTimestamp(DateTime.UtcNow)
            };
        }

        public Result ValidateSchemaV1()
        {
            if (SchemaVersion != CURRENT_SCHEMA_VERSION)
                return Result.Failure($"Unsupported or missing SchemaVersion: {SchemaVersion} (expected {CURRENT_SCHEMA_VERSION}).");

            if (DayCycle == null || DayCycle.CurrentDay < 1)
                return Result.Failure("Invalid DayCycle state in save data.");

            if (Wallet == null
                || !SaveDataFormat.TryParseDecimal(Wallet.Balance, out decimal balance)
                || balance < 0m
                || !SaveDataFormat.TryParseDecimal(Wallet.OutstandingCreditDebt, out decimal debt)
                || debt < 0m)
            {
                return Result.Failure("Invalid Wallet state or decimal encoding in save data.");
            }

            if (Reputation == null
                || Reputation.CurrentLevel < 1
                || Reputation.CurrentLevel > 6
                || Reputation.CurrentXP < 0)
            {
                return Result.Failure("Invalid Reputation state in save data.");
            }

            if (Progression == null
                || Progression.SeatingExpansions < 0
                || Progression.SeatingExpansions > 2)
            {
                return Result.Failure("Invalid Progression state in save data.");
            }

            if (Inventory == null)
                return Result.Failure("Missing Inventory section in save data.");

            if (CutterHeads == null || CutterHeads.InstalledHead == null)
                return Result.Failure("Missing CutterHeads section in save data.");

            if (RivalShop == null || RivalShop.Vitality < 0f || RivalShop.Vitality > 100f)
                return Result.Failure("Invalid RivalShop state in save data.");

            return Result.Success();
        }
    }

    [Serializable]
    public class DayCycleSaveData
    {
        public int CurrentDay = 1;
        public string CurrentPhase = "Morning";
        public float ElapsedTimeSeconds = 0f;
        public float OperationalTimerRemaining = 480f;
        public float ClosingGraceTimerRemaining = 60f;
        public bool IsGraceWindowActive = false;
    }

    [Serializable]
    public class WalletSaveData
    {
        public string Balance = "250.00";
        public string OutstandingCreditDebt = "0.00";
        public List<WalletTransactionSaveData> Transactions = new List<WalletTransactionSaveData>();
    }

    [Serializable]
    public class WalletTransactionSaveData
    {
        public string TransactionId = string.Empty;
        public string TimestampUtc = string.Empty;
        public string Amount = "0.00";
        public string Type = string.Empty;
        public string Description = string.Empty;
        public string BalanceAfter = "0.00";
    }

    [Serializable]
    public class ReputationSaveData
    {
        public int CurrentLevel = 1;
        public int CurrentXP = 0;
        public int PendingLevel = 1;
    }

    [Serializable]
    public class PricingSaveData
    {
        public List<ProductPriceSaveData> CustomPrices = new List<ProductPriceSaveData>();
    }

    [Serializable]
    public class ProductPriceSaveData
    {
        public string ProductId = string.Empty;
        public string RetailPrice = "0.00";
    }

    [Serializable]
    public class ProgressionSaveData
    {
        public List<string> UnlockedUpgrades = new List<string>();
        public int SeatingExpansions = 0;
        public bool SkipGuidedPrompts = false;
        public int LifetimePerfectFitCount = 0;
        public List<KeyBoolEntryDto> Day1TutorialFlags = new List<KeyBoolEntryDto>();
        public List<string> SeenOnboardingTips = new List<string>();
    }

    [Serializable]
    public class KeyBoolEntryDto
    {
        public string Key = string.Empty;
        public bool Value = false;
    }

    [Serializable]
    public class KeyIntEntryDto
    {
        public string Key = string.Empty;
        public int Value = 0;
    }

    [Serializable]
    public class InventorySaveData
    {
        public List<ShelfSlotSaveData> ShelfSlots = new List<ShelfSlotSaveData>();
        public List<KeyIntEntryDto> BackroomCounts = new List<KeyIntEntryDto>();
        public List<ImpulseRackSlotSaveData> ImpulseRackSlots = new List<ImpulseRackSlotSaveData>();
        public List<KeyIntEntryDto> PendingOrders = new List<KeyIntEntryDto>();
    }

    [Serializable]
    public class ShelfSlotSaveData
    {
        public string ShelfId = string.Empty;
        public int SlotIndex = 0;
        public string ItemId = string.Empty;
        public int Quantity = 0;
    }

    [Serializable]
    public class ImpulseRackSlotSaveData
    {
        public int SlotIndex = 0;
        public string ItemId = string.Empty;
        public int Quantity = 0;
    }

    [Serializable]
    public class CutterHeadsSaveData
    {
        public TestinaHeadSaveData InstalledHead = new TestinaHeadSaveData();
        public List<TestinaHeadSaveData> SpareHeads = new List<TestinaHeadSaveData>();
    }

    [Serializable]
    public class TestinaHeadSaveData
    {
        public string HeadType = "Steel";
        public int UsesRemaining = 15;
    }

    [Serializable]
    public class RivalShopSaveData
    {
        public string Id = "rival_primary";
        public string ShopName = "LuxOptic Corp";
        public float Vitality = 100.0f;
        public string State = "Thriving";
        public int LastIncomingAttackDay = 0;
        public bool HasGraffiti = false;
        public int ActiveGraffitiCount = 0;
        public bool HasSidewalkPromoter = false;
        // Decision D26: only one-time completed sabotage flags are persisted; transient SabotageAuthorizedTonight and SabotageCompletedToday are excluded.
        public List<string> SabotageCompleted = new List<string>();
    }

    [Serializable]
    public class FinancialReportSaveData
    {
        public int Day = 1;
        public string CoreServiceRevenue = "0.00";
        public string AncillaryRevenue = "0.00";
        public string TargetGrossRevenue = "0.00";
        public string StockProcurementExpenses = "0.00";
        public string UpgradeAndFixtureExpenses = "0.00";
        public string SabotageAndFineExpenses = "0.00";
        public string NetProfit = "0.00";
        public int CompletedSalesCount = 0;
        public int CompletedRepairsCount = 0;
        public int XpEarned = 0;
        public string EndingBalance = "0.00";
        public string EndingCreditDebt = "0.00";
    }

    [Serializable]
    public class PlacedFurnitureSaveData
    {
        public string InstanceId = string.Empty;
        public string FurnitureId = string.Empty;
        public int GridX = 0;
        public int GridZ = 0;
        public int RotationDegrees = 0;
        public float PosX = 0f;
        public float PosY = 0f;
        public float PosZ = 0f;
    }

    [Serializable]
    public class WorkbenchSafetySaveData
    {
        public int ClearedLensCount = 0;
        public int ClearedFrameCount = 0;
        public int SweptBoxCount = 0;
        public int SweptBoxItemUnits = 0;
        public bool SafetyResetPerformed = true;
    }
}
