namespace OpticalShop.Application.Ports
{
    public class WorkbenchSafetyResetResult
    {
        public int ClearedLenses { get; }
        public int ClearedFrames { get; }
        public int SweptBoxCount { get; }
        public int SweptBoxUnits { get; }
        public int TotalCleared => ClearedLenses + ClearedFrames;

        public WorkbenchSafetyResetResult(
            int clearedLenses,
            int clearedFrames,
            int sweptBoxCount = 0,
            int sweptBoxUnits = 0)
        {
            ClearedLenses = clearedLenses;
            ClearedFrames = clearedFrames;
            SweptBoxCount = sweptBoxCount;
            SweptBoxUnits = sweptBoxUnits;
        }
    }

    /// <summary>
    /// Port enforcing the Workbench Safety &amp; Bedtime Box Sweep rules per GDD Section 12:
    /// 1) Active item slots in Lens Cutter / Customer Desk clear back to storage upon saving.
    /// 2) Any unpacked floor delivery boxes at bedtime are swept into unlimited backroom storage.
    /// </summary>
    public interface IWorkbenchSafetyService
    {
        WorkbenchSafetyResetResult EjectActiveSlotsToShelves();
        WorkbenchSafetyResetResult SweepBedtimeFloorBoxes();
    }
}
