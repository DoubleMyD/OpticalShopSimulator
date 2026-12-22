using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Domain.Economy
{
    public sealed class DailyFinancialReportRecord
    {
        public int Day { get; }
        public decimal CoreServiceRevenue { get; }
        public decimal AncillaryRevenue { get; }
        public decimal TargetGrossRevenue { get; }
        public decimal StockProcurementExpenses { get; }
        public decimal UpgradeAndFixtureExpenses { get; }
        public decimal SabotageAndFineExpenses { get; }
        public decimal NetProfit { get; }
        public int CompletedSalesCount { get; }
        public int CompletedRepairsCount { get; }
        public int XpEarned { get; }
        public decimal EndingBalance { get; }
        public decimal EndingCreditDebt { get; }

        public DailyFinancialReportRecord(
            int day,
            decimal coreServiceRevenue,
            decimal ancillaryRevenue,
            decimal targetGrossRevenue,
            decimal stockProcurementExpenses,
            decimal upgradeAndFixtureExpenses,
            decimal sabotageAndFineExpenses,
            decimal netProfit,
            int completedSalesCount,
            int completedRepairsCount,
            int xpEarned,
            decimal endingBalance,
            decimal endingCreditDebt)
        {
            Day = Math.Max(1, day);
            CoreServiceRevenue = coreServiceRevenue;
            AncillaryRevenue = ancillaryRevenue;
            TargetGrossRevenue = targetGrossRevenue;
            StockProcurementExpenses = stockProcurementExpenses;
            UpgradeAndFixtureExpenses = upgradeAndFixtureExpenses;
            SabotageAndFineExpenses = sabotageAndFineExpenses;
            NetProfit = netProfit;
            CompletedSalesCount = Math.Max(0, completedSalesCount);
            CompletedRepairsCount = Math.Max(0, completedRepairsCount);
            XpEarned = xpEarned;
            EndingBalance = Math.Max(0m, endingBalance);
            EndingCreditDebt = Math.Max(0m, endingCreditDebt);
        }
    }

    public sealed class ShelfSlotRecord
    {
        public string ShelfId { get; }
        public int SlotIndex { get; }
        public string ItemId { get; }
        public int Quantity { get; }

        public ShelfSlotRecord(string shelfId, int slotIndex, string itemId, int quantity)
        {
            ShelfId = shelfId ?? string.Empty;
            SlotIndex = Math.Max(0, slotIndex);
            ItemId = itemId ?? string.Empty;
            Quantity = Math.Max(0, quantity);
        }
    }

    public sealed class ImpulseRackSlotRecord
    {
        public int SlotIndex { get; }
        public string ItemId { get; }
        public int Quantity { get; }

        public ImpulseRackSlotRecord(int slotIndex, string itemId, int quantity)
        {
            SlotIndex = Math.Max(0, slotIndex);
            ItemId = itemId ?? string.Empty;
            Quantity = Math.Max(0, quantity);
        }
    }

    public sealed class PlacedFurnitureRecord
    {
        public string InstanceId { get; }
        public string FurnitureId { get; }
        public int GridX { get; }
        public int GridZ { get; }
        public int RotationDegrees { get; }
        public float PosX { get; }
        public float PosY { get; }
        public float PosZ { get; }

        public PlacedFurnitureRecord(
            string instanceId,
            string furnitureId,
            int gridX,
            int gridZ,
            int rotationDegrees,
            float posX = 0f,
            float posY = 0f,
            float posZ = 0f)
        {
            InstanceId = instanceId ?? string.Empty;
            FurnitureId = furnitureId ?? string.Empty;
            GridX = gridX;
            GridZ = gridZ;
            RotationDegrees = rotationDegrees;
            PosX = posX;
            PosY = posY;
            PosZ = posZ;
        }
    }

    /// <summary>
    /// Aggregate Root holding persistent shop progression, upgrades, seating expansions,
    /// Day 1 tutorial completion flags, BuyoutComplete, installed &amp; spare TestinaHead durabilities,
    /// inventory snapshot pools, financial report history, and placed furniture layout per Master GDD §12.
    /// Pure C# domain model.
    /// </summary>
    public class ShopProgressionState : Entity<string>
    {
        public const int BASE_STORE_CAP = 4;
        public const int MAX_SEATING_EXPANSIONS = 2;
        public const int BASE_SHELF_UNITS = 2;
        public const int MAX_SHELF_UNITS = 6;
        public const int MAX_CUTTER_HEAD_RACK_SLOTS = 6;

        private readonly HashSet<string> _unlockedUpgrades = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _day1TutorialFlags = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly HashSet<string> _seenOnboardingTips = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<TestinaHead> _spareCutterHeads = new List<TestinaHead>();
        private readonly List<ShelfSlotRecord> _shelfSlots = new List<ShelfSlotRecord>();
        private readonly Dictionary<string, int> _backroomCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<ImpulseRackSlotRecord> _impulseRackSlots = new List<ImpulseRackSlotRecord>();
        private readonly Dictionary<string, int> _pendingOrders = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<DailyFinancialReportRecord> _financialReportHistory = new List<DailyFinancialReportRecord>();
        private readonly List<PlacedFurnitureRecord> _placedFurnitureLayout = new List<PlacedFurnitureRecord>();

        public IReadOnlyCollection<string> UnlockedUpgrades => _unlockedUpgrades;
        public int SeatingExpansions { get; private set; }
        public int StoreCustomerCap => BASE_STORE_CAP + (2 * SeatingExpansions);
        public int PurchasedExtraShelfCount
        {
            get
            {
                int count = 0;
                for (int shelfNumber = BASE_SHELF_UNITS + 1; shelfNumber <= MAX_SHELF_UNITS; shelfNumber++)
                {
                    if (_unlockedUpgrades.Contains(ShopUpgradeCatalog.GetExtraShelfSlotUpgradeId(shelfNumber)))
                    {
                        count++;
                    }
                }
                return count;
            }
        }
        public int TotalShelfUnits => Math.Min(MAX_SHELF_UNITS, BASE_SHELF_UNITS + PurchasedExtraShelfCount);
        public bool CanPurchaseExtraShelf => TotalShelfUnits < MAX_SHELF_UNITS;
        public bool BuyoutComplete { get; private set; }
        public bool SkipGuidedPrompts { get; private set; }
        public int LifetimePerfectFitCount { get; private set; }
        public IReadOnlyDictionary<string, bool> Day1TutorialFlags => _day1TutorialFlags;
        public IReadOnlyCollection<string> SeenOnboardingTips => _seenOnboardingTips;
        public TestinaHead InstalledCutterHead { get; private set; } = new TestinaHead(TestinaType.Steel);
        public IReadOnlyList<TestinaHead> SpareCutterHeads => _spareCutterHeads.AsReadOnly();
        public IReadOnlyList<ShelfSlotRecord> ShelfSlots => _shelfSlots.AsReadOnly();
        public IReadOnlyDictionary<string, int> BackroomCounts => _backroomCounts;
        public IReadOnlyList<ImpulseRackSlotRecord> ImpulseRackSlots => _impulseRackSlots.AsReadOnly();
        public IReadOnlyDictionary<string, int> PendingOrders => _pendingOrders;
        public IReadOnlyList<DailyFinancialReportRecord> FinancialReportHistory => _financialReportHistory.AsReadOnly();
        public IReadOnlyList<PlacedFurnitureRecord> PlacedFurnitureLayout => _placedFurnitureLayout.AsReadOnly();

        public ShopProgressionState() : base("singleton_shop_progression")
        {
        }

        public bool UnlockUpgrade(string upgradeId)
        {
            if (string.IsNullOrWhiteSpace(upgradeId))
                return false;
            return _unlockedUpgrades.Add(upgradeId);
        }

        public bool HasUpgrade(string upgradeId)
        {
            return !string.IsNullOrWhiteSpace(upgradeId) && _unlockedUpgrades.Contains(upgradeId);
        }

        public bool TryUnlockNextExtraShelf()
        {
            for (int shelfNumber = BASE_SHELF_UNITS + 1; shelfNumber <= MAX_SHELF_UNITS; shelfNumber++)
            {
                string slotId = ShopUpgradeCatalog.GetExtraShelfSlotUpgradeId(shelfNumber);
                if (_unlockedUpgrades.Add(slotId))
                {
                    return true;
                }
            }

            return false;
        }

        public void SetSeatingExpansions(int expansions)
        {
            SeatingExpansions = Math.Max(0, Math.Min(MAX_SEATING_EXPANSIONS, expansions));
        }

        public void SetBuyoutComplete(bool buyoutComplete)
        {
            BuyoutComplete = buyoutComplete;
        }

        public void SetSkipGuidedPrompts(bool skipGuidedPrompts)
        {
            SkipGuidedPrompts = skipGuidedPrompts;
        }

        public void IncrementPerfectFitCount(int delta = 1)
        {
            if (delta > 0)
            {
                LifetimePerfectFitCount += delta;
            }
        }

        public void SetLifetimePerfectFitCount(int count)
        {
            LifetimePerfectFitCount = Math.Max(0, count);
        }


        public void SetTutorialFlag(string flagKey, bool value)
        {
            if (string.IsNullOrWhiteSpace(flagKey))
                return;
            _day1TutorialFlags[flagKey] = value;
        }

        public bool GetTutorialFlag(string flagKey)
        {
            if (string.IsNullOrWhiteSpace(flagKey))
                return false;
            return _day1TutorialFlags.TryGetValue(flagKey, out bool val) && val;
        }

        public void SetInstalledCutterHead(TestinaHead head)
        {
            InstalledCutterHead = head ?? new TestinaHead(TestinaType.Steel);
        }

        public void SetSpareCutterHeads(IEnumerable<TestinaHead> spareHeads)
        {
            _spareCutterHeads.Clear();
            if (spareHeads == null)
                return;

            foreach (var head in spareHeads)
            {
                if (head != null)
                    _spareCutterHeads.Add(head);
            }
        }

        public void AddSpareCutterHead(TestinaHead head)
        {
            if (head != null)
                _spareCutterHeads.Add(head);
        }

        public bool TryAddSpareCutterHead(TestinaHead head)
        {
            if (head == null || _spareCutterHeads.Count >= MAX_CUTTER_HEAD_RACK_SLOTS)
                return false;

            _spareCutterHeads.Add(head);
            return true;
        }

        public Result<TestinaHead> SwapInstalledCutterHeadWithRackSlot(int rackSlotIndex)
        {
            if (rackSlotIndex < 0 || rackSlotIndex >= _spareCutterHeads.Count)
                return Result.Failure<TestinaHead>($"Invalid magnetic rack slot index {rackSlotIndex}.");

            var selected = _spareCutterHeads[rackSlotIndex];
            if (selected == null)
                return Result.Failure<TestinaHead>($"Magnetic rack slot {rackSlotIndex} is empty.");

            var previous = InstalledCutterHead;
            if (previous != null && !previous.IsExhausted)
            {
                _spareCutterHeads[rackSlotIndex] = previous;
            }
            else
            {
                _spareCutterHeads.RemoveAt(rackSlotIndex);
            }

            InstalledCutterHead = selected;
            return Result.Success(selected);
        }

        public void SetShelfSlots(IEnumerable<ShelfSlotRecord> slots)
        {
            _shelfSlots.Clear();
            if (slots == null)
                return;

            foreach (var slot in slots)
            {
                if (slot != null && !string.IsNullOrWhiteSpace(slot.ItemId) && slot.Quantity > 0)
                    _shelfSlots.Add(slot);
            }
        }

        public void AddToBackroom(string itemId, int quantity)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return;

            _backroomCounts.TryGetValue(itemId, out int current);
            _backroomCounts[itemId] = current + quantity;
        }

        public void SetBackroomCounts(IDictionary<string, int> counts)
        {
            _backroomCounts.Clear();
            if (counts == null)
                return;

            foreach (var kvp in counts)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
                    _backroomCounts[kvp.Key] = kvp.Value;
            }
        }

        public void SetImpulseRackSlots(IEnumerable<ImpulseRackSlotRecord> slots)
        {
            _impulseRackSlots.Clear();
            if (slots == null)
                return;

            foreach (var slot in slots)
            {
                if (slot != null && !string.IsNullOrWhiteSpace(slot.ItemId) && slot.Quantity > 0)
                    _impulseRackSlots.Add(slot);
            }
        }

        public void SetPendingOrders(IDictionary<string, int> orders)
        {
            _pendingOrders.Clear();
            if (orders == null)
                return;

            foreach (var kvp in orders)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
                    _pendingOrders[kvp.Key] = kvp.Value;
            }
        }

        public void AddFinancialReport(DailyFinancialReportRecord report)
        {
            if (report == null)
                return;

            for (int i = 0; i < _financialReportHistory.Count; i++)
            {
                if (_financialReportHistory[i].Day == report.Day)
                {
                    _financialReportHistory[i] = report;
                    return;
                }
            }

            _financialReportHistory.Add(report);
        }

        public void SetPlacedFurnitureLayout(IEnumerable<PlacedFurnitureRecord> layout)
        {
            _placedFurnitureLayout.Clear();
            if (layout == null)
                return;

            foreach (var item in layout)
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.FurnitureId))
                    _placedFurnitureLayout.Add(item);
            }
        }

        public void AddPlacedFurniture(PlacedFurnitureRecord record)
        {
            if (record != null && !string.IsNullOrWhiteSpace(record.FurnitureId))
                _placedFurnitureLayout.Add(record);
        }

        public void UpsertPlacedFurniture(PlacedFurnitureRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.FurnitureId))
                return;

            if (!string.IsNullOrWhiteSpace(record.InstanceId))
            {
                for (int i = 0; i < _placedFurnitureLayout.Count; i++)
                {
                    if (string.Equals(_placedFurnitureLayout[i].InstanceId, record.InstanceId, StringComparison.Ordinal))
                    {
                        _placedFurnitureLayout[i] = record;
                        return;
                    }
                }
            }

            _placedFurnitureLayout.Add(record);
        }

        public bool RemovePlacedFurniture(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
                return false;

            for (int i = 0; i < _placedFurnitureLayout.Count; i++)
            {
                if (string.Equals(_placedFurnitureLayout[i].InstanceId, instanceId, StringComparison.Ordinal))
                {
                    _placedFurnitureLayout.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public int CountPlacedFurnitureById(string furnitureId)
        {
            if (string.IsNullOrWhiteSpace(furnitureId))
                return 0;

            int count = 0;
            for (int i = 0; i < _placedFurnitureLayout.Count; i++)
            {
                if (string.Equals(_placedFurnitureLayout[i].FurnitureId, furnitureId, StringComparison.Ordinal))
                    count++;
            }

            return count;
        }

        public bool HasSeenOnboardingTip(string tipId)
        {
            return !string.IsNullOrWhiteSpace(tipId) && _seenOnboardingTips.Contains(tipId);
        }

        public bool MarkOnboardingTipSeen(string tipId)
        {
            if (string.IsNullOrWhiteSpace(tipId))
                return false;

            return _seenOnboardingTips.Add(tipId);
        }

        public void ClearSeenOnboardingTips()
        {
            _seenOnboardingTips.Clear();
        }

        public void LoadState(
            IEnumerable<string> unlockedUpgrades,
            int seatingExpansions,
            bool buyoutComplete,
            bool skipGuidedPrompts,
            IDictionary<string, bool> day1TutorialFlags,
            TestinaHead installedCutterHead,
            IEnumerable<TestinaHead> spareCutterHeads,
            IEnumerable<ShelfSlotRecord> shelfSlots,
            IDictionary<string, int> backroomCounts,
            IEnumerable<ImpulseRackSlotRecord> impulseRackSlots,
            IDictionary<string, int> pendingOrders,
            IEnumerable<DailyFinancialReportRecord> financialReportHistory,
            IEnumerable<PlacedFurnitureRecord> placedFurnitureLayout,
            int lifetimePerfectFitCount = 0,
            IEnumerable<string> seenOnboardingTips = null)
        {
            _unlockedUpgrades.Clear();
            if (unlockedUpgrades != null)
            {
                foreach (var upgrade in unlockedUpgrades)
                {
                    if (!string.IsNullOrWhiteSpace(upgrade))
                        _unlockedUpgrades.Add(upgrade);
                }
            }

            SetSeatingExpansions(seatingExpansions);
            BuyoutComplete = buyoutComplete;
            SkipGuidedPrompts = skipGuidedPrompts;
            LifetimePerfectFitCount = Math.Max(0, lifetimePerfectFitCount);

            _day1TutorialFlags.Clear();
            if (day1TutorialFlags != null)
            {
                foreach (var kvp in day1TutorialFlags)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Key))
                        _day1TutorialFlags[kvp.Key] = kvp.Value;
                }
            }

            _seenOnboardingTips.Clear();
            if (seenOnboardingTips != null)
            {
                foreach (var tipId in seenOnboardingTips)
                {
                    if (!string.IsNullOrWhiteSpace(tipId))
                        _seenOnboardingTips.Add(tipId);
                }
            }

            SetInstalledCutterHead(installedCutterHead);
            SetSpareCutterHeads(spareCutterHeads);
            SetShelfSlots(shelfSlots);
            SetBackroomCounts(backroomCounts);
            SetImpulseRackSlots(impulseRackSlots);
            SetPendingOrders(pendingOrders);

            _financialReportHistory.Clear();
            if (financialReportHistory != null)
            {
                foreach (var report in financialReportHistory)
                {
                    AddFinancialReport(report);
                }
            }

            SetPlacedFurnitureLayout(placedFurnitureLayout);
        }
    }
}
