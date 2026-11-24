using System;

namespace OpticalShop.Domain.Common
{
    /// <summary>
    /// Marker interface for all domain events across the system.
    /// Pure C# - technology agnostic.
    /// </summary>
    public interface IDomainEvent
    {
        DateTime OccurredOnUtc { get; }
    }
}

