namespace OpticalShop.Application.Ports
{
    public class WorkbenchSafetyResetResult
    {
        public int ClearedLenses { get; }
        public int ClearedFrames { get; }
        public int TotalCleared => ClearedLenses + ClearedFrames;

        public WorkbenchSafetyResetResult(int clearedLenses, int clearedFrames)
        {
            ClearedLenses = clearedLenses;
            ClearedFrames = clearedFrames;
        }
    }

    /// <summary>
    /// Port enforcing the Workbench Safety Rule per GDD Section 12:
    /// Active item slots in Lens Cutter clear back to storage shelves upon saving
    /// to prevent physics or state desync corruption on load.
    /// </summary>
    public interface IWorkbenchSafetyService
    {
        WorkbenchSafetyResetResult EjectActiveSlotsToShelves();
    }
}
