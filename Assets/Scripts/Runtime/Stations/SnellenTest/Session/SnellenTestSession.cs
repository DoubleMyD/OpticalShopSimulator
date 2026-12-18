using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.SnellenTest;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;
using DomainPrescription = OpticalShop.Domain.Customers.Prescription;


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
        public bool NoCylinderTarget;

        public bool IsRightEye => Phase == ExamPhase.OD_Sphere
                               || Phase == ExamPhase.OD_Cylinder
                               || Phase == ExamPhase.OD_Axis;
    }

    /// <summary>
    /// Instance-scoped Unity coordinator for the Snellen Eye Test minigame.
    /// Handles phoropter/player positioning, input map switching, and session lifecycle,
    /// delegating step sequencing and evaluation to SnellenExamSession via SnellenTestStepRunner.
    /// </summary>
    public class SnellenTestSession : MonoBehaviour
    {
        [Header("Game Events")]
        [SerializeField] private GameEvent onCancelMinigame;

        // ── Instance events (WF-006: no static singleton or static event state) ──
        public event Action<float> OnValueChanged;
        public event Action<ExamStepInfo> OnStepChanged;
        public event Action<string> OnAudioCue;
        public event Action<PrescriptionTicket> OnTicketGenerated;
        public event Action OnSessionCancelled;
        public event Action OnSessionAborted;

        // ── Public accessors ──────────────────────────────────────────────────
        public SnellenTestData Data => _data;
        public float CurrentValue => _stepRunner != null ? _stepRunner.CurrentStep.CurrentValue : 0f;
        public ExamStepInfo CurrentStep => _stepRunner != null ? _stepRunner.CurrentStep : default;
        public bool IsActive => _isActive;
        public SnellenExamSession DomainSession => _stepRunner != null ? _stepRunner.DomainSession : null;
        public DomainPrescription FinalizedPrescription => _stepRunner != null ? _stepRunner.FinalizedPrescription : null;

        // ── Sub-components ────────────────────────────────────────────────────
        [SerializeField] private SnellenTestStepRunner _stepRunner;
        [SerializeField] private CustomerFeedbackDirector _feedbackDirector;
        [SerializeField] private WheelDetentInput _wheelInput;

        // ── Session dependencies ──────────────────────────────────────────────
        private SnellenTestData _data;
        private SnellenTestConfig _config;
        private CPlayerController _player;
        private CustomerPatience _customerPatience;
        private SnellenChartBlur _chartBlur;
        private PhoropterDial _phoropterDial;

        private Transform _playerMinigamePosition;
        private Transform _phoropterTargetPosition;
        private Transform _dialParent;
        private Vector3 _dialOriginalPosition;
        private Quaternion _dialOriginalRotation;

        private bool _isActive;
        private bool _isSubscribed;
        private bool _tornDown;
        private UiFocusService _activeFocusService;

        // ── Initialization ────────────────────────────────────────────────────

        public void Initialize(
            SnellenTestData data,
            SnellenTestConfig config,
            SnellenExamSession domainSession,
            Transform playerMinigamePosition,
            Transform phoropterTargetPosition,
            CustomerPatience customerPatience = null,
            SnellenChartBlur chartBlur = null,
            PhoropterDial phoropterDial = null,
            IAudioPort audioPort = null)
        {
            _data = data;
            _config = config;
            _playerMinigamePosition = playerMinigamePosition;
            _phoropterTargetPosition = phoropterTargetPosition;
            _customerPatience = customerPatience;
            _chartBlur = chartBlur;
            _phoropterDial = phoropterDial;
            _tornDown = false;

            if (_stepRunner == null) _stepRunner = GetComponentInChildren<SnellenTestStepRunner>(true);
            if (_feedbackDirector == null) _feedbackDirector = GetComponentInChildren<CustomerFeedbackDirector>(true);
            if (_wheelInput == null) _wheelInput = GetComponentInChildren<WheelDetentInput>(true);

            _player = FindAnyObjectByType<CPlayerController>();

            if (_phoropterDial == null && _data?.PhoropterTransform != null)
                _phoropterDial = _data.PhoropterTransform.GetComponent<PhoropterDial>();
            if (_phoropterDial == null)
                _phoropterDial = FindAnyObjectByType<PhoropterDial>();

            if (_phoropterDial != null)
                _dialParent = _phoropterDial.transform.parent != null ? _phoropterDial.transform.parent : _phoropterDial.transform;

            if (_feedbackDirector != null)
            {
                float debounce = config != null ? config.dialogueDebounceSeconds : 0.25f;
                _feedbackDirector.Initialize(debounce);
            }

            if (_stepRunner != null)
                _stepRunner.Initialize(data, config, _feedbackDirector, domainSession, audioPort);

            if (_wheelInput != null)
                _wheelInput.Initialize(config, customerPatience, audioPort);

            BindSubComponentEvents();
        }

        // ── Session lifecycle ─────────────────────────────────────────────────

        public void StartMiniGame()
        {
            if (_isActive) return;

            _isActive = true;

            _chartBlur?.BindSession(this);
            _phoropterDial?.BindSession(this);

            // Move phoropter into eyepiece position
            if (_dialParent != null && _phoropterTargetPosition != null)
            {
                _dialOriginalPosition = _dialParent.position;
                _dialOriginalRotation = _dialParent.rotation;
                _dialParent.SetPositionAndRotation(
                    _phoropterTargetPosition.position,
                    _phoropterTargetPosition.rotation);
            }

            // Teleport player to minigame seat
            if (_player != null && _playerMinigamePosition != null && _config != null)
            {
                Func<float, float> easing = _config.playerTeleportEasingCurve != null
                    ? _config.playerTeleportEasingCurve.Evaluate
                    : null;
                _player.TeleportWithAnimation(
                    _playerMinigamePosition.position,
                    _playerMinigamePosition.rotation,
                    _config.playerTeleportDuration,
                    easing);
            }

            _activeFocusService = GameCompositionRoot.Instance?.UiFocusService;
            if (_activeFocusService != null)
            {
                _activeFocusService.PushFocus(this, CInputHandler.InputState.Minigame, onEscape: null);
            }
            else if (_config != null && _config.onSwitchToMinigameInputMap != null)
            {
                _config.onSwitchToMinigameInputMap.Raise();
            }

            _stepRunner?.BeginSession();
        }

        public void Cancel() => HandleCancelPressed();

        /// <summary>Adjusts the active step by discrete wheel detents.</summary>
        public void AdjustCurrentStepByNotches(int notchDelta)
        {
            if (!_isActive || _stepRunner == null)
                return;

            _stepRunner.HandleScrollDelta(notchDelta);
        }

        /// <summary>Confirms the current step and advances to the next phase (or finalizes).</summary>
        public void Complete()
        {
            if (_stepRunner == null)
            {
                Debug.LogError("[SnellenTestSession.Complete] _stepRunner is null.", this);
                return;
            }

            if (!_isActive)
            {
                Debug.LogWarning("[SnellenTestSession.Complete] Session is not active.", this);
                return;
            }

            _stepRunner.ConfirmCurrentStep();
        }

        /// <summary>
        /// Confirms the current step from live player interaction ([E] or UI button).
        /// Rejects Sphere confirmation when no lens (0.00 D) is inserted per GDD §20.3.
        /// </summary>
        public bool TryConfirmInteractiveStep()
        {
            if (!_isActive || _stepRunner == null)
                return false;

            ExamStepInfo step = _stepRunner.CurrentStep;
            bool isSpherePhase = step.Phase == ExamPhase.OD_Sphere || step.Phase == ExamPhase.OS_Sphere;
            if (isSpherePhase && Mathf.Abs(step.CurrentValue) < 0.001f)
            {
                OnAudioCue?.Invoke(UiStringKeys.StationSnellenSelectSphereFirst);
                return false;
            }

            _stepRunner.ConfirmCurrentStep();
            return true;
        }

        /// <summary>Sets the current dial value directly (PhoropterDial drag or tests).</summary>
        public void UpdateCurrentValue(float newValue)
        {
            if (_stepRunner == null || !_isActive) return;
            _stepRunner.SetCurrentValue(newValue);
        }

        // ── Sub-component wiring ──────────────────────────────────────────────

        private void BindSubComponentEvents()
        {
            if (_isSubscribed)
                return;

            if (_feedbackDirector != null)
                _feedbackDirector.OnAudioCue += HandleFeedbackCue;

            if (_stepRunner != null)
            {
                _stepRunner.OnValueChanged += HandleStepValueChanged;
                _stepRunner.OnStepChanged += HandleStepChanged;
                _stepRunner.OnAllStepsComplete += HandleAllStepsComplete;
            }

            if (_wheelInput != null)
            {
                _wheelInput.OnDetentScrolled += HandleDetentScrolled;
                _wheelInput.OnConfirmPressed += HandleConfirmPressed;
                _wheelInput.OnCancelPressed += HandleCancelPressed;
                _wheelInput.OnInteractiveConfirmPressed += HandleInteractiveConfirmPressed;
            }

            if (_customerPatience != null)
                _customerPatience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);

            _isSubscribed = true;
        }

        private void UnbindSubComponentEvents()
        {
            if (!_isSubscribed)
                return;

            if (_feedbackDirector != null)
                _feedbackDirector.OnAudioCue -= HandleFeedbackCue;

            if (_stepRunner != null)
            {
                _stepRunner.OnValueChanged -= HandleStepValueChanged;
                _stepRunner.OnStepChanged -= HandleStepChanged;
                _stepRunner.OnAllStepsComplete -= HandleAllStepsComplete;
            }

            if (_wheelInput != null)
            {
                _wheelInput.OnDetentScrolled -= HandleDetentScrolled;
                _wheelInput.OnConfirmPressed -= HandleConfirmPressed;
                _wheelInput.OnCancelPressed -= HandleCancelPressed;
                _wheelInput.OnInteractiveConfirmPressed -= HandleInteractiveConfirmPressed;
            }

            if (_customerPatience != null)
                _customerPatience.OnPatienceDepleted.RemoveListener(HandlePatienceDepleted);

            _isSubscribed = false;
        }

        private void HandleFeedbackCue(string cue) => OnAudioCue?.Invoke(cue);
        private void HandleStepValueChanged(float val) => OnValueChanged?.Invoke(val);
        private void HandleStepChanged(ExamStepInfo step) => OnStepChanged?.Invoke(step);
        private void HandleDetentScrolled(int delta) => _stepRunner?.HandleScrollDelta(delta);
        private void HandleConfirmPressed() => _stepRunner?.ConfirmCurrentStep();
        private void HandleInteractiveConfirmPressed() => TryConfirmInteractiveStep();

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

            OnSessionCancelled?.Invoke();
            if (onCancelMinigame != null)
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
            if (_tornDown)
                return;
            _tornDown = true;

            _isActive = false;
            _feedbackDirector?.CancelPending();
            _chartBlur?.UnbindSession();
            _phoropterDial?.UnbindSession();
            _wheelInput?.SetActive(false);
            UnbindSubComponentEvents();
            _stepRunner?.Terminate();

            var focusService = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService;
            if (focusService != null)
            {
                focusService.PopFocus(this);
                _activeFocusService = null;
            }
            else if (_config != null && _config.onSwitchToPlayerInputMap != null)
            {
                _config.onSwitchToPlayerInputMap.Raise();
            }

            if (_dialParent != null && _phoropterTargetPosition != null)
                _dialParent.SetPositionAndRotation(_dialOriginalPosition, _dialOriginalRotation);

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (!_tornDown)
            {
                _isActive = false;
                _feedbackDirector?.CancelPending();
                _chartBlur?.UnbindSession();
                _phoropterDial?.UnbindSession();
                _wheelInput?.SetActive(false);
                UnbindSubComponentEvents();
                _stepRunner?.Terminate();
                _activeFocusService?.PopFocus(this); _activeFocusService = null;
            }
        }
    }
}
