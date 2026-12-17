using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Value Object / Entity component tracking customer patience, posture buffs,
    /// environmental multipliers, and freeze rules per GDD Section 6.
    /// </summary>
    public class CustomerPatience : ISimulationTickable
    {
        public const float MAX_PATIENCE = 100f;
        public const float SEATED_DECAY_RATE = 1.0f; // 1.0 u/sec buff while seated (GDD Section 6)
        public const float GRAFFITI_MULTIPLIER = 1.25f;
        public const float BLOCKED_LANE_MULTIPLIER = 1.20f;
        public const float CLOSING_GRACE_MULTIPLIER = 2.00f;

        public float CurrentPatience { get; private set; }
        public float BaseDecayRate { get; private set; }
        public bool IsSeated { get; private set; }
        public bool IsFrozen { get; private set; }

        public float NormalizedPatience => Math.Max(0f, Math.Min(1f, CurrentPatience / MAX_PATIENCE));
        public bool IsDepleted => CurrentPatience <= 0f;

        public CustomerPatience(float baseDecayRate, float initialPatience = MAX_PATIENCE)
        {
            BaseDecayRate = Math.Max(0.1f, baseDecayRate);
            CurrentPatience = Math.Max(0f, Math.Min(MAX_PATIENCE, initialPatience));
            IsSeated = false;
            IsFrozen = false;
        }

        public void SetSeated(bool seated)
        {
            IsSeated = seated;
        }

        public void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
        }

        public void AddPatience(float amount)
        {
            if (amount <= 0f) return;
            CurrentPatience = Math.Max(0f, Math.Min(MAX_PATIENCE, CurrentPatience + amount));
        }

        public void SubtractPatience(float amount)
        {
            if (amount <= 0f) return;
            CurrentPatience = Math.Max(0f, CurrentPatience - amount);
        }

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, false, false, false);
        }

        /// <summary>
        /// Computes effective decay rate (u/sec) with multiplicative modifiers per Master GDD §§6 &amp; 8.
        /// Frozen state overrides all modifiers to 0.
        /// </summary>
        public float CalculateEffectiveDecayRate(bool hasActiveGraffiti, bool hasBlockedLanes, bool isClosingGrace)
        {
            if (IsFrozen)
                return 0f;

            float decayRate = IsSeated ? SEATED_DECAY_RATE : BaseDecayRate;

            if (hasActiveGraffiti)
                decayRate *= GRAFFITI_MULTIPLIER;

            if (hasBlockedLanes)
                decayRate *= BLOCKED_LANE_MULTIPLIER;

            if (isClosingGrace)
                decayRate *= CLOSING_GRACE_MULTIPLIER;

            return decayRate;
        }

        /// <summary>
        /// Computes effective decay rate and deducts patience for deltaTime seconds.
        /// </summary>
        public void Tick(float deltaTime, bool hasActiveGraffiti, bool hasBoxClutterInLane, bool isPostClosingGrace)
        {
            if (IsFrozen || IsDepleted || deltaTime <= 0f) return;

            float decayRate = CalculateEffectiveDecayRate(hasActiveGraffiti, hasBoxClutterInLane, isPostClosingGrace);
            CurrentPatience = Math.Max(0f, CurrentPatience - (decayRate * deltaTime));
        }
    }
}

