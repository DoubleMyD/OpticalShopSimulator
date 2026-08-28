namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Enumerates the three repair micro-tasks available at the Repair Workbench (GDD Section 7).
    /// </summary>
    public enum RepairTaskType
    {
        /// <summary>
        /// Task 1: Hold [E] to fill a circular progress meter and release within the green zone.
        /// </summary>
        LooseScrew = 0,

        /// <summary>
        /// Task 2: Needle oscillates across a dial; press [Space] when aligned with the center target zone.
        /// </summary>
        BentFrame = 1,

        /// <summary>
        /// Task 3: Match and place the correct replacement arm asset onto the highlighted hinge socket.
        /// </summary>
        BrokenArm = 2
    }
}
