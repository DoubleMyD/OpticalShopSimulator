using System;

namespace OpticalShop.Domain.Rival
{
    public enum IncomingAttackType
    {
        Graffiti,
        RivalBouncer
    }

    /// <summary>
    /// Models incoming rival sabotage attacks impacting player shop operations per GDD Section 8.
    /// </summary>
    public class IncomingAttackStatus
    {
        public bool HasGraffiti { get; private set; }
        public int GraffitiCount { get; private set; }
        public bool HasRivalBouncer { get; private set; }

        public const decimal SHADY_CONTACT_BOUNCER_FEE = 150.00m;
        public const float GRAFFITI_PATIENCE_MULTIPLIER = 1.50f;
        public const float BOUNCER_SPAWN_RATE_MULTIPLIER = 0.50f;

        public IncomingAttackStatus(bool hasGraffiti = false, int graffitiCount = 0, bool hasRivalBouncer = false)
        {
            HasGraffiti = hasGraffiti;
            GraffitiCount = Math.Max(0, graffitiCount);
            HasRivalBouncer = hasRivalBouncer;
        }

        public void ApplyGraffiti(int tags = 1)
        {
            HasGraffiti = true;
            GraffitiCount += Math.Max(1, tags);
        }

        public void CleanGraffitiTag()
        {
            if (GraffitiCount > 0)
            {
                GraffitiCount--;
                if (GraffitiCount == 0)
                {
                    HasGraffiti = false;
                }
            }
        }

        public void CleanAllGraffiti()
        {
            GraffitiCount = 0;
            HasGraffiti = false;
        }

        public void DeployBouncer()
        {
            HasRivalBouncer = true;
        }

        public void DismissBouncer()
        {
            HasRivalBouncer = false;
        }
    }
}
