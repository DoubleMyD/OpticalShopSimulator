using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Pure domain service implementing the GDD Section 6 Dynamic Patience Decay Formula:
    /// D_current = D_base * M_posture * M_graffiti * M_bouncer * M_closing * M_custom
    /// </summary>
    public static class PatienceDecayCalculator
    {
        public const float DefaultBaseDecayRate = 2.0f; // 2.0 units/sec = 50s lifespan on 100 max patience
        public const float SeatedPostureMultiplier = 1.0f;
        public const float StandingPostureMultiplier = 2.0f;
        public const float GraffitiPenaltyMultiplier = 1.5f;
        public const float CleanGraffitiMultiplier = 1.0f;
        public const float ClosingTimeAcceleratedMultiplier = 2.0f;

        /// <summary>
        /// Calculates composite patience decay rate (units/second).
        /// </summary>
        public static float CalculateDecayRate(
            float baseRate,
            bool isSeated,
            bool hasGraffiti,
            float bouncerMultiplier = 1.0f,
            bool isClosingAccelerated = false,
            float customMultiplier = 1.0f)
        {
            float mPosture = isSeated ? SeatedPostureMultiplier : StandingPostureMultiplier;
            float mGraffiti = hasGraffiti ? GraffitiPenaltyMultiplier : CleanGraffitiMultiplier;
            float mBouncer = Mathf.Max(0.1f, bouncerMultiplier);
            float mClosing = isClosingAccelerated ? ClosingTimeAcceleratedMultiplier : 1.0f;
            float mCustom = Mathf.Max(0f, customMultiplier);

            return baseRate * mPosture * mGraffiti * mBouncer * mClosing * mCustom;
        }
    }
}

