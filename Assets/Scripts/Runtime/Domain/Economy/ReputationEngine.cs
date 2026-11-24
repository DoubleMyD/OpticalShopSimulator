using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;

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
    /// adhering strictly to GDD Section 3 and Section 11/13.
    /// Pure C# domain model.
    /// </summary>
    public class ReputationEngine : Entity<string>
    {
        public const int MAX_LEVEL = 6;

        public static readonly IReadOnlyList<ReputationLevel> Levels = new List<ReputationLevel>
        {
            new ReputationLevel(1, 0, "Boutique Avviata", 6, 150.00m, 85.00m),
            new ReputationLevel(2, 300, "Ottica Riconosciuta", 10, 217.50m, 130.00m),
            new ReputationLevel(3, 800, "Studio di Precisione", 14, 315.38m, 195.00m),
            new ReputationLevel(4, 1600, "Atelier Specializzato", 18, 457.29m, 285.00m),
            new ReputationLevel(5, 3000, "Laboratorio d'Élite", 24, 663.08m, 420.00m),
            new ReputationLevel(6, 5000, "Punto di Riferimento Urbano", 30, 961.46m, 610.00m)
        }.AsReadOnly();

        public int CurrentXP { get; private set; }
        public int CurrentLevel { get; private set; } = 1;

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
            RecalculateLevel();
        }

        public void AddXP(int amount, string reason)
        {
            if (amount == 0) return;

            int prevLevel = CurrentLevel;
            CurrentXP = Math.Max(0, CurrentXP + amount);
            RecalculateLevel();

            AddDomainEvent(new ReputationChangedDomainEvent(prevLevel, CurrentLevel, CurrentXP, amount, reason));
        }

        // === Explicit GDD v3.0 XP Operations ===

        /// <summary>Successful customer sale (+10 XP) with optional super deal (+5 XP) and perfect fit (+15 XP) bonuses.</summary>
        public void RecordSuccessfulSale(bool isSuperDeal, bool isPerfectFit, bool hadGraffitiActive)
        {
            int total = 10; // Base sale: +10 XP
            if (isSuperDeal) total += 5;   // Super deal bonus: +5 XP
            if (isPerfectFit) total += 15; // Perfect Fit bonus: +15 XP
            if (hadGraffitiActive) total -= 5; // Uncleaned exterior graffiti penalty: -5 XP

            AddXP(total, $"Sale (SuperDeal={isSuperDeal}, PerfectFit={isPerfectFit}, Graffiti={hadGraffitiActive})");
        }

        /// <summary>Completed repair bench job (+5 XP on success, -5 XP on failure).</summary>
        public void RecordRepairJob(bool success)
        {
            int delta = success ? 5 : -5;
            AddXP(delta, success ? "Completed repair" : "Failed repair job");
        }

        /// <summary>Angry customer walkout (-15 XP penalty).</summary>
        public void RecordAngryWalkout(string reason = "Patience depleted")
        {
            AddXP(-15, $"Angry walkout: {reason}");
        }

        /// <summary>Customer rejects high price markup at front desk (-5 XP penalty).</summary>
        public void RecordPriceRejection()
        {
            AddXP(-5, "Pre-service high price rejection");
        }

        /// <summary>Caught by night patrol with $0 in wallet (-50 XP penalty).</summary>
        public void RecordPatrolBrokePenalty()
        {
            AddXP(-50, "Caught by patrol while broke");
        }

        private void RecalculateLevel()
        {
            int calculatedLevel = 1;
            for (int i = 0; i < Levels.Count; i++)
            {
                if (CurrentXP >= Levels[i].XPRequired)
                {
                    calculatedLevel = Levels[i].Level;
                }
                else
                {
                    break;
                }
            }
            CurrentLevel = Math.Min(MAX_LEVEL, calculatedLevel);
        }

        public void LoadXP(int xp)
        {
            CurrentXP = Math.Max(0, xp);
            RecalculateLevel();
        }
    }
}

