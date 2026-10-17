using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    public enum ExamPhase
    {
        OD_Sphere,
        OD_Cylinder,
        OD_Axis,
        OS_Sphere,
        OS_Cylinder,
        OS_Axis
    }

    [Serializable]
    public struct ExamStepInfo
    {
        public ExamPhase Phase;
        public string StepLabel;
        public float CurrentValue;
        public float TargetValue;
        public float StepIncrement;
        public float MinValue;
        public float MaxValue;
        public float Tolerance;
        public float PerfectTolerance;

        public bool IsRightEye => Phase == ExamPhase.OD_Sphere
                               || Phase == ExamPhase.OD_Cylinder
                               || Phase == ExamPhase.OD_Axis;
    }

    /// <summary>
    /// Central coordinator for the Snellen Eye Test minigame.
    /// Handles phoropter/player positioning, input map switching, and session lifecycle.
    /// Delegates step sequencing to ExamStepRunner and feedback to CustomerFeedbackDirector.
    /// External subscribers (SnellenChartBlur, UI) use the static events on this class.
    /// </summary>
    /// <remarks>Design ref: Snellen_Eye_Test_Redesign.md §3.2 — "EyeTestSession"</remarks>
    public class SnellenTestSession : MonoBehaviour
    {
        public static SnellenTestSession Active { get; private set; }

        [Header("Game Events")]
        [SerializeField] private GameEvent onConfirmValue;
        [SerializeField] private GameEvent onCancelMinigame;

        // ── Static events (subscribed to by SnellenChartBlur, UI overlays, etc.) ──
        public static event Action<float> OnValueChanged;
        public static event Action<ExamStepInfo> OnStepChanged;
        public static event Action<string> OnAudioCue;
        public static event Action<PrescriptionTicket> OnTicketGenerated;
        public static event Action OnSessionCancelled;
        public static event Action OnSessionAborted;

        // ── Public accessors ──────────────────────────────────────────────────
        public SnellenTestData Data => _data;
        public float CurrentValue => _stepRunner != null ? _stepRunner.CurrentStep.CurrentValue : 0f;
        public ExamStepInfo CurrentStep => _stepRunner != null ? _stepRunner.CurrentStep : default;
        public bool IsActive => _isActive;

        // ── Sub-components ────────────────────────────────────────────────────
        [SerializeField] private SnellenTestStepRunner _stepRunner;
        [SerializeField] private CustomerFeedbackDirector _feedbackDirector;
        [SerializeField] private WheelDetentInput _wheelInput;

        // ── Session dependencies ──────────────────────────────────────────────
        private SnellenTestData _data;
        private SnellenTestConfig _config;
        private CPlayerController _player;
        private CustomerPatience _customerPatience;

        private Transform _playerMinigamePosition;
        private Transform _phoropterTargetPosition;
        private Transform _dialParent;
        private Vector3 _dialOriginalPosition;
        private Quaternion _dialOriginalRotation;

        private bool _isActive;

        // ── Initialization ────────────────────────────────────────────────────

        public void Initialize(
            SnellenTestData data,
            SnellenTestConfig config,
            Transform playerMinigamePosition,
            Transform phoropterTargetPosition,
            CustomerPatience customerPatience = null)
        {
            _data = data;
            _config = config;
            _playerMinigamePosition = playerMinigamePosition;
            _phoropterTargetPosition = phoropterTargetPosition;
            _customerPatience = customerPatience;

            _player = FindAnyObjectByType<CPlayerController>();

            var dial = FindAnyObjectByType<PhoropterDial>();
            if (dial != null)
                _dialParent = dial.transform.parent != null ? dial.transform.parent : dial.transform;

            // Feedback director
            _feedbackDirector.Initialize(config.dialogueDebounceSeconds);
            _feedbackDirector.OnAudioCue += cue => OnAudioCue?.Invoke(cue);

            // Step runner
            _stepRunner.Initialize(data, config, _feedbackDirector);
            _stepRunner.OnValueChanged += val => OnValueChanged?.Invoke(val);
            _stepRunner.OnStepChanged += step => OnStepChanged?.Invoke(step);
            _stepRunner.OnAllStepsComplete += HandleAllStepsComplete;

            // Wheel input
            _wheelInput.Initialize(config, customerPatience);
            _wheelInput.OnDetentScrolled += _stepRunner.HandleScrollDelta;
            _wheelInput.OnConfirmPressed += _stepRunner.ConfirmCurrentStep;
            _wheelInput.OnCancelPressed += HandleCancelPressed;

            if (_customerPatience != null)
                _customerPatience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
        }

        // ── Session lifecycle ─────────────────────────────────────────────────

        public void StartMiniGame()
        {
            if (_isActive) return;

            Active = this;
            _isActive = true;

            // Move phoropter into eyepiece position
            if (_dialParent != null)
            {
                _dialOriginalPosition = _dialParent.position;
                _dialOriginalRotation = _dialParent.rotation;
                _dialParent.SetPositionAndRotation(
                    _phoropterTargetPosition.position,
                    _phoropterTargetPosition.rotation);
            }

            // Teleport player to minigame seat
            if (_player != null && _playerMinigamePosition != null)
            {
                _player.TeleportWithAnimation(
                    _playerMinigamePosition.position,
                    _playerMinigamePosition.rotation,
                    _config.playerTeleportDuration,
                    _config.playerTeleportEasingCurve.Evaluate);
            }

            _config.onSwitchToMinigameInputMap.Raise();

            _stepRunner.BeginSession();
        }

        public void Cancel() => HandleCancelPressed();

        /// <summary>Forces confirmation of the current step (UI / legacy callers).</summary>
        public void Complete()
        {
            if (_stepRunner == null)
            {
                Debug.LogError("[SnellenTestSession.Complete] _stepRunner is null — prefab field likely not wired in Unity Inspector.", this);
                return;
            }
            if (Active == null)
            {
                Debug.LogWarning("[SnellenTestSession.Complete] Active session is null — Confirm button has no target.", this);
                return;
            }

            var before = _stepRunner.CurrentStep.CurrentValue;
            _stepRunner.ConfirmCurrentStep();
            Debug.Log("[SnellenTestSession.Complete] Step committed: " + before.ToString("F2") + " / target=" + _stepRunner.CurrentStep.TargetValue.ToString("F2") + " dist=" + Mathf.Abs(before - _stepRunner.CurrentStep.TargetValue).ToString("F2") + " tolerance=" + _stepRunner.CurrentStep.Tolerance.ToString("F2"));
            onConfirmValue.Raise();
        }

        /// <summary>Sets the current dial value directly (PhoropterDial drag, etc.).</summary>
        public void UpdateCurrentValue(float newValue)
        {
            if (_stepRunner == null || !_isActive) return;
            var step = _stepRunner.CurrentStep;
            step.CurrentValue = Mathf.Clamp(newValue, step.MinValue, step.MaxValue);
            OnValueChanged?.Invoke(step.CurrentValue);
            OnStepChanged?.Invoke(step);
            _feedbackDirector?.ScheduleCue(step);
        }

        // ── Session event handlers ────────────────────────────────────────────

        private void HandleAllStepsComplete(PrescriptionTicket ticket)
        {
            _isActive = false;
            OnTicketGenerated?.Invoke(ticket);
            Teardown();
        }

        private void HandleCancelPressed()
        {
            if (!_isActive) return;
            _isActive = false;

            if (_customerPatience != null && _config != null)
                _customerPatience.ModifyPatience(-_customerPatience.MaxPatience * _config.cancelPatiencePercentage);

            OnSessionCancelled?.Invoke();
            onCancelMinigame.Raise();
            Teardown();
        }

        private void HandlePatienceDepleted()
        {
            if (!_isActive) return;
            _isActive = false;

            OnSessionAborted?.Invoke();
            Teardown();
        }

        // ── Teardown ──────────────────────────────────────────────────────────

        private void Teardown()
        {
            _feedbackDirector?.CancelPending();

            if (_wheelInput != null)
            {
                _wheelInput.OnDetentScrolled -= _stepRunner.HandleScrollDelta;
                _wheelInput.OnConfirmPressed -= _stepRunner.ConfirmCurrentStep;
                _wheelInput.OnCancelPressed -= HandleCancelPressed;
            }

            if (_customerPatience != null)
                _customerPatience.OnPatienceDepleted.RemoveListener(HandlePatienceDepleted);

            _config.onSwitchToPlayerInputMap.Raise();

            if (_dialParent != null)
                _dialParent.SetPositionAndRotation(_dialOriginalPosition, _dialOriginalRotation);

            if (Active == this) Active = null;
            Destroy(gameObject);
        }
    }
}
