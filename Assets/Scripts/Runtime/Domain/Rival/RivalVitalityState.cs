namespace OpticalShop.Domain.Rival
{
    /// <summary>
    /// Vitality state of the competing optical boutique per GDD Section 9.
    /// </summary>
    public enum RivalVitalityState
    {
        /// <summary>100%–51%: Full operations, active counter-sabotage.</summary>
        FullOperations,

        /// <summary>50%–26%: Distressed storefront, reduced sabotage activity.</summary>
        Distressed,

        /// <summary>25%–1%: Boarded storefront windows, sabotage disabled.</summary>
        Boarded,

        /// <summary>0%: Storefront condemned, open for Commercial Buyout ($10,000).</summary>
        Condemned
    }
}
