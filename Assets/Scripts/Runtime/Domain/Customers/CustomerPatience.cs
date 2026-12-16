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
            CurrentPatience = Math.Max(0f, Math.Min(MAX_PATIENCE, CurrentPatience + amount));
        }

        public void ApplyPercentagePenalty(float percentage) // e.g. 0.15f for -15%
        {
            float penalty = CurrentPatience * Math.Max(0f, percentage);
            CurrentPatience = Math.Max(0f, CurrentPatience - penalty);
        }

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, false, false, false);
        }

        /// <summary>
        /// Computes effective decay rate and deducts patience for deltaTime seconds.
        /// </summary>
        public void Tick(float deltaTime, bool hasActiveGraffiti, bool hasBoxClutterInLane, bool isPostClosingGrace)
        {
            if (IsFrozen || IsDepleted || deltaTime <= 0f) return;

            float decayRate;
            if (IsSeated)
            {
                decayRate = SEATED_DECAY_RATE;
            }
            else
            {
                decayRate = BaseDecayRate;
            }

            // Environmental multipliers (GDD Section 4, 6, 8)
            if (hasActiveGraffiti)
                decayRate *= 1.5f; // Graffiti penalty

            if (hasBoxClutterInLane)
                decayRate *= 1.2f; // Box clutter penalty

            if (isPostClosingGrace)
                decayRate *= 2.0f; // Post-grace closing window penalty

            CurrentPatience = Math.Max(0f, CurrentPatience - (decayRate * deltaTime));
        }
    }
}

