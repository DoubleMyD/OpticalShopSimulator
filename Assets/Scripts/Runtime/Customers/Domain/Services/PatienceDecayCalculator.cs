using UnityEngine;
using DomainCustomerPatience = OpticalShop.Domain.Customers.CustomerPatience;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Adapter service delegating scene patience rate calculation to Master GDD §§6 &amp; 8
    /// constants on OpticalShop.Domain.Customers.CustomerPatience:
    /// - Seated: 1.0 u/s (otherwise archetype base rate: 1.4 / 2.0 / 2.8 u/s)
    /// - Multiplicative stack: Graffiti 1.25x, Blocked lanes 1.20x, Closing grace 2.00x
    /// - Cutter freeze overrides all modifiers to 0 (only in WaitingForGlassesState)
    /// </summary>
    public static class PatienceDecayCalculator
    {
        public const float DefaultBaseDecayRate = 2.0f; // Standard archetype default
        public const float SeatedDecayRate = DomainCustomerPatience.SEATED_DECAY_RATE;
        public const float GraffitiPenaltyMultiplier = DomainCustomerPatience.GRAFFITI_MULTIPLIER;
        public const float BlockedLaneMultiplier = DomainCustomerPatience.BLOCKED_LANE_MULTIPLIER;
        public const float ClosingTimeAcceleratedMultiplier = DomainCustomerPatience.CLOSING_GRACE_MULTIPLIER;
        public const float CleanGraffitiMultiplier = 1.0f;

        /// <summary>
        /// Calculates composite patience decay rate (units/second) aligned with Domain CustomerPatience.
        /// </summary>
        public static float CalculateDecayRate(
            float archetypeBaseRate,
            bool isSeated,
            bool hasGraffiti,
            bool hasBlockedLanes = false,
            bool isClosingGrace = false,
            bool isFrozen = false)
        {
            if (isFrozen)
                return 0f;

            float rate = isSeated ? SeatedDecayRate : Mathf.Max(0.1f, archetypeBaseRate);

            if (hasGraffiti)
                rate *= GraffitiPenaltyMultiplier;

            if (hasBlockedLanes)
                rate *= BlockedLaneMultiplier;

            if (isClosingGrace)
                rate *= ClosingTimeAcceleratedMultiplier;

            return rate;
        }
    }
}
