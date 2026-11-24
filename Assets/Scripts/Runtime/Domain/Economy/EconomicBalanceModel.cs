using System;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Master Economic Balancing Framework per GDD Section 11.
    /// Provides mathematical target revenue, daily traffic, and gross/net margins.
    /// </summary>
    public static class EconomicBalanceModel
    {
        public const decimal BASE_TARGET_REVENUE = 150.00m;
        public const double REVENUE_GROWTH_RATE = 0.45; // 45% daily gross target increase per level

        /// <summary>
        /// Calculates target gross revenue R_target(L) = 150.00 * (1 + 0.45)^(L - 1)
        /// </summary>
        public static decimal CalculateTargetGrossRevenue(int level)
        {
            if (level < 1) level = 1;
            double growth = Math.Pow(1.0 + REVENUE_GROWTH_RATE, level - 1);
            return Math.Round(BASE_TARGET_REVENUE * (decimal)growth, 2);
        }

        /// <summary>
        /// Evaluates daily performance against the GDD target gross.
        /// </summary>
        /// <returns>Ratio of earned revenue to target revenue (1.0 = on target).</returns>
        public static decimal EvaluatePerformanceRatio(decimal dailyGrossEarned, int currentLevel)
        {
            decimal target = CalculateTargetGrossRevenue(currentLevel);
            if (target <= 0m) return 1.0m;
            return Math.Round(dailyGrossEarned / target, 2);
        }
    }
}

