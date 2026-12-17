namespace OpticalShop.Domain.Stations.Repair
{
    public enum RepairTaskType
    {
        LooseScrew, // Hold [E] to torque; release in green zone ($20, +5 XP, Rep 1)
        BentFrame,  // Oscillating needle across bridge gauge; 2 passes ($25, +5 XP, Rep 1)
        BrokenArm   // Pick matching side + color arm from 6-arm caddy ($35, +8 XP, Rep 2+)
    }

    public enum TempleArmSide
    {
        Left,
        Right
    }

    public enum TempleArmColor
    {
        Black,
        Tortoise,
        Silver
    }
}
