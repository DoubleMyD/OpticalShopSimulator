using System;
using System.Collections.Generic;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Master Economic Balancing Framework per Master GDD Section 11 &amp; Section 20.16.
    /// Derives R_target(L) directly from unlocked catalog retail prices and actual spawned
    /// optical/repair customer counts while excluding tips, impulse add-ons, and Ultrasonic surcharges.
    /// </summary>
    public static class EconomicBalanceModel
    {
        public const decimal TARGET_FACTOR = 0.90m;
        public const decimal REPAIR_FEE_LOOSE_SCREW = 20.00m;
        public const decimal REPAIR_FEE_BENT_FRAME = 25.00m;
        public const decimal REPAIR_FEE_BROKEN_ARM = 35.00m;
        public const decimal BASELINE_REPAIR_SHARE = 0.20m;

        public static int GetBaselineDailyTraffic(int level)
        {
            int clamped = Math.Max(1, Math.Min(ReputationEngine.MAX_LEVEL, level));
            return ReputationEngine.Levels[clamped - 1].TargetDailyTraffic;
        }

        public static (int OpticalCount, int RepairCount) GetBaselineRosterCounts(int level)
        {
            int total = GetBaselineDailyTraffic(level);
            int repair = (int)Math.Round(total * BASELINE_REPAIR_SHARE, MidpointRounding.AwayFromZero);
            return (total - repair, repair);
        }

        /// <summary>
        /// Calculates the unrounded mean suggested retail price across all unlocked SKUs
        /// in the given category at the specified Reputation level.
        /// </summary>
        public static decimal CalculateMeanUnlockedRetail(
            ItemCategory category,
            int level,
            ICatalogProvider catalogProvider = null)
        {
            int clamped = Math.Max(1, Math.Min(ReputationEngine.MAX_LEVEL, level));
            decimal sum = 0m;
            int count = 0;

            if (catalogProvider != null)
            {
                var items = catalogProvider.GetItemsByCategoryAndMaxLevel(category, clamped);
                for (int i = 0; i < items.Count; i++)
                {
                    sum += items[i].SuggestedRetail;
                    count++;
                }
            }
            else
            {
                foreach (var item in CatalogRegistry.AllItems.Values)
                {
                    if (item.Category != category)
                        continue;

                    if (UnlockMatrix.IsStockUnlocked(item.Id, clamped))
                    {
                        sum += item.SuggestedRetail;
                        count++;
                    }
                }
            }

            return count == 0 ? 0m : sum / count;
        }

        /// <summary>
        /// Calculates unrounded A_optical(L) = mean(unlocked frame P_sug at L) + mean(unlocked lens P_sug at L).
        /// </summary>
        public static decimal CalculateMeanOpticalRetail(int level, ICatalogProvider catalogProvider = null)
        {
            return CalculateMeanUnlockedRetail(ItemCategory.Frame, level, catalogProvider)
                 + CalculateMeanUnlockedRetail(ItemCategory.Lens, level, catalogProvider);
        }

        /// <summary>
        /// Calculates unrounded A_repair(L) = mean(unlocked base repair fees at L).
        /// Lv1: ($20 + $25) / 2 = $22.50; Lv2+: ($20 + $25 + $35) / 3 = $26.666...
        /// </summary>
        public static decimal CalculateMeanRepairFee(int level)
        {
            int clamped = Math.Max(1, level);
            if (clamped <= 1)
            {
                return (REPAIR_FEE_LOOSE_SCREW + REPAIR_FEE_BENT_FRAME) / 2m;
            }

            return (REPAIR_FEE_LOOSE_SCREW + REPAIR_FEE_BENT_FRAME + REPAIR_FEE_BROKEN_ARM) / 3m;
        }

        /// <summary>
        /// Calculates unrounded R_expected = N_optical * A_optical(L) + N_repair * A_repair(L).
        /// </summary>
        public static decimal CalculateExpectedGrossRevenue(
            int level,
            int actualOpticalCount,
            int actualRepairCount,
            ICatalogProvider catalogProvider = null)
        {
            int clampedOptical = Math.Max(0, actualOpticalCount);
            int clampedRepair = Math.Max(0, actualRepairCount);

            decimal aOptical = CalculateMeanOpticalRetail(level, catalogProvider);
            decimal aRepair = CalculateMeanRepairFee(level);

            return (clampedOptical * aOptical) + (clampedRepair * aRepair);
        }

        /// <summary>
        /// Calculates R_target = round(TargetFactor * R_expected, 2, AwayFromZero)
        /// using the snapshotted level L and actual spawned optical and repair counts (GDD §11).
        /// </summary>
        public static decimal CalculateTargetGrossRevenue(
            int level,
            int actualOpticalCount,
            int actualRepairCount,
            ICatalogProvider catalogProvider = null,
            decimal targetFactor = TARGET_FACTOR)
        {
            decimal expected = CalculateExpectedGrossRevenue(level, actualOpticalCount, actualRepairCount, catalogProvider);
            return Math.Round(targetFactor * expected, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Calculates baseline R_target(L) using the GDD §11 baseline daily roster for level L.
        /// </summary>
        public static decimal CalculateTargetGrossRevenue(
            int level,
            ICatalogProvider catalogProvider = null,
            decimal targetFactor = TARGET_FACTOR)
        {
            var (opticalCount, repairCount) = GetBaselineRosterCounts(level);
            return CalculateTargetGrossRevenue(level, opticalCount, repairCount, catalogProvider, targetFactor);
        }

        /// <summary>
        /// Returns true only for Core Service Revenue transaction types (Frame + Lens + base Repair).
        /// Tips, impulse accessories, and Ultrasonic surcharges are excluded per GDD §11.
        /// </summary>
        public static bool IsCoreServiceTransaction(TransactionType type)
        {
            return type == TransactionType.SaleFrame
                || type == TransactionType.SaleLens
                || type == TransactionType.RepairFee;
        }

        /// <summary>
        /// Sums Core Service Revenue components (configured/Sloppy-adjusted Frame + Lens revenue + base Repair fees),
        /// excluding tips, impulse accessories, and Ultrasonic +$10 surcharges.
        /// </summary>
        public static decimal CalculateCoreServiceRevenue(decimal opticalCoreRevenue, decimal baseRepairRevenue)
        {
            return Math.Max(0m, opticalCoreRevenue) + Math.Max(0m, baseRepairRevenue);
        }

        /// <summary>
        /// Sums positive Core Service Revenue entries from wallet transactions, excluding tips,
        /// impulse accessory sales, and non-service transactions per GDD §11.
        /// </summary>
        public static decimal CalculateCoreServiceRevenue(IEnumerable<WalletTransaction> transactions)
        {
            if (transactions == null)
                return 0m;

            decimal total = 0m;
            foreach (var tx in transactions)
            {
                if (tx == null || tx.Amount <= 0m)
                    continue;

                if (IsCoreServiceTransaction(tx.Type))
                {
                    total += tx.Amount;
                }
            }

            return total;
        }

        public static bool MeetsTargetGrossRevenue(decimal coreServiceRevenue, decimal targetGrossRevenue)
        {
            return coreServiceRevenue >= targetGrossRevenue;
        }

        /// <summary>
        /// Evaluates daily Core Service Revenue against catalog-derived R_target for actual spawned counts.
        /// </summary>
        public static decimal EvaluatePerformanceRatio(
            decimal coreServiceRevenue,
            int level,
            int actualOpticalCount,
            int actualRepairCount,
            ICatalogProvider catalogProvider = null,
            decimal targetFactor = TARGET_FACTOR)
        {
            decimal target = CalculateTargetGrossRevenue(level, actualOpticalCount, actualRepairCount, catalogProvider, targetFactor);
            if (target <= 0m) return 1.0m;
            return Math.Round(coreServiceRevenue / target, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Evaluates daily Core Service Revenue against baseline catalog-derived R_target(L).
        /// </summary>
        public static decimal EvaluatePerformanceRatio(
            decimal dailyCoreServiceRevenue,
            int currentLevel,
            ICatalogProvider catalogProvider = null)
        {
            decimal target = CalculateTargetGrossRevenue(currentLevel, catalogProvider);
            if (target <= 0m) return 1.0m;
            return Math.Round(dailyCoreServiceRevenue / target, 2, MidpointRounding.AwayFromZero);
        }
    }
}

