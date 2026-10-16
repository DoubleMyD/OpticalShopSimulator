using System;
using System.Collections;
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
            float delta = step.CurrentValue - step.TargetValue;
            float absDelta = Mathf.Abs(delta);

            switch (step.Phase)
            {
                case ExamPhase.OD_Sphere:
                case ExamPhase.OS_Sphere:
                    if (absDelta <= step.PerfectTolerance) return "Crystal clear! Sharp focus!";
                    if (absDelta <= step.Tolerance) return "Looking much better, clear enough!";
                    return delta < 0 ? "Too weak! Push it higher." : "Too strong! Pull it back.";

                case ExamPhase.OD_Cylinder:
                case ExamPhase.OS_Cylinder:
                    if (absDelta <= step.Tolerance) return "The ghosting is fading away!";
                    return "Letters are still smeared.";

                case ExamPhase.OD_Axis:
                case ExamPhase.OS_Axis:
                    if (absDelta <= step.Tolerance) return "The slant straightened out!";
                    return delta < 0 ? "It'\''s slanting to the left." : "It'\''s slanting to the right.";

                default:
                    return string.Empty;
            }
        }
    }
}
