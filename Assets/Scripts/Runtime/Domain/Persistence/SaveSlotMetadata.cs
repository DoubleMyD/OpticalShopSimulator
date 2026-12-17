using System;

namespace OpticalShop.Domain.Persistence
{
    /// <summary>
    /// Metadata header for a save file slot per GDD Section 12.
    /// </summary>
    public class SaveSlotMetadata
    {
        public string SlotKey { get; }
        public string DisplayName { get; }
        public int InGameDay { get; }
        public decimal WalletBalance { get; }
        public int ReputationLevel { get; }
        public int ReputationXP { get; }
        public DateTime SavedTimestampUtc { get; }
        public bool RecoveredFromBackup { get; }
        public string RecoveryDiagnostic { get; }

        public SaveSlotMetadata(
            string slotKey,
            string displayName,
            int inGameDay,
            decimal walletBalance,
            int reputationLevel,
            int reputationXP,
            DateTime savedTimestampUtc,
            bool recoveredFromBackup = false,
            string recoveryDiagnostic = null)
        {
            SlotKey = slotKey;
            DisplayName = displayName;
            InGameDay = inGameDay;
            WalletBalance = walletBalance;
            ReputationLevel = reputationLevel;
            ReputationXP = reputationXP;
            SavedTimestampUtc = savedTimestampUtc;
            RecoveredFromBackup = recoveredFromBackup;
            RecoveryDiagnostic = recoveryDiagnostic ?? string.Empty;
        }
    }
}
