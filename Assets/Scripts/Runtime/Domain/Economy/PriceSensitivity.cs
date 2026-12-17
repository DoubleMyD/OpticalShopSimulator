namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Price sensitivity categories evaluated at the Front Desk before service (GDD Section 6 & Decision D7).
    /// </summary>
    public enum PriceSensitivityCategory
    {
        /// <summary>P &lt;= 0.90 * Psug. Emote '$$$', +15 patience, +5 XP bonus on checkout.</summary>
        SuperDeal,

        /// <summary>0.90 * Psug &lt; P &lt;= 1.00 * Psug. Emote smile, normal processing (+10 XP).</summary>
        FairPrice,

        /// <summary>1.00 * Psug &lt; P &lt;= BudgetMax. Emote sweat drop, -15 patience units penalty, 0 tips and 0% impulse.</summary>
        AcceptedMarkup,

        /// <summary>P &gt; BudgetMax. Emote angry, immediate rejection (-5 XP, ExitAngryState).</summary>
        OverBudget
    }
}

