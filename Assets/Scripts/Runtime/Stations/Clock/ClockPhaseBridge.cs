using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using UnityEngine;

/// <summary>
/// Bridges the daily macro state in PhaseManager with the physical in-world ClockController.
/// 
/// BEHAVIOR:
/// - Morning Phase: Clocks rests at the opening hour (progress = 0.0).
/// - Open Shop Phase: Clocks smoothly advances from opening to closing time based on NormalizedOpenProgress.
/// - Night Phase: Clocks rests at night time (21:00 / 9:00 PM).
/// </summary>
public class ClockPhaseBridge : MonoBehaviour
{
    [SerializeField] private ClockController _clockController;

    private bool _isTracking;

    private void OnEnable()
    {
        // Subscribe to phase change events from PhaseManager
        PhaseManager.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        // Properly unsubscribe on disable to avoid leaks
        PhaseManager.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void Start()
    {
        // If the bridge loads after the PhaseManager, sync it immediately
        if (PhaseManager.Instance != null)
        {
            HandlePhaseChanged(PhaseManager.Instance.CurrentPhase);
        }
    }

    /// <summary>
    /// Synchronizes the clock state whenever a new phase begins.
    /// </summary>
    /// <param name="newPhase">The newly active phase.</param>
    private void HandlePhaseChanged(Phase newPhase)
    {
        if (_clockController == null) return;

        switch (newPhase)
        {
            case Phase.Morning:
                _isTracking = false;
                _clockController.SetTimeProgress(0f); // Resting at morning opening hour
                break;

            case Phase.Open:
                _isTracking = true;
                _clockController.SetTimeProgress(PhaseManager.Instance != null ? PhaseManager.Instance.NormalizedOpenProgress : 0f);
                break;

            case Phase.Night:
                _isTracking = false;
                _clockController.SetHour(21f); // Resting at 21:00 (Night phase)
                break;
        }
    }

    private void Update()
    {
        if (!_isTracking || PhaseManager.Instance == null || _clockController == null) return;

        // In Open phase, continuously advance clock based on remaining operational time
        if (PhaseManager.Instance.CurrentPhase == Phase.Open)
        {
            float progress = PhaseManager.Instance.NormalizedOpenProgress;
            _clockController.SetTimeProgress(progress);
        }
    }
}