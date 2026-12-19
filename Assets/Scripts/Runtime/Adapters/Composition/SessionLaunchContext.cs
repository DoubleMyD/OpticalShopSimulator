using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Composition
{
    public enum SessionLaunchMode
    {
        DirectEditorStart = 0,
        NewGame = 1,
        Continue = 2
    }

    /// <summary>
    /// Lightweight one-shot session boot handoff between TitleScreen.unity and OpticalShop.unity.
    /// Automatically consumed once in GameCompositionRoot.Start() and reset on subsystem registration
    /// so DirectEditorStart and PlayMode tests remain 100% deterministic.
    /// </summary>
    public static class SessionLaunchContext
    {
        public const string DefaultSaveSlotKey = TitleScreenPresenter.DefaultSaveSlotKey;
        public const string TitleScreenSceneName = "TitleScreen";
        public const string GameplaySceneName = "OpticalShop";

        public static SessionLaunchMode PendingMode { get; private set; } = SessionLaunchMode.DirectEditorStart;
        public static string PendingSaveSlotKey { get; private set; } = DefaultSaveSlotKey;
        public static ISaveStoragePort PendingSaveStorageOverride { get; private set; }

        public static void RequestNewGame(
            string slotKey = DefaultSaveSlotKey,
            ISaveStoragePort storageOverride = null)
        {
            PendingMode = SessionLaunchMode.NewGame;
            PendingSaveSlotKey = string.IsNullOrWhiteSpace(slotKey) ? DefaultSaveSlotKey : slotKey;
            PendingSaveStorageOverride = storageOverride;
        }

        public static void RequestContinue(
            string slotKey = DefaultSaveSlotKey,
            ISaveStoragePort storageOverride = null)
        {
            PendingMode = SessionLaunchMode.Continue;
            PendingSaveSlotKey = string.IsNullOrWhiteSpace(slotKey) ? DefaultSaveSlotKey : slotKey;
            PendingSaveStorageOverride = storageOverride;
        }

        public static SessionLaunchMode Consume(out string slotKey, out ISaveStoragePort storageOverride)
        {
            var mode = PendingMode;
            slotKey = PendingSaveSlotKey;
            storageOverride = PendingSaveStorageOverride;
            Reset();
            return mode;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            PendingMode = SessionLaunchMode.DirectEditorStart;
            PendingSaveSlotKey = DefaultSaveSlotKey;
            PendingSaveStorageOverride = null;
        }
    }
}