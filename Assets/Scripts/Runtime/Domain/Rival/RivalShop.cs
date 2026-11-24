using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Rival
{
    /// <summary>
    /// Rival Optical Shop Aggregate Root per GDD Section 9.
    /// Manages competitor vitality decay/recovery (100% -> 0%), storefront state degradation,
    /// incoming attacks (graffiti, bouncer), and Commercial Buyout acquisition ($10,000).
    /// Pure C# domain model.
    /// </summary>
    public class RivalShop : Entity<string>
    {
        public const float DAILY_NATURAL_RECOVERY_PERCENTAGE = 5.0f;
        public const decimal COMMERCIAL_BUYOUT_PRICE = 10000.00m;

        public string ShopName { get; private set; }
        public float Vitality { get; private set; }
        public RivalVitalityState State { get; private set; }
        public bool IsAcquired { get; private set; }

        public IncomingAttackStatus Attacks { get; private set; }

        public RivalShop(
            string id = "rival_primary",
            string shopName = "Luce & Visione Megastore",
            float initialVitality = 100.0f,
            bool isAcquired = false,
            IncomingAttackStatus attacks = null) : base(id)
        {
            ShopName = string.IsNullOrWhiteSpace(shopName) ? "Rival Optical" : shopName;
            Vitality = Math.Max(0.0f, Math.Min(100.0f, initialVitality));
            IsAcquired = isAcquired;
            Attacks = attacks ?? new IncomingAttackStatus();
            RecalculateState();
        }

        public Result ApplyVitalityDamage(float damagePercentage, string reason)
        {
            if (IsAcquired)
                return Result.Failure("Rival shop has already been permanently bought out.");

            if (damagePercentage <= 0f)
                return Result.Failure("Damage percentage must be positive.");

            float prevVitality = Vitality;
            var prevState = State;

            Vitality = Math.Max(0.0f, Vitality - damagePercentage);
            RecalculateState();

            AddDomainEvent(new RivalVitalityChangedDomainEvent(Id, prevVitality, Vitality, -damagePercentage, reason));

            if (prevState != State)
            {
                AddDomainEvent(new RivalStateChangedDomainEvent(Id, prevState, State));
            }

            return Result.Success();
        }

        public void ApplyDailyNaturalRecovery()
        {
            if (IsAcquired || Vitality <= 0.0f || Vitality >= 100.0f)
                return;

            float prevVitality = Vitality;
            var prevState = State;

            Vitality = Math.Min(100.0f, Vitality + DAILY_NATURAL_RECOVERY_PERCENTAGE);
            RecalculateState();

            AddDomainEvent(new RivalVitalityChangedDomainEvent(Id, prevVitality, Vitality, DAILY_NATURAL_RECOVERY_PERCENTAGE, "Daily natural recovery (+5%)"));

            if (prevState != State)
            {
                AddDomainEvent(new RivalStateChangedDomainEvent(Id, prevState, State));
            }
        }

        public Result AcquireShop(decimal buyoutPaid)
        {
            if (IsAcquired)
                return Result.Failure("Rival shop is already acquired.");

            if (Vitality > 0.0f)
                return Result.Failure($"Cannot buy out rival shop while Vitality is above 0% (Current: {Vitality:F1}%).");

            if (buyoutPaid < COMMERCIAL_BUYOUT_PRICE)
                return Result.Failure($"Insufficient buyout price. Required: ${COMMERCIAL_BUYOUT_PRICE:F2}, Offered: ${buyoutPaid:F2}.");

            IsAcquired = true;
            RecalculateState();

            // Clear any lingering attacks
            Attacks.CleanAllGraffiti();
            Attacks.DismissBouncer();

            AddDomainEvent(new RivalAcquiredDomainEvent(Id, buyoutPaid));
            return Result.Success();
        }

        public void LoadState(float vitality, bool isAcquired, bool hasGraffiti, int graffitiCount, bool hasBouncer)
        {
            Vitality = Math.Max(0.0f, Math.Min(100.0f, vitality));
            IsAcquired = isAcquired;
            Attacks = new IncomingAttackStatus(hasGraffiti, graffitiCount, hasBouncer);
            RecalculateState();
        }

        private void RecalculateState()
        {
            if (Vitality <= 0.0f)
            {
                State = RivalVitalityState.Condemned;
            }
            else if (Vitality <= 25.0f)
            {
                State = RivalVitalityState.Boarded;
            }
            else if (Vitality <= 50.0f)
            {
                State = RivalVitalityState.Distressed;
            }
            else
            {
                State = RivalVitalityState.FullOperations;
            }
        }
    }
}
