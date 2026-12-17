namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// High-level lifecycle stages of a customer in the shop according to GDD Section 6.
    /// </summary>
    public enum CustomerLifecycleStage
    {
        Spawned = 0,
        LobbyWaiting = 1,
        NavigatingToStation = 2,
        AtStation = 3,
        InMinigame = 4,
        WaitingForGlasses = 5,
        DepartingSatisfied = 6,
        DepartingAngry = 7,
        DepartingNeutral = 8,
        WaitingForRepair = 9,
        AtCheckout = 10,
        DepartingWalkout = 11,
        ExteriorWaiting = 12
    }
}
