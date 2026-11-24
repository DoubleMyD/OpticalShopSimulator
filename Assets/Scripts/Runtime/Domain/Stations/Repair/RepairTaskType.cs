namespace OpticalShop.Domain.Stations.Repair
{
    public enum RepairTaskType
    {
        LooseScrew, // Hold meter, release in green zone
        BentFrame,  // Needle oscillation, press in center target
        BrokenArm   // Drag replacement temple arm to hinge socket
    }
}
