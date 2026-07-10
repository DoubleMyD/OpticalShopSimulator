using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Core game manager for the Snellen Eye Test minigame. Singleton lifecycle during active session,
    /// destroyed when session ends. Manages target prescription, current dial value, audio cue thresholds,
    /// and delegates input/visuals/audio to subscribing components via events.
    /// </summary>
    public class EyeTestSession : MonoBehaviour
    {
        public static EyeTestSession Active { get; private set; }

        // Events for subscriber components (PhoropterDial, SnellenChartBlur, EyeTestUIOverlay)
        public static event System.Action<float> OnValueChanged;  // current dial value
        public static event System.Action<string> OnAudioCue;     // cue type string
        public static event System.Action<PrescriptionTicket> OnTicketGenerated;

        public ExamChairData Data => _data;

        private bool _isActive;
        private ExamChairData _data;
        private float _currentValue;
        private int _lastPlayedCue;  // prevents repeated audio triggers

        // Tolerance tiers by reputation level
        private static readonly float[] ToleranceTiers = { 5.0f, 2.0f, 0.5f }; // Rep 1-2, Rep 3-4, 5+
        private static readonly string[] AudioCues = { "Too blurry!", "Getting better...", "Perfect!" };

        /// <summary>
        /// Starts the minigame. Called via IInteractable.Interact() -> StationComponent.OnInteract() chain.
        /// </summary>
        public void InitMiniGame(ExamChairData data)
        {
            if (_isActive) return; // session already active

            Active = this;
            _data = data;
            _currentValue = 0f;//data.TargetPrescriptionValue; // start near target
            _lastPlayedCue = -1;
            _isActive = true;

            Debug.Log($"[EyeTestSession] Minigame Initialized. Firing OnValueChanged with: {_currentValue}");
            OnValueChanged?.Invoke(_currentValue);
        }

        /// <summary>
        /// Called by PhoropterDial on every drag frame with the dial's current diopter value.
        /// </summary>
        public void UpdateCurrentValue(float newValue)
        {
            _currentValue = newValue;
            OnValueChanged?.Invoke(_currentValue);

            float distance = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue);
            float tolerance = GetToleranceForCurrentLevel();
            int cueIndex = GetCueIndex(distance, tolerance);

            // Only play when threshold crossed (prevents rapid repeating)
            if (cueIndex >= 0 && cueIndex != _lastPlayedCue)
            {
                OnAudioCue?.Invoke(AudioCues[cueIndex]);
                _lastPlayedCue = cueIndex;
            }

            // Reset if player stops dragging and is inside tolerance (implicit stop = accept)
            // The actual "stop" detection happens in PhoropterDial.ReleaseDrag()
        }

        /// <summary>
        /// Called when player releases the dial. Checks proximity to target.
        /// </summary>
        public PrescriptionTicket Complete(float finalValue)
        {
            _currentValue = finalValue;
            _isActive = false;

            float tolerance = GetToleranceForCurrentLevel();
            bool success = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue) <= tolerance;
            bool perfectFit = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue) <= 0.1f;

            PrescriptionTicket ticket = new()
            {
                MyopiaValue = _data.TargetPrescriptionValue,
                PerfectFit = perfectFit
            };

            // Report success/fail to ExamChairStation for economy/rep effects
            OnTicketGenerated?.Invoke(ticket);

            return ticket;
        }

        /// <summary>
        /// Cleans up and destroys this session instance.
        /// </summary>
        public void End()
        {
            if (Active == this) Active = null;
            Destroy(gameObject);
        }

        private float GetToleranceForCurrentLevel()
        {
            var phaseManager = PhaseManager.Instance;
            int level = phaseManager != null ? 1 : 1; // default to Rep 1
            if (level >= 5) return ToleranceTiers[2];
            if (level >= 3) return ToleranceTiers[1];
            return ToleranceTiers[0];
        }

        private int GetCueIndex(float distance, float tolerance)
        {
            if (distance <= 0.1f) return 2; // Perfect (±0.1 of target)
            if (distance <= tolerance * 1.5f) return 1; // Getting better
            if (distance <= tolerance) return 1; // Within tolerance
            return distance > tolerance ? 0 : -1;
        }
    }
}
