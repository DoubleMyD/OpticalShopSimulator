namespace OpticalShop.Domain.DayCycle
{
    /// <summary>
    /// The three operational phases of the day cycle (GDD Section 2).
    /// </summary>
    public enum DayPhase
    {
        /// <summary>
        /// Soft Untimed: Preparation, deliveries unpacking, graffiti cleaning.
        /// Concludes when the player manually flips the Door Sign to "OPEN".
        /// </summary>
        Morning,

        /// <summary>
        /// Hard Timed: 480 seconds (8 minutes) + 60-second closing grace window.
        /// Customers spawn, queue, and undergo eye exams, lens cutting, repairs, and checkout.
        /// </summary>
        Open,

        /// <summary>
        /// Fully Untimed: Laptop Hub management, pricing, inventory restock,
        /// 3D exterior street exploration & sabotage. Concludes upon sleeping in Office Bed.
        /// </summary>
        Night
    }
}

