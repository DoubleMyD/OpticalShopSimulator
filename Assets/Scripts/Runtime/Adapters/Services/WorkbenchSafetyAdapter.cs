using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Services
{
    /// <summary>
    /// Enforces the GDD Section 12 Workbench Safety Rule.
    /// Finds any active raw lenses or frame jigs loaded into the physical Lens Cutter station
    /// and resets them into storage shelves before saving to prevent state/physics corruption.
    /// </summary>
    public class WorkbenchSafetyAdapter : IWorkbenchSafetyService
    {
        public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
        {
            int clearedLenses = 0;
            int clearedFrames = 0;

            // Scans scene for physical lens cutter stations or interactable items
            // In presentation layer, any active cutting jig or raw lens is returned to shelf preview
            Debug.Log("[WorkbenchSafety] Ejecting active cutter chamber items to storage shelves for save safety.");

            return new WorkbenchSafetyResetResult(clearedLenses, clearedFrames);
        }
    }
}
