using Blocks.Gameplay.Core;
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
        private EyeTestConfig _config;
        private ExamChairData _data;
        private CPlayerController _player;
        private PhoropterDial _dial;
        private Transform _playerMinigamePosition;
        private Transform _phoropterTargetPosition;

        private Transform _dialParent;

        public static EyeTestSession Active { get; private set; }

        // Events for subscriber components (PhoropterDial, SnellenChartBlur, EyeTestUIOverlay)
        public static event System.Action<float> OnValueChanged;  // current dial value
        public static event System.Action<string> OnAudioCue;     // cue type string
        public static event System.Action<PrescriptionTicket> OnTicketGenerated;
        public static event System.Action OnSessionCancelled;

        public ExamChairData Data => _data;

        private bool _isActive;
        private float _currentValue;
        private int _lastPlayedCue;  // prevents repeated audio triggers

        private Vector3 _dialOriginalPosition;
        private Quaternion _dialOriginalRotation;

        // Tolerance tiers by reputation level
        private static readonly float[] ToleranceTiers = { 5.0f, 2.0f, 0.5f }; // Rep 1-2, Rep 3-4, 5+
        private static readonly string[] AudioCues = { "Too blurry!", "Getting better...", "Perfect!" };


        public void Initialize(ExamChairData data, EyeTestConfig config, Transform playerMinigamePosition, Transform phoropterTargetPosition)
        {
            _data = data;
            _config = config;
            _playerMinigamePosition = playerMinigamePosition;
            _phoropterTargetPosition = phoropterTargetPosition;

            // Find persistent scene references
            _player = FindAnyObjectByType<CPlayerController>();
            _dial = FindAnyObjectByType<PhoropterDial>();
            _dialParent = _dial.transform.parent;
        }

        /// <summary>
        /// Starts the minigame. Called via IInteractable.Interact() -> StationComponent.OnInteract() chain.
        /// </summary>
        public void StartMiniGame()
        {
            if (_isActive) return; // session already active

            _dialOriginalPosition = _dialParent.position;
            _dialOriginalRotation = _dialParent.rotation;


            _player.TeleportWithAnimation(_playerMinigamePosition.position, _playerMinigamePosition.rotation, _config.playerTeleportDuration, _config.playerTeleportEasingCurve.Evaluate);

            _dialParent.SetPositionAndRotation(_phoropterTargetPosition.position, _phoropterTargetPosition.rotation);


            Active = this;
            _currentValue = _data.TargetPrescriptionValue; // start near target
            _lastPlayedCue = -1;
            _isActive = true;

            _config.onSwitchToMinigameInputMap.Raise();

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
            _config.onSwitchToPlayerInputMap.Raise();

            _dialParent.SetPositionAndRotation(_dialOriginalPosition, _dialOriginalRotation);

            if (Active == this) Active = null;
            Destroy(gameObject);
        }

        /// <summary>
        /// Cancels the eye test without saving any value. No ticket generated.
        /// Cleans up session state and returns player to normal input.
        /// </summary>
        public void Cancel()
        {
            _isActive = false;
            _config.onSwitchToPlayerInputMap.Raise();
            
            OnSessionCancelled?.Invoke();

            _dialParent.SetPositionAndRotation(_dialOriginalPosition, _dialOriginalRotation);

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
