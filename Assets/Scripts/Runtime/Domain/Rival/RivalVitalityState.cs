namespace OpticalShop.Domain.Rival
{
    /// <summary>
    /// Vitality state of LuxOptic Corp per Master GDD Section 9.
    /// </summary>
    public enum RivalVitalityState
    {
        /// <summary>100%–51%: Clean modern storefront; can trigger Morning Graffiti or Sidewalk Promoter events.</summary>
        Thriving,

        /// <summary>50%–26%: Flickering neon sign, clearance posters; Sidewalk Promoter disabled (Graffiti only).</summary>
        Struggling,

        /// <summary>25%–1%: Partially boarded windows; all incoming rival sabotage disabled.</summary>
        Failing,

        /// <summary>0%: Doors chained, FOR LEASE sign; prank nodes disabled, open for Commercial Buyout ($10,000) at Rep 6.</summary>
        Bankrupt
    }
}
