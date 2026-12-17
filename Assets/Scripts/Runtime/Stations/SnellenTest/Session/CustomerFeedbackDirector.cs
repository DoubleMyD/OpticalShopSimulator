using System;
using System.Collections;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;

namespace Blocks.Gameplay.Stations.SnellenTest
{
    /// <summary>
    /// Debounces customer verbal cues and subtitle text during the Snellen Eye Test minigame.
    /// Waits for a configurable pause after scrolling stops before generating a directional hint,
    /// preventing audio spam while the player is actively adjusting the dial.
    /// </summary>
    /// <remarks>Design ref: Snellen_Eye_Test_Redesign.md §3.2 "CustomerFeedbackDirector"</remarks>
    public class CustomerFeedbackDirector : MonoBehaviour
    {
        /// <summary>Raised with the chosen cue string after the debounce delay.</summary>
        public event Action<string> OnAudioCue;

        private float _debounceSeconds = 0.25f;
        private Coroutine _pending;

        public void Initialize(float debounceSeconds)
        {
            _debounceSeconds = debounceSeconds > 0f ? debounceSeconds : 0.25f;
        }

        /// <summary>
        /// (Re-)starts the debounce timer. If the player scrolls again before it fires,
        /// the previous timer is cancelled and a fresh one begins.
        /// </summary>
        public void ScheduleCue(ExamStepInfo step)
        {
            if (_pending != null) StopCoroutine(_pending);
            _pending = StartCoroutine(DebouncedCueRoutine(step));
        }

        public void CancelPending()
        {
            if (_pending != null)
            {
                StopCoroutine(_pending);
                _pending = null;
            }
        }

        // ── Cue generation ────────────────────────────────────────────────────

        private IEnumerator DebouncedCueRoutine(ExamStepInfo step)
        {
            yield return new WaitForSeconds(_debounceSeconds);
            _pending = null;

            string cue = BuildCue(step);
            if (!string.IsNullOrEmpty(cue))
                OnAudioCue?.Invoke(cue);
        }

        private static string BuildCue(ExamStepInfo step)
        {
            switch (step.Phase)
            {
                case ExamPhase.OD_Sphere:
                case ExamPhase.OS_Sphere:
                {
                    int stepsOff = Mathf.RoundToInt(Mathf.Abs(step.CurrentValue - step.TargetValue) / SnellenExamSession.SPHERE_STEP_DIOPTERS);
                    if (stepsOff == 0) return "Clear!";
                    if (stepsOff == 1) return "A little blurry...";
                    return "Still very blurry.";
                }

                case ExamPhase.OD_Cylinder:
                case ExamPhase.OS_Cylinder:
                {
                    if (Mathf.Abs(step.TargetValue) < 0.001f)
                    {
                        return Mathf.Abs(step.CurrentValue) < 0.001f
                            ? "Clear! No cylinder needed."
                            : "Ghosting is worse — try None.";
                    }

                    bool cylAligned = Mathf.Abs(step.CurrentValue) > 0.001f
                        && Mathf.Abs(step.CurrentValue - step.TargetValue) <= SnellenExamSession.CYLINDER_PERFECT_TOLERANCE + 0.0001f;
                    return cylAligned ? "The ghosting is gone!" : "Lines are still uneven.";
                }

                case ExamPhase.OD_Axis:
                case ExamPhase.OS_Axis:
                {
                    if (step.NoCylinderTarget)
                        return "Clear! Dial aligned!";

                    int dist = SnellenExamSession.ShortestAngularDistanceMod180(
                        Mathf.RoundToInt(step.CurrentValue),
                        Mathf.RoundToInt(step.TargetValue));
                    return dist <= SnellenExamSession.AXIS_PERFECT_TOLERANCE_DEGREES
                        ? "Clear! Dial aligned!"
                        : "Still slanted — keep rotating.";
                }

                default:
                    return string.Empty;
            }
        }
    }
}
