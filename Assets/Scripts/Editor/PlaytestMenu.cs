using Blocks.Gameplay.Customers;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using UnityEditor;
using UnityEngine;

namespace OpticalShop.Editor
{
    /// <summary>
    /// Editor-only playtest shortcuts under Tools/OpticalShop/Playtest.
    /// Excluded from all player builds and never modifies runtime architecture or TimeManager.asset.
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestMenu
    {
        private const string MenuRoot = "Tools/OpticalShop/Playtest/";
        private const string ToggleSpeedPath = MenuRoot + "Toggle 5x Speed";
        private const float FastTimeScale = 5f;

        private static bool _fastSpeedEnabled;

        static PlaytestMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem(MenuRoot + "Skip To Next Customer", false, 10)]
        private static void SkipToNextCustomer()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            var dayCycle = gcr.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null || dayCycle.CurrentPhase != DayPhase.Open)
            {
                Debug.Log("[PlaytestMenu] Skip To Next Customer is only available during Open Shop phase.");
                return;
            }

            var cm = gcr.CustomerManager;
            if (cm == null)
                return;

            if (cm.ActiveCustomerCount > 0)
            {
                Debug.Log("[PlaytestMenu] Serve active customers inside the shop before skipping to the next spawn.");
                return;
            }

            if (cm.ActiveRoster == null)
            {
                cm.BeginOpenShopRoster();
            }

            var roster = cm.ActiveRoster;
            if (roster == null)
                return;

            float nextScheduled = float.MaxValue;
            for (int i = 0; i < roster.Entries.Count; i++)
            {
                var entry = roster.Entries[i];
                if (entry.Status == RosterEntryStatus.Pending && entry.ScheduledTimeSeconds < nextScheduled)
                {
                    nextScheduled = entry.ScheduledTimeSeconds;
                }
            }

            if (nextScheduled == float.MaxValue)
            {
                Debug.Log("[PlaytestMenu] All scheduled customers have already spawned. Press [T] for Early Close.");
                return;
            }

            float desiredDelta = Mathf.Max(0.1f, (nextScheduled - roster.ElapsedTime) + 0.15f);
            float safeMaxDelta = Mathf.Max(0.1f, dayCycle.OperationalTimerRemaining - 1f);
            float delta = Mathf.Min(desiredDelta, safeMaxDelta);

            gcr.TickClockUseCase.Execute(delta, 0);
            cm.Tick(delta);
            Debug.Log($"[PlaytestMenu] Advanced Open Shop by {delta:F1}s to next scheduled customer.");
        }

        [MenuItem(MenuRoot + "Skip To Next Customer", true)]
        private static bool ValidateSkipToNextCustomer()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused
                && GameCompositionRoot.Instance.DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;
        }

        [MenuItem(MenuRoot + "Close Shift Now (Normal)", false, 20)]
        private static void CloseShiftNowNormal()
        {
            var gcr = GameCompositionRoot.Instance;
            var dayCycle = gcr?.DayCycleRepository?.GetDayCycle();
            if (gcr == null || dayCycle == null || dayCycle.CurrentPhase != DayPhase.Open)
                return;

            // Crossing into grace window with 0 active customers triggers a clean Normal Close -> Night.
            float delta = Mathf.Max(0.1f, dayCycle.OperationalTimerRemaining + 1f);
            gcr.TickClockUseCase.Execute(delta, 0);
            Debug.Log("[PlaytestMenu] Closed Open Shop shift cleanly -> Night Phase.");
        }

        [MenuItem(MenuRoot + "Close Shift Now (Normal)", true)]
        private static bool ValidateCloseShiftNowNormal()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused
                && GameCompositionRoot.Instance.DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;
        }

        [MenuItem(ToggleSpeedPath, false, 30)]
        private static void ToggleFastSpeed()
        {
            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            _fastSpeedEnabled = !_fastSpeedEnabled;
            Time.timeScale = _fastSpeedEnabled ? FastTimeScale : 1f;
            Menu.SetChecked(ToggleSpeedPath, _fastSpeedEnabled);
            Debug.Log($"[PlaytestMenu] Time.timeScale = {Time.timeScale:F1}x");
        }

        [MenuItem(ToggleSpeedPath, true)]
        private static bool ValidateToggleFastSpeed()
        {
            Menu.SetChecked(ToggleSpeedPath, _fastSpeedEnabled && UnityEngine.Application.isPlaying);
            return UnityEngine.Application.isPlaying
                && (GameCompositionRoot.Instance == null || !GameCompositionRoot.Instance.IsPaused);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                _fastSpeedEnabled = false;
                Time.timeScale = 1f;
                Menu.SetChecked(ToggleSpeedPath, false);
            }
        }
    }
}