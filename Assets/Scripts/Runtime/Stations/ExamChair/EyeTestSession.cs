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
        public float CurrentValue => _currentValue;
        public bool IsActive => _isActive;

        private bool _isActive;
        private float _currentValue;
        private int _lastPlayedCue;  // prevents repeated audio triggers

        private Vector3 _dialOriginalPosition;
        private Quaternion _dialOriginalRotation;

        private float m_successTolerance;
        private float m_perfectFitTolerance;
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
        /// Sets tolerance values from the calling station. Called during Initialize at startup.
        /// </summary>
        public void SetTolerances(float successTolerance, float perfectFitTolerance)
        {
            m_successTolerance = successTolerance;
            m_perfectFitTolerance = perfectFitTolerance;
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
            float tolerance = GetCurrentTolerance();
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

            float distance = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue);
            bool success = distance <= m_successTolerance;
            bool perfectFit = success && distance <= m_perfectFitTolerance;

            PrescriptionTicket ticket = new()
            {
                MyopiaValue = _data.TargetPrescriptionValue,
                PerfectFit = perfectFit,
                Success = success
            };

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

        private float GetCurrentTolerance() => m_successTolerance;

        private int GetCueIndex(float distance, float tolerance)
        {
            if (distance <= 0.1f) return 2; // Perfect
            if (distance <= tolerance * 1.5f) return 1; // Getting better / Within tolerance
            return 0; // Too blurry
        }
    }
}
