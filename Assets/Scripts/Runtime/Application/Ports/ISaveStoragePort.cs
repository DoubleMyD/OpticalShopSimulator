using System.Collections.Generic;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Storage port handling disk read/write for save games.
    /// Implementation must guarantee atomic persistence using temporary `.tmp` files
    /// with replace semantics to eliminate partial write corruption (GDD Section 12 & 15.3).
    /// </summary>
    public interface ISaveStoragePort
    {
        void SaveAtomic(string slotKey, string payload);
        string Load(string slotKey);
        bool Exists(string slotKey);
        void Delete(string slotKey);
        IReadOnlyList<SaveSlotMetadata> GetAvailableSlots();
    }
}
