using System;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Rival
{
    /// <summary>
    /// Value object representing a night-phase sabotage operation or Commercial Buyout against LuxOptic Corp.
    /// Strictly adheres to Master GDD Section 8 table specifications.
    /// </summary>
    public class SabotageOperation
    {
        public SabotageType Type { get; }
        public string DisplayName { get; }
        public int RequiredRepLevel { get; }
        public decimal Cost { get; }
        public float VitalityDamagePercentage { get; }
        public float CatchRatePercentage { get; }
        public bool IsPrankOperation => Type != SabotageType.CommercialBuyout;

        public SabotageOperation(
            SabotageType type,
            string displayName,
            int requiredRepLevel,
            decimal cost,
            float vitalityDamagePercentage,
            float catchRatePercentage)
        {
            Type = type;
            DisplayName = displayName;
            RequiredRepLevel = requiredRepLevel;
            Cost = cost;
            VitalityDamagePercentage = vitalityDamagePercentage;
            CatchRatePercentage = catchRatePercentage;
        }

        public static readonly SabotageOperation SprayPaintFacade = new SabotageOperation(
            SabotageType.SprayPaintFacade,
            "Spray Paint Facade",
            requiredRepLevel: 2,
            cost: 25.00m,
            vitalityDamagePercentage: 10.0f,
            catchRatePercentage: 10.0f
        );

        public static readonly SabotageOperation BlockEntrance = new SabotageOperation(
            SabotageType.BlockEntrance,
            "Glue / Block Entrance",
            requiredRepLevel: 3,
            cost: 50.00m,
            vitalityDamagePercentage: 20.0f,
            catchRatePercentage: 25.0f
        );

        public static readonly SabotageOperation SwapDisplayLenses = new SabotageOperation(
            SabotageType.SwapDisplayLenses,
            "Swap Display Lenses",
            requiredRepLevel: 5,
            cost: 120.00m,
            vitalityDamagePercentage: 35.0f,
            catchRatePercentage: 45.0f
        );

        public static readonly SabotageOperation CommercialBuyout = new SabotageOperation(
            SabotageType.CommercialBuyout,
            "Commercial Buyout",
            requiredRepLevel: 6,
            cost: 10000.00m,
            vitalityDamagePercentage: 100.0f,
            catchRatePercentage: 0.0f
        );

        public static SabotageOperation GetDefinition(SabotageType type)
        {
            switch (type)
            {
                case SabotageType.SprayPaintFacade:
                    return SprayPaintFacade;
                case SabotageType.BlockEntrance:
                    return BlockEntrance;
                case SabotageType.SwapDisplayLenses:
                    return SwapDisplayLenses;
                case SabotageType.CommercialBuyout:
                    return CommercialBuyout;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), $"Unknown sabotage type {type}");
            }
        }
    }
}
