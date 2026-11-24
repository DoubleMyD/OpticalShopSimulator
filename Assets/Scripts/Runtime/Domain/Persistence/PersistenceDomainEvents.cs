using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Persistence
{
    public class GameSavedDomainEvent : IDomainEvent
    {
        public string SlotKey { get; }
        public int InGameDay { get; }
        public int ClearedWorkbenchItems { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GameSavedDomainEvent(string slotKey, int inGameDay, int clearedWorkbenchItems)
        {
            SlotKey = slotKey;
            InGameDay = inGameDay;
            ClearedWorkbenchItems = clearedWorkbenchItems;
        }
    }

    public class GameLoadedDomainEvent : IDomainEvent
    {
        public string SlotKey { get; }
        public int InGameDay { get; }
        public decimal RestoredBalance { get; }
        public int RestoredRepLevel { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GameLoadedDomainEvent(string slotKey, int inGameDay, decimal restoredBalance, int restoredRepLevel)
        {
            SlotKey = slotKey;
            InGameDay = inGameDay;
            RestoredBalance = restoredBalance;
            RestoredRepLevel = restoredRepLevel;
        }
    }
}
