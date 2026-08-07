using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using UnityEngine;

public class ClockPhaseBridge : MonoBehaviour
{
    [SerializeField] private ClockController _clockController;

    private float _totalActiveDuration;
    private bool _isTracking;

    private void OnEnable()
    {
        // Subscribe to the reliable C# event instead of GameEvents
        PhaseManager.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        // Properly unsubscribe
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

    private void HandlePhaseChanged(Phase newPhase)
    {
        if (newPhase == Phase.Morning || newPhase == Phase.Open)
        {
            _isTracking = true;
            // Pre-calculate the total duration so we don't do it every frame
            _totalActiveDuration = PhaseManager.Instance.MorningDuration + PhaseManager.Instance.OpenDuration;
        }
        else if (newPhase == Phase.Night)
        {
            _isTracking = false;
            _clockController.SetHour(21f); // Lock at night time
        }
    }

    private void Update()
    {
        if (!_isTracking || PhaseManager.Instance == null) return;

        Phase currentPhase = PhaseManager.Instance.CurrentPhase;
        float timeRemaining = PhaseManager.Instance.TimerRemaining;
        float elapsedActiveTime = 0f;

        if (currentPhase == Phase.Morning)
        {
            elapsedActiveTime = PhaseManager.Instance.MorningDuration - timeRemaining;
        }
        else if (currentPhase == Phase.Open)
        {
            elapsedActiveTime = PhaseManager.Instance.MorningDuration + (PhaseManager.Instance.OpenDuration - timeRemaining);
        }

        // Avoid division by zero if durations are 0
        if (_totalActiveDuration > 0)
        {
            float progress = Mathf.Clamp01(elapsedActiveTime / _totalActiveDuration);
            _clockController.SetTimeProgress(progress);
        }
    }
}