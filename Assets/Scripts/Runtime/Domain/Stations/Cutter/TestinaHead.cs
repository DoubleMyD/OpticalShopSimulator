using System;

namespace OpticalShop.Domain.Stations.Cutter
{
    public enum TestinaType
    {
        Steel,    // Level 1: Clear lenses / Plastic frames (15 cuts)
        Carbide,  // Level 2: Blue-Cut / Metal frames (12 cuts)
        Diamond   // Level 3: Photochromic / Acetate frames (10 cuts)
    }

    public enum SpindleLedColor
    {
        Green,  // 100% - 50% wear
        Yellow, // 49% - 20% wear
        Red     // < 20% wear
    }

    /// <summary>
    /// Value Object / Entity tracking a Cutter Testina head's wear state and service life per GDD Section 7.2.
    /// </summary>
    public class TestinaHead
    {
        public TestinaType Type { get; }
        public int MaxCuts { get; }
        public int CutsRemaining { get; private set; }

        public float WearPercentage => MaxCuts > 0 ? (float)CutsRemaining / MaxCuts : 0f;
        public bool IsWornCritical => WearPercentage < 0.20f;
        public bool IsExhausted => CutsRemaining <= 0;

        public SpindleLedColor LedIndicator
        {
            get
            {
                if (WearPercentage >= 0.50f) return SpindleLedColor.Green;
                if (WearPercentage >= 0.20f) return SpindleLedColor.Yellow;
                return SpindleLedColor.Red;
            }
        }

        public TestinaHead(TestinaType type)
        {
            Type = type;
            MaxCuts = type switch
            {
                TestinaType.Steel => 15,
                TestinaType.Carbide => 12,
                TestinaType.Diamond => 10,
                _ => 15
            };
            CutsRemaining = MaxCuts;
        }

        public TestinaHead(TestinaType type, int cutsRemaining)
        {
            Type = type;
            MaxCuts = type switch
            {
                TestinaType.Steel => 15,
                TestinaType.Carbide => 12,
                TestinaType.Diamond => 10,
                _ => 15
            };
            CutsRemaining = Math.Max(0, Math.Min(MaxCuts, cutsRemaining));
        }

        public void ConsumeCut()
        {
            CutsRemaining = Math.Max(0, CutsRemaining - 1);
        }

        public bool IsCompatibleWithTier(int materialTier)
        {
            // Steel = Tier 1, Carbide = Tier 2, Diamond = Tier 3
            int headTier = Type switch
            {
                TestinaType.Steel => 1,
                TestinaType.Carbide => 2,
                TestinaType.Diamond => 3,
                _ => 1
            };
            return headTier >= materialTier;
        }
    }
}
