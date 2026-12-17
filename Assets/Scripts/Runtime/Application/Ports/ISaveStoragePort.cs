using System.Collections.Generic;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Storage port handling disk read/write for save games.
    /// Implementation must guarantee atomic persistence using temporary `.tmp` files
    /// with replace semantics and `.bak` recovery (GDD Section 12 &amp; 20.10).
    /// </summary>
    public interface ISaveStoragePort
    {
        void SaveAtomic(string slotKey, string payload);
        string Load(string slotKey);
        bool Exists(string slotKey);
        bool BackupExists(string slotKey);
        string LoadBackup(string slotKey);
        void Delete(string slotKey);
        IReadOnlyList<SaveSlotMetadata> GetAvailableSlots();
    }
}
