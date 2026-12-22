using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.Cutter
{
    /// <summary>
    /// Domain event raised when a lens cutting operation starts on the Lens Cutter Workbench (GDD §7.2, §20.12).
    /// Pure C# — zero UnityEngine references.
    /// </summary>
    public class LensCutStartedDomainEvent : IDomainEvent
    {
        public int MaterialTier { get; }
        public bool HasStressBar { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public LensCutStartedDomainEvent(int materialTier, bool hasStressBar)
        {
            MaterialTier = Math.Max(1, materialTier);
            HasStressBar = hasStressBar;
        }
    }
}
