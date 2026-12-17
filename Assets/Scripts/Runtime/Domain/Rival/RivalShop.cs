using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Rival
{
    public struct DailyRivalResolutionResult
    {
        public bool Skipped { get; }
        public bool TargetMet { get; }
        public bool RecoveryBlockedBySabotage { get; }
        public float VitalityDelta { get; }
        public float VitalityAfter { get; }

        public DailyRivalResolutionResult(
            bool skipped,
            bool targetMet,
            bool recoveryBlockedBySabotage,
            float vitalityDelta,
            float vitalityAfter)
        {
            Skipped = skipped;
            TargetMet = targetMet;
            RecoveryBlockedBySabotage = recoveryBlockedBySabotage;
            VitalityDelta = vitalityDelta;
            VitalityAfter = vitalityAfter;
        }
    }

    /// <summary>
    /// Rival Optical Shop Aggregate Root (LuxOptic Corp) per Master GDD Sections 8, 9, 17 (D2, D15, D26), 20.6, and 20.13.
    /// Manages competitor vitality decay/recovery (100% -> 0%), Decision D26 transient sabotage authorization &amp;
    /// one-time completion, Morning incoming attacks with 2-day cooldown, and Commercial Buyout ($10,000 at Rep 6 + 0% Vitality).
    /// Pure C# domain model.
    /// </summary>
    public class RivalShop : Entity<string>
    {
        public const string DEFAULT_SHOP_NAME = "LuxOptic Corp";
        public const float DAILY_ORGANIC_DAMAGE_PERCENTAGE = 5.0f;
        public const float DAILY_NATURAL_RECOVERY_PERCENTAGE = 5.0f;
        public const float INCOMING_ATTACK_MIN_VITALITY_EXCLUSIVE = 25.0f;
        public const int INCOMING_ATTACK_COOLDOWN_DAYS = 2;
        public const int EARLIEST_INCOMING_ATTACK_DAY = 2;
        public const double MORNING_ATTACK_TRIGGER_PROBABILITY = 0.40;
        public const double THRIVING_GRAFFITI_WEIGHT = 0.60;
        public const decimal COMMERCIAL_BUYOUT_PRICE = 10000.00m;
        public const int COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL = 6;
        public const decimal GUARD_FINE_RATE = 0.20m;
        public const decimal GUARD_FINE_MIN = 30.00m;
        public const decimal GUARD_FINE_MAX = 250.00m;

        private readonly HashSet<SabotageType> _completedSabotages = new HashSet<SabotageType>();
        private readonly HashSet<SabotageType> _authorizedTonight = new HashSet<SabotageType>();

        public string ShopName { get; private set; }
        public float Vitality { get; private set; }
        public RivalVitalityState State { get; private set; }
        public bool BuyoutComplete { get; private set; }
        public bool IsAcquired => BuyoutComplete;
        public int LastIncomingAttackDay { get; private set; }
        public bool SabotageCompletedToday { get; private set; }

        public IReadOnlyCollection<SabotageType> CompletedSabotages => _completedSabotages;
        public IReadOnlyCollection<SabotageType> AuthorizedTonight => _authorizedTonight;

        public IncomingAttackStatus Attacks { get; private set; }

        public RivalShop(
            string id = "rival_primary",
            string shopName = DEFAULT_SHOP_NAME,
            float initialVitality = 100.0f,
            bool buyoutComplete = false,
            IncomingAttackStatus attacks = null,
            int lastIncomingAttackDay = 0,
            IEnumerable<SabotageType> completedSabotages = null) : base(id)
        {
            ShopName = string.IsNullOrWhiteSpace(shopName) ? DEFAULT_SHOP_NAME : shopName;
            Vitality = Math.Max(0.0f, Math.Min(100.0f, initialVitality));
            BuyoutComplete = buyoutComplete;
            LastIncomingAttackDay = Math.Max(0, lastIncomingAttackDay);
            Attacks = attacks ?? new IncomingAttackStatus();
            if (completedSabotages != null)
            {
                foreach (var op in completedSabotages)
                {
                    if (op != SabotageType.CommercialBuyout)
                    {
                        _completedSabotages.Add(op);
                    }
                }
            }
            RecalculateState();
        }

        public bool IsSabotageCompleted(SabotageType type) => _completedSabotages.Contains(type);

        public bool IsSabotageAuthorizedTonight(SabotageType type) => _authorizedTonight.Contains(type);

        /// <summary>
        /// Decision D26: Authorizes a one-time prank sabotage node for the current Night Phase.
        /// Sets transient in-memory authorization only — never debits cash and is never persisted.
        /// </summary>
        public Result AuthorizeSabotageTonight(SabotageType type, int currentRepLevel)
        {
            if (type == SabotageType.CommercialBuyout)
                return Result.Failure("Commercial Buyout is executed via the Laptop Hub and cannot be authorized as a night prank.");

            if (BuyoutComplete)
                return Result.Failure("Rival shop has already been permanently bought out.");

            if (Vitality <= 0.0f)
                return Result.Failure("LuxOptic Corp is already bankrupt; sabotage nodes are disabled.");

            var opDef = SabotageOperation.GetDefinition(type);
            if (!UnlockMatrix.IsSabotageUnlocked(type, currentRepLevel))
                return Result.Failure($"Sabotage '{opDef.DisplayName}' requires Reputation Level {opDef.RequiredRepLevel} (Current: {currentRepLevel}).");

            if (_completedSabotages.Contains(type))
                return Result.Failure($"Sabotage '{opDef.DisplayName}' has already been completed on this save.");

            _authorizedTonight.Add(type);
            AddDomainEvent(new SabotageAuthorizedDomainEvent(type));
            return Result.Success();
        }

        public Result CanCommitSabotage(SabotageType type)
        {
            if (type == SabotageType.CommercialBuyout)
                return Result.Failure("Commercial Buyout is not a night prank operation.");

            if (BuyoutComplete)
                return Result.Failure("Rival shop has already been permanently bought out.");

            if (Vitality <= 0.0f)
                return Result.Failure("LuxOptic Corp is already bankrupt; sabotage nodes are disabled.");

            if (_completedSabotages.Contains(type))
                return Result.Failure($"Sabotage '{SabotageOperation.GetDefinition(type).DisplayName}' has already been completed.");

            if (!_authorizedTonight.Contains(type))
                return Result.Failure($"Sabotage '{SabotageOperation.GetDefinition(type).DisplayName}' is not authorized for tonight.");

            return Result.Success();
        }

        /// <summary>
        /// Decision D26: Commits an authorized prank sabotage on successful 3D execution,
        /// marking it permanently completed, recording SabotageCompletedToday, and applying immediate Vitality damage.
        /// </summary>
        public Result CompleteAuthorizedSabotage(SabotageType type)
        {
            var canCommit = CanCommitSabotage(type);
            if (canCommit.IsFailure)
                return canCommit;

            var opDef = SabotageOperation.GetDefinition(type);
            _authorizedTonight.Remove(type);
            _completedSabotages.Add(type);
            SabotageCompletedToday = true;

            return ApplyVitalityDamage(opDef.VitalityDamagePercentage, opDef.DisplayName);
        }

        /// <summary>
        /// Decision D26: Cancels/aborts a sabotage attempt (player cancel or caught by guard) without setting
        /// SabotageCompleted[id], leaving the prank retryable during the same night or on any future night.
        /// </summary>
        public void AbortSabotageAttempt(SabotageType type, string reason = "Sabotage attempt cancelled")
        {
            if (type == SabotageType.CommercialBuyout)
                return;

            AddDomainEvent(new SabotageAttemptAbortedDomainEvent(type, reason));
        }

        /// <summary>
        /// Computes the municipal catch fine: min(wallet.Balance, clamp(0.20 * wallet.Balance, $30, $250)).
        /// Returns 0m when wallet balance is $0.
        /// </summary>
        public static decimal CalculateGuardCatchFine(decimal currentWalletBalance)
        {
            if (currentWalletBalance <= 0m)
                return 0m;

            decimal twentyPercent = Math.Round(currentWalletBalance * GUARD_FINE_RATE, 2, MidpointRounding.AwayFromZero);
            decimal clamped = Math.Max(GUARD_FINE_MIN, Math.Min(GUARD_FINE_MAX, twentyPercent));
            return Math.Min(currentWalletBalance, clamped);
        }

        public Result ApplyVitalityDamage(float damagePercentage, string reason)
        {
            if (BuyoutComplete)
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
            if (BuyoutComplete || Vitality <= 0.0f || Vitality >= 100.0f)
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

        /// <summary>
        /// Daily Rival Resolution at Bed (after Night sabotage) per Master GDD §9 &amp; D15:
        /// - CoreServiceRevenue >= R_target -> -5% Vitality (stacks with sabotage).
        /// - Else if !SabotageCompletedToday &amp;&amp; Vitality > 0 -> +5% recovery (capped at 100%).
        /// - Vitality == 0% is terminal (Bankrupt) and never recovers.
        /// </summary>
        public DailyRivalResolutionResult ResolveDailyPerformance(decimal coreServiceRevenue, decimal dailyTargetRevenue)
        {
            if (BuyoutComplete || Vitality <= 0.0f)
            {
                return new DailyRivalResolutionResult(
                    skipped: true,
                    targetMet: false,
                    recoveryBlockedBySabotage: false,
                    vitalityDelta: 0f,
                    vitalityAfter: Vitality);
            }

            float before = Vitality;
            bool targetMet = EconomicBalanceModel.MeetsTargetGrossRevenue(coreServiceRevenue, dailyTargetRevenue);

            if (targetMet)
            {
                ApplyVitalityDamage(DAILY_ORGANIC_DAMAGE_PERCENTAGE, "Daily R_target achieved (-5% organic market pressure)");
                return new DailyRivalResolutionResult(
                    skipped: false,
                    targetMet: true,
                    recoveryBlockedBySabotage: false,
                    vitalityDelta: Vitality - before,
                    vitalityAfter: Vitality);
            }

            if (SabotageCompletedToday)
            {
                return new DailyRivalResolutionResult(
                    skipped: false,
                    targetMet: false,
                    recoveryBlockedBySabotage: true,
                    vitalityDelta: 0f,
                    vitalityAfter: Vitality);
            }

            ApplyDailyNaturalRecovery();
            return new DailyRivalResolutionResult(
                skipped: false,
                targetMet: false,
                recoveryBlockedBySabotage: false,
                vitalityDelta: Vitality - before,
                vitalityAfter: Vitality);
        }

        /// <summary>
        /// Resets daily transient flags when advancing to the next day (GDD §§8–9 &amp; D26).
        /// </summary>
        public void ResetDailyTransientState()
        {
            _authorizedTonight.Clear();
            SabotageCompletedToday = false;
        }

        /// <summary>
        /// Checks GDD §§8–9 eligibility for Morning incoming attacks:
        /// !BuyoutComplete, Vitality &gt; 25%, CurrentDay &gt;= 2 (Day 1 protected), and CurrentDay - LastIncomingAttackDay &gt;= 2.
        /// </summary>
        public bool CanTriggerIncomingAttack(int currentDay)
        {
            if (BuyoutComplete)
                return false;

            if (Vitality <= INCOMING_ATTACK_MIN_VITALITY_EXCLUSIVE)
                return false;

            if (currentDay < EARLIEST_INCOMING_ATTACK_DAY)
                return false;

            return (currentDay - LastIncomingAttackDay) >= INCOMING_ATTACK_COOLDOWN_DAYS;
        }

        /// <summary>
        /// Performs the single 40% Morning incoming attack check (GDD §§8, 9, 20.6).
        /// On trigger: Thriving rolls 60% Graffiti / 40% Sidewalk Promoter; Struggling selects 100% Graffiti.
        /// Updates LastIncomingAttackDay = currentDay ONLY when an attack actually triggers.
        /// </summary>
        public IncomingAttackType? TryRollMorningIncomingAttack(int currentDay, IRandomProvider randomProvider)
        {
            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            if (!CanTriggerIncomingAttack(currentDay))
                return null;

            // Single 40% trigger roll
            if (randomProvider.NextDouble() >= MORNING_ATTACK_TRIGGER_PROBABILITY)
                return null;

            IncomingAttackType chosenAttack;
            if (State == RivalVitalityState.Thriving)
            {
                chosenAttack = randomProvider.NextDouble() < THRIVING_GRAFFITI_WEIGHT
                    ? IncomingAttackType.Graffiti
                    : IncomingAttackType.SidewalkPromoter;
            }
            else
            {
                // Struggling (50%–26%): 100% Graffiti (Sidewalk Promoter disabled)
                chosenAttack = IncomingAttackType.Graffiti;
            }

            if (chosenAttack == IncomingAttackType.Graffiti)
            {
                int tags = randomProvider.Next(3, 5); // 3–4 decals per GDD §8 & §20.6
                Attacks.ApplyGraffiti(tags);
                AddDomainEvent(new IncomingAttackTriggeredDomainEvent(
                    IncomingAttackType.Graffiti,
                    $"LuxOptic Corp vandals applied {tags} graffiti decals. Customer patience decay 1.25x and -5 XP/checkout until cleaned."));
            }
            else
            {
                Attacks.DeployPromoter();
                AddDomainEvent(new IncomingAttackTriggeredDomainEvent(
                    IncomingAttackType.SidewalkPromoter,
                    "LuxOptic Corp Sidewalk Promoter active! 30% of future optical roster entries suppressed until dismissed."));
            }

            LastIncomingAttackDay = currentDay;
            return chosenAttack;
        }

        public Result AcquireShop(decimal buyoutPaid, int currentRepLevel = COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL)
        {
            if (BuyoutComplete)
                return Result.Failure("Rival shop is already acquired.");

            if (currentRepLevel < COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL)
                return Result.Failure($"Commercial Buyout requires Reputation Level {COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL} (Current: {currentRepLevel}).");

            if (Vitality > 0.0f)
                return Result.Failure($"Cannot buy out rival shop while Vitality is above 0% (Current: {Vitality:F1}%).");

            if (buyoutPaid < COMMERCIAL_BUYOUT_PRICE)
                return Result.Failure($"Insufficient buyout price. Required: ${COMMERCIAL_BUYOUT_PRICE:F2}, Offered: ${buyoutPaid:F2}.");

            BuyoutComplete = true;
            _authorizedTonight.Clear();
            RecalculateState();

            // Clear any lingering attacks
            Attacks.CleanAllGraffiti();
            Attacks.DismissPromoter();

            AddDomainEvent(new RivalAcquiredDomainEvent(Id, buyoutPaid));
            return Result.Success();
        }

        public void LoadState(
            float vitality,
            bool buyoutComplete,
            bool hasGraffiti,
            int graffitiCount,
            bool hasSidewalkPromoter,
            int lastIncomingAttackDay = 0,
            IEnumerable<SabotageType> completedSabotages = null)
        {
            Vitality = Math.Max(0.0f, Math.Min(100.0f, vitality));
            BuyoutComplete = buyoutComplete;
            LastIncomingAttackDay = Math.Max(0, lastIncomingAttackDay);
            Attacks = new IncomingAttackStatus(hasGraffiti, graffitiCount, hasSidewalkPromoter);

            _completedSabotages.Clear();
            if (completedSabotages != null)
            {
                foreach (var op in completedSabotages)
                {
                    if (op != SabotageType.CommercialBuyout)
                    {
                        _completedSabotages.Add(op);
                    }
                }
            }

            // Decision D26: transient flags are never persisted and always start false on load.
            _authorizedTonight.Clear();
            SabotageCompletedToday = false;

            RecalculateState();
        }

        private void RecalculateState()
        {
            if (Vitality <= 0.0f)
            {
                State = RivalVitalityState.Bankrupt;
            }
            else if (Vitality <= 25.0f)
            {
                State = RivalVitalityState.Failing;
            }
            else if (Vitality <= 50.0f)
            {
                State = RivalVitalityState.Struggling;
            }
            else
            {
                State = RivalVitalityState.Thriving;
            }
        }
    }
}
