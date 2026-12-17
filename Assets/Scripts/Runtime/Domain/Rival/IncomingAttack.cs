using System;

namespace OpticalShop.Domain.Rival
{
    public enum IncomingAttackType
    {
        Graffiti,
        SidewalkPromoter
    }

    /// <summary>
    /// Models incoming rival sabotage attacks impacting player shop operations per Master GDD Sections 8 &amp; 11.
    /// </summary>
    public class IncomingAttackStatus
    {
        public bool HasGraffiti { get; private set; }
        public int GraffitiCount { get; private set; }
        public bool HasRivalBouncer { get; private set; }
        public bool HasSidewalkPromoter => HasRivalBouncer;
        public int PromoterSuperDealCount { get; private set; }

        public const decimal SHADY_CONTACT_PROMOTER_FEE = 100.00m;
        public const decimal SHADY_CONTACT_BOUNCER_FEE = SHADY_CONTACT_PROMOTER_FEE;
        public const int SUPER_DEALS_TO_DISMISS_PROMOTER = 3;
        public const float GRAFFITI_PATIENCE_MULTIPLIER = 1.25f;
        public const float PROMOTER_OPTICAL_SUPPRESSION_RATE = 0.30f;
        public const float BOUNCER_SPAWN_RATE_MULTIPLIER = 0.70f;

        public IncomingAttackStatus(
            bool hasGraffiti = false,
            int graffitiCount = 0,
            bool hasSidewalkPromoter = false,
            int promoterSuperDealCount = 0)
        {
            HasGraffiti = hasGraffiti;
            GraffitiCount = Math.Max(0, graffitiCount);
            HasRivalBouncer = hasSidewalkPromoter;
            PromoterSuperDealCount = hasSidewalkPromoter ? Math.Max(0, promoterSuperDealCount) : 0;
        }

        public void ApplyGraffiti(int tags = 3)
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

        public void DeployPromoter()
        {
            HasRivalBouncer = true;
            PromoterSuperDealCount = 0;
        }

        public void DeployBouncer() => DeployPromoter();

        public void DismissPromoter()
        {
            HasRivalBouncer = false;
            PromoterSuperDealCount = 0;
        }

        public void DismissBouncer() => DismissPromoter();

        /// <summary>
        /// Records a Super Deal checkout while the Sidewalk Promoter is active.
        /// Returns true when the 3rd Super Deal dismisses the Promoter out of embarrassment (GDD §8).
        /// </summary>
        public bool RecordSuperDealCheckout()
        {
            if (!HasSidewalkPromoter)
                return false;

            PromoterSuperDealCount++;
            if (PromoterSuperDealCount >= SUPER_DEALS_TO_DISMISS_PROMOTER)
            {
                DismissPromoter();
                return true;
            }

            return false;
        }
    }
}
