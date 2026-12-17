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
        Green,  // 100% - 50% remaining uses
        Yellow, // 49% - 20% remaining uses
        Red     // < 20% remaining uses
    }

    /// <summary>
    /// Value Object / Entity tracking a Cutter Testina head's wear state and service life per Master GDD §7.2.
    /// Thresholds are derived strictly from integer remaining uses.
    /// </summary>
    public class TestinaHead
    {
        public TestinaType Type { get; }
        public int MaxCuts { get; }
        public int CutsRemaining { get; private set; }

        public int NativeTier => Type switch
        {
            TestinaType.Steel => 1,
            TestinaType.Carbide => 2,
            TestinaType.Diamond => 3,
            _ => 1
        };

        public float WearPercentage => MaxCuts > 0 ? (float)CutsRemaining / MaxCuts : 0f;

        /// <summary>Below 20% remaining uses (derived from integer counts: CutsRemaining * 5 &lt; MaxCuts).</summary>
        public bool IsWornCritical => MaxCuts <= 0 || (CutsRemaining * 5 < MaxCuts);

        public bool IsExhausted => CutsRemaining <= 0;

        public SpindleLedColor LedIndicator
        {
            get
            {
                if (MaxCuts <= 0) return SpindleLedColor.Red;
                if (CutsRemaining * 2 >= MaxCuts) return SpindleLedColor.Green;  // >= 50%
                if (CutsRemaining * 5 >= MaxCuts) return SpindleLedColor.Yellow; // >= 20% and < 50%
                return SpindleLedColor.Red;                                      // < 20%
            }
        }

        public TestinaHead(TestinaType type)
        {
            Type = type;
            MaxCuts = GetMaxCuts(type);
            CutsRemaining = MaxCuts;
        }

        public TestinaHead(TestinaType type, int cutsRemaining)
        {
            Type = type;
            MaxCuts = GetMaxCuts(type);
            CutsRemaining = Math.Max(0, Math.Min(MaxCuts, cutsRemaining));
        }

        public static int GetMaxCuts(TestinaType type) => type switch
        {
            TestinaType.Steel => 15,
            TestinaType.Carbide => 12,
            TestinaType.Diamond => 10,
            _ => 15
        };

        public void ConsumeCut()
        {
            CutsRemaining = Math.Max(0, CutsRemaining - 1);
        }

        public bool IsCompatibleWithTier(int materialTier)
        {
            return NativeTier >= materialTier;
        }
    }
}
