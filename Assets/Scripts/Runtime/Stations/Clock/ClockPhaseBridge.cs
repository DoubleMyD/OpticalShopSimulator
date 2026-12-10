using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

/// <summary>
/// Bridges the clean DayCycle aggregate state with the physical in-world ClockController.
/// Reads the DayCycleStateCache (bus-driven snapshot of phase/day/timer/progress) instead
/// of the retired PhaseManager.
///
/// BEHAVIOR:
/// - Morning Phase: Clock rests at the opening hour (progress = 0.0).
/// - Open Shop Phase: Clock smoothly advances from opening to closing time based on progress.
/// - Night Phase: Clock rests at night time (21:00).
/// </summary>
public class ClockPhaseBridge : MonoBehaviour
{
    [SerializeField] private ClockController _clockController;

    private void Update()
    {
        if (_clockController == null) return;

        var cache = FindAnyObjectByType<DayCycleStateCache>();
        if (cache == null) return;

        switch (cache.CurrentPhase)
        {
            case DayPhase.Morning:
                _clockController.SetTimeProgress(0f); // Resting at morning opening hour
                break;

            case DayPhase.Open:
                _clockController.SetTimeProgress(cache.NormalizedProgress);
                break;

            case DayPhase.Night:
                _clockController.SetHour(21f); // Resting at 21:00 (Night phase)
                break;
        }
    }
}