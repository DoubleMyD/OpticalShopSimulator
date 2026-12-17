using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Domain.Economy
{
    public class ReputationChangedDomainEvent : IDomainEvent
    {
        public int PreviousLevel { get; }
        public int NewLevel { get; }
        public int CurrentXP { get; }
        public int XPDelta { get; }
        public string Reason { get; }
        public bool LeveledUp => NewLevel > PreviousLevel;
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public ReputationChangedDomainEvent(int previousLevel, int newLevel, int currentXP, int xpDelta, string reason)
        {
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
            CurrentXP = currentXP;
            XPDelta = xpDelta;
            Reason = reason;
        }
    }

    /// <summary>
    /// Aggregate Root managing Shop Reputation (XP) and Level progression (Levels 1-6)
    /// adhering strictly to Master GDD Sections 3, 7.3, 11, 13, and 17 (D8).
    /// Pure C# domain model.
    /// </summary>
    public class ReputationEngine : Entity<string>
    {
        public const int MAX_LEVEL = 6;

        // Master GDD §3 Unified Shop Reputation (XP) Ledger
        public const int XP_OPTICAL_SALE = 10;
        public const int XP_PERFECT_FIT_BONUS = 15;
        public const int XP_SUPER_DEAL_BONUS = 5;
        public const int XP_REPAIR_LOOSE_SCREW = 5;
        public const int XP_REPAIR_BENT_FRAME = 5;
        public const int XP_REPAIR_BROKEN_ARM = 8;
        public const int XP_REPAIR_PERFECT_BONUS = 5;
        public const int XP_OVER_BUDGET_PENALTY = -5;
        public const int XP_FAILED_REPAIR_PENALTY = -5;
        public const int XP_OUT_OF_STOCK = 0;
        public const int XP_GRAFFITI_CHECKOUT_PENALTY = -5;
        public const int XP_WALKOUT_PENALTY = -15;
        public const int XP_PATROL_BROKE_PENALTY = -25;

        public static readonly IReadOnlyList<ReputationLevel> Levels = new List<ReputationLevel>
        {
            new ReputationLevel(1, 0, "Neighborhood Shop", 5, 290.25m, 222.50m),
            new ReputationLevel(2, 300, "Recognized Optician", 7, 537.00m, 386.67m),
            new ReputationLevel(3, 800, "Precision Studio", 9, 725.25m, 525.83m),
            new ReputationLevel(4, 1600, "Specialized Atelier", 11, 1175.25m, 840.83m),
            new ReputationLevel(5, 3000, "Elite Optical Lab", 13, 1482.00m, 1063.33m),
            new ReputationLevel(6, 5000, "Urban Flagship", 16, 1905.00m, 1358.33m)
        }.AsReadOnly();

        public int CurrentXP { get; private set; }
        public int CurrentLevel { get; private set; } = 1;
        public int PendingLevel { get; private set; } = 1;
        public bool HasPendingLevelUp => PendingLevel > CurrentLevel;
        public int CurrentLevelMinXP => Levels[CurrentLevel - 1].XPRequired;

        public ReputationLevel CurrentLevelInfo => Levels[CurrentLevel - 1];

        public int XPForNextLevel
        {
            get
            {
                if (CurrentLevel >= MAX_LEVEL) return Levels[MAX_LEVEL - 1].XPRequired;
                return Levels[CurrentLevel].XPRequired;
            }
        }

        public float NormalizedLevelProgress
        {
            get
            {
                if (CurrentLevel >= MAX_LEVEL) return 1.0f;
                int currentThreshold = Levels[CurrentLevel - 1].XPRequired;
                int nextThreshold = Levels[CurrentLevel].XPRequired;
                int span = nextThreshold - currentThreshold;
                if (span <= 0) return 1.0f;
                return Math.Max(0f, Math.Min(1f, (float)(CurrentXP - currentThreshold) / span));
            }
        }

        public ReputationEngine(int initialXP = 0) : base("singleton_reputation")
        {
            CurrentXP = Math.Max(0, initialXP);
            CurrentLevel = CalculateLevelForXP(CurrentXP);
            PendingLevel = CurrentLevel;
        }

        public void AddXP(int amount, string reason, DayPhase currentPhase)
        {
            AddXP(amount, reason, currentPhase == DayPhase.Open);
        }

        public void AddXP(int amount, string reason, bool deferLevelUp = false)
        {
            if (amount == 0) return;

            int prevLevel = CurrentLevel;
            int prevXP = CurrentXP;

            // GDD §3 & D8: Reputation level never decreases; negative deltas floor at current level threshold.
            CurrentXP = amount < 0
                ? Math.Max(CurrentLevelMinXP, CurrentXP + amount)
                : CurrentXP + amount;

            int earnedLevel = Math.Max(CurrentLevel, CalculateLevelForXP(CurrentXP));

            if (deferLevelUp)
            {
                PendingLevel = earnedLevel;
            }
            else
            {
                CurrentLevel = earnedLevel;
                PendingLevel = CurrentLevel;
            }

            AddDomainEvent(new ReputationChangedDomainEvent(prevLevel, CurrentLevel, CurrentXP, CurrentXP - prevXP, reason));
        }

        /// <summary>
        /// Applies any level-up accumulated during DayPhase.Open when Night Phase begins (GDD §3 & D8).
        /// </summary>
        public bool ApplyDeferredLevelUp()
        {
            int targetLevel = Math.Max(CurrentLevel, CalculateLevelForXP(CurrentXP));
            if (targetLevel <= CurrentLevel)
            {
                PendingLevel = CurrentLevel;
                return false;
            }

            int prevLevel = CurrentLevel;
            CurrentLevel = Math.Min(MAX_LEVEL, targetLevel);
            PendingLevel = CurrentLevel;

            AddDomainEvent(new ReputationChangedDomainEvent(
                prevLevel,
                CurrentLevel,
                CurrentXP,
                0,
                $"Deferred level-up applied at Night start (Level {prevLevel} -> {CurrentLevel})"));
            return true;
        }

        // === Explicit Master GDD §3 & §7.3 XP Operations ===

        /// <summary>Successful optical sale (+10 XP) with optional super deal (+5 XP), perfect fit (+15 XP, even on Accepted Markup), and graffiti (-5 XP).</summary>
        public void RecordSuccessfulSale(bool isSuperDeal, bool isPerfectFit, bool hadGraffitiActive, DayPhase currentPhase = DayPhase.Night)
        {
            int total = XP_OPTICAL_SALE;
            if (isSuperDeal) total += XP_SUPER_DEAL_BONUS;
            if (isPerfectFit) total += XP_PERFECT_FIT_BONUS;
            if (hadGraffitiActive) total += XP_GRAFFITI_CHECKOUT_PENALTY;

            AddXP(total, $"Sale (SuperDeal={isSuperDeal}, PerfectFit={isPerfectFit}, Graffiti={hadGraffitiActive})", currentPhase);
        }

        /// <summary>Completed repair bench job (+5 Loose Screw/Bent Frame, +8 Broken Arm, +5 1st-attempt Perfect Repair, or -5 on 2nd-strike failure).</summary>
        public void RecordRepairJob(
            RepairTaskType taskType,
            bool success,
            bool isFirstAttemptPerfect = false,
            bool hadGraffitiActive = false,
            DayPhase currentPhase = DayPhase.Night)
        {
            int delta;
            if (!success)
            {
                delta = XP_FAILED_REPAIR_PENALTY;
            }
            else
            {
                delta = taskType == RepairTaskType.BrokenArm
                    ? XP_REPAIR_BROKEN_ARM
                    : (taskType == RepairTaskType.BentFrame ? XP_REPAIR_BENT_FRAME : XP_REPAIR_LOOSE_SCREW);

                if (isFirstAttemptPerfect)
                    delta += XP_REPAIR_PERFECT_BONUS;

                if (hadGraffitiActive)
                    delta += XP_GRAFFITI_CHECKOUT_PENALTY;
            }

            AddXP(delta, $"Repair ({taskType}, Success={success}, Perfect={isFirstAttemptPerfect}, Graffiti={hadGraffitiActive})", currentPhase);
        }

        /// <summary>Backward-compatible overload defaulting to Loose Screw (+5 XP on success, -5 XP on failure).</summary>
        public void RecordRepairJob(bool success, DayPhase currentPhase = DayPhase.Night)
        {
            RecordRepairJob(RepairTaskType.LooseScrew, success, isFirstAttemptPerfect: false, hadGraffitiActive: false, currentPhase: currentPhase);
        }

        /// <summary>Lost sale due to out-of-stock at order generation (0 XP, ExitNeutralState).</summary>
        public void RecordOutOfStock(DayPhase currentPhase = DayPhase.Night)
        {
            AddXP(XP_OUT_OF_STOCK, "Lost sale (Out of Stock)", currentPhase);
        }

        /// <summary>Exterior graffiti checkout penalty (-5 XP).</summary>
        public void RecordGraffitiCheckoutPenalty(DayPhase currentPhase = DayPhase.Night)
        {
            AddXP(XP_GRAFFITI_CHECKOUT_PENALTY, "Checkout completed with active exterior graffiti", currentPhase);
        }

        /// <summary>Customer walkout (-15 XP penalty).</summary>
        public void RecordAngryWalkout(string reason = "Patience depleted", DayPhase currentPhase = DayPhase.Night)
        {
            AddXP(XP_WALKOUT_PENALTY, $"Walkout: {reason}", currentPhase);
        }

        /// <summary>Customer rejects high price markup at front desk (-5 XP penalty).</summary>
        public void RecordPriceRejection(DayPhase currentPhase = DayPhase.Night)
        {
            AddXP(XP_OVER_BUDGET_PENALTY, "Pre-service high price rejection", currentPhase);
        }

        /// <summary>Caught by night patrol with $0 in wallet (-25 XP penalty).</summary>
        public void RecordPatrolBrokePenalty(DayPhase currentPhase = DayPhase.Night)
        {
            AddXP(XP_PATROL_BROKE_PENALTY, "Caught by patrol while broke", currentPhase);
        }

        private static int CalculateLevelForXP(int xp)
        {
            int calculatedLevel = 1;
            for (int i = 0; i < Levels.Count; i++)
            {
                if (xp >= Levels[i].XPRequired)
                {
                    calculatedLevel = Levels[i].Level;
                }
                else
                {
                    break;
                }
            }
            return Math.Min(MAX_LEVEL, calculatedLevel);
        }

        public void LoadXP(int xp)
        {
            CurrentXP = Math.Max(0, xp);
            CurrentLevel = CalculateLevelForXP(CurrentXP);
            PendingLevel = CurrentLevel;
        }

        /// <summary>
        /// Restores full reputation state including persisted level and pending deferred level-up.
        /// </summary>
        public void LoadState(int currentXP, int currentLevel, int pendingLevel)
        {
            CurrentXP = Math.Max(0, currentXP);
            int calculatedLevel = CalculateLevelForXP(CurrentXP);
            CurrentLevel = currentLevel >= 1 && currentLevel <= MAX_LEVEL
                ? currentLevel
                : calculatedLevel;

            if (CurrentXP < Levels[CurrentLevel - 1].XPRequired)
                CurrentXP = Levels[CurrentLevel - 1].XPRequired;

            int effectivePending = pendingLevel >= CurrentLevel && pendingLevel <= MAX_LEVEL
                ? pendingLevel
                : Math.Max(CurrentLevel, calculatedLevel);

            PendingLevel = Math.Max(CurrentLevel, Math.Min(MAX_LEVEL, effectivePending));
        }
    }
}

