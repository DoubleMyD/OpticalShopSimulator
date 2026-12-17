using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Enumerates the three repair micro-tasks available at the Repair Workbench (GDD Section 7.3).
    /// </summary>
    public enum RepairTaskType
    {
        /// <summary>
        /// Task 1: Hold [E] to fill a torque gauge and release within the green zone ($20, +5 XP, Rep 1).
        /// </summary>
        LooseScrew = 0,

        /// <summary>
        /// Task 2: Needle oscillates across a dial; press [Space] when aligned with the center target zone ($25, +5 XP, Rep 1).
        /// </summary>
        BentFrame = 1,

        /// <summary>
        /// Task 3: Pick matching side + color temple arm from the 6-arm Bench Parts Caddy and pin with [E] ($35, +8 XP, Rep 2+).
        /// </summary>
        BrokenArm = 2
    }

    public static class RepairTaskTypeExtensions
    {
        public static DomainRepairTaskType ToDomain(this RepairTaskType taskType) => taskType switch
        {
            RepairTaskType.LooseScrew => DomainRepairTaskType.LooseScrew,
            RepairTaskType.BentFrame => DomainRepairTaskType.BentFrame,
            RepairTaskType.BrokenArm => DomainRepairTaskType.BrokenArm,
            _ => DomainRepairTaskType.LooseScrew
        };

        public static RepairTaskType FromDomain(DomainRepairTaskType taskType) => taskType switch
        {
            DomainRepairTaskType.LooseScrew => RepairTaskType.LooseScrew,
            DomainRepairTaskType.BentFrame => RepairTaskType.BentFrame,
            DomainRepairTaskType.BrokenArm => RepairTaskType.BrokenArm,
            _ => RepairTaskType.LooseScrew
        };
    }
}
