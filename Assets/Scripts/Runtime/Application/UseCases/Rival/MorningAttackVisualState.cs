using System;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Rival;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Application.UseCases.Rival
{
    /// <summary>
    /// Pure C# presentation snapshot describing how Morning/Open incoming rival attacks
    /// (Exterior Graffiti + Sponge &amp; Bucket, Sidewalk Promoter) should appear in the 3D storefront
    /// per Master GDD §§2, 8, 9, and 20.6.
    /// </summary>
    public sealed class MorningAttackVisualState
    {
        public bool HasActiveGraffiti { get; }
        public int ActiveGraffitiCount { get; }
        public int VisibleGraffitiDecalCount { get; }
        public bool IsGraffitiCleaningAllowed { get; }
        public bool IsSpongeHighlighted { get; }

        public bool HasActiveSidewalkPromoter { get; }
        public bool IsSidewalkPromoterVisible { get; }
        public bool IsPromoterSuppressionActive { get; }
        public int PromoterSuperDealCount { get; }
        public int SuperDealsRequiredToDismiss { get; }

        public DayPhase CurrentPhase { get; }

        public MorningAttackVisualState(
            bool hasActiveGraffiti,
            int activeGraffitiCount,
            int visibleGraffitiDecalCount,
            bool isGraffitiCleaningAllowed,
            bool hasActiveSidewalkPromoter,
            bool isSidewalkPromoterVisible,
            bool isPromoterSuppressionActive,
            int promoterSuperDealCount,
            int superDealsRequiredToDismiss,
            DayPhase currentPhase)
        {
            HasActiveGraffiti = hasActiveGraffiti;
            ActiveGraffitiCount = activeGraffitiCount;
            VisibleGraffitiDecalCount = visibleGraffitiDecalCount;
            IsGraffitiCleaningAllowed = isGraffitiCleaningAllowed;
            IsSpongeHighlighted = isGraffitiCleaningAllowed;
            HasActiveSidewalkPromoter = hasActiveSidewalkPromoter;
            IsSidewalkPromoterVisible = isSidewalkPromoterVisible;
            IsPromoterSuppressionActive = isPromoterSuppressionActive;
            PromoterSuperDealCount = promoterSuperDealCount;
            SuperDealsRequiredToDismiss = superDealsRequiredToDismiss;
            CurrentPhase = currentPhase;
        }

        public static MorningAttackVisualState Evaluate(
            RivalShop rival,
            DomainDayCycle dayCycle,
            int maxGraffitiDecalSlots = 4)
        {
            DayPhase phase = dayCycle != null ? dayCycle.CurrentPhase : DayPhase.Morning;
            bool isDaytime = phase == DayPhase.Morning || phase == DayPhase.Open;

            int rawGraffitiCount = rival?.Attacks != null ? Math.Max(0, rival.Attacks.GraffitiCount) : 0;
            bool hasGraffiti = rival?.Attacks != null && rival.Attacks.HasGraffiti && rawGraffitiCount > 0;
            int clampedSlots = Math.Max(0, maxGraffitiDecalSlots);
            int visibleDecals = hasGraffiti ? Math.Min(clampedSlots, rawGraffitiCount) : 0;
            bool cleaningAllowed = hasGraffiti && isDaytime;

            bool hasPromoter = rival?.Attacks != null && rival.Attacks.HasSidewalkPromoter;
            bool promoterVisible = hasPromoter && isDaytime;
            bool promoterSuppressionActive = hasPromoter && phase == DayPhase.Open;
            int superDeals = rival?.Attacks != null ? Math.Max(0, rival.Attacks.PromoterSuperDealCount) : 0;

            return new MorningAttackVisualState(
                hasActiveGraffiti: hasGraffiti,
                activeGraffitiCount: hasGraffiti ? rawGraffitiCount : 0,
                visibleGraffitiDecalCount: visibleDecals,
                isGraffitiCleaningAllowed: cleaningAllowed,
                hasActiveSidewalkPromoter: hasPromoter,
                isSidewalkPromoterVisible: promoterVisible,
                isPromoterSuppressionActive: promoterSuppressionActive,
                promoterSuperDealCount: superDeals,
                superDealsRequiredToDismiss: IncomingAttackStatus.SUPER_DEALS_TO_DISMISS_PROMOTER,
                currentPhase: phase);
        }
    }
}
