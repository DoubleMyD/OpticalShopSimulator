using System.Collections;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CPlayerController : MonoBehaviour, IMovementController, ITeleport, IExternalForce, IVerticalVelocityControl, IBodyDirection, IPlayerInputLocking
{
    #region Fields

    [Header("Event Listeners")]
    [Tooltip("The same event asset assigned to StarterAssetsInputs for movement.")]
    [SerializeField] private Vector2Event onMoveInput;
    [Tooltip("The same event asset assigned to StarterAssetsInputs for looking.")]
    [SerializeField] private Vector2Event onLookInput;
    [Tooltip("The same event asset assigned to StarterAssetsInputs for jump press.")]
    [SerializeField] private GameEvent onJumpPressed;
    [Tooltip("The same event asset assigned to StarterAssetsInputs for sprint state.")]
    [SerializeField] private BoolEvent onSprintStateChanged;

    [Header("Step Timing")]
    [Tooltip("Minimum horizontal distance to travel before playing the next footstep.")]
    [SerializeField] private float stepDistanceInterval = 1f;
    private Vector2 _lastFootstepPositionXZ;

    [Header("Player")]
    public float MoveSpeed = 4.0f;
    public float SprintSpeed = 6.0f;
    public float RotationSpeed = 1.0f;
    public float SpeedChangeRate = 10.0f;
    public bool InvertYAxis = false;

    [Space(10)]
    public float JumpHeight = 1.2f;
    public float Gravity = -15.0f;

    [Space(10)]
    public float JumpTimeout = 0.1f;
    public float FallTimeout = 0.15f;

    [Header("Player Grounded")]
    public bool Grounded = true;
    public float GroundedOffset = -0.14f;
    public float GroundedRadius = 0.5f;
    public LayerMask GroundLayers;

    [Header("Slope Handling")]
    public float SlopeForce = 5f;
    public float SlopeForceRayLength = 1.5f;

    // IMovementController properties
    public Vector3 Forward => transform.forward;
    public float VerticalVelocity { get => _verticalVelocity; set => _verticalVelocity = value; }

    [Header("External Physics")]
    public float ForceDecayRate = 5f;
    private Vector3 _externalForce;
    private Coroutine _activeMoveCoroutine;

    [Header("Juice / Game Feel")]
    public float CoyoteTime = 0.15f; // Jump window after leaving ground
    private float _timeLastGrounded;

    private bool _inputEnabled = true;

    public bool IsInputEnabled => _inputEnabled;
    public Vector2 CurrentMoveInput => _moveVector;
    public bool IsSprinting => _isSprinting;
    public bool IsJumpRequested => _jumpRequested;

    [Header("Cinemachine")]
    public GameObject CinemachineCameraTarget;
    public float TopClamp = 89.0f;
    public float BottomClamp = -89.0f;

    // Local state copies derived from events
    private Vector2 _moveVector;
    private bool _isSprinting;
    private bool _jumpRequested;

    // player
    private float _speed;
    private float _verticalVelocity;
    private float _terminalVelocity = 53.0f;
    private bool _isTeleporting = false;

    // timeout deltatime
    private float _jumpTimeoutDelta;
    private float _fallTimeoutDelta;

    private CharacterController _controller;
    private CCameraController _cameraController;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        _cameraController = GetComponent<CCameraController>();
        if (_cameraController == null)
        {
            _cameraController = gameObject.AddComponent<CCameraController>();
        }
        _cameraController.SetInputEnabled(_inputEnabled);
    }

    private void Start()
    {
        _controller = GetComponent<CharacterController>();
        _cameraController.Configure(onLookInput, CinemachineCameraTarget, RotationSpeed, InvertYAxis, TopClamp, BottomClamp);
        _cameraController.SetInputEnabled(_inputEnabled);

        _jumpTimeoutDelta = JumpTimeout;
        _fallTimeoutDelta = FallTimeout;
        _lastFootstepPositionXZ = new Vector2(transform.position.x, transform.position.z);
    }

    private void OnDestroy()
    {
        // foreach (var addon in m_Addons)
        //     addon.OnPlayerDespawn();
    }

    private void OnEnable()
    {
        if (_inputEnabled)
        {
            RegisterInputListeners();
        }
    }

    private void OnDisable()
    {
        UnregisterInputListeners();
        ResetBufferedInputs();
    }

    private void Update()
    {
        JumpAndGravity();
        GroundedCheck();
        Move();
    }

    private void LateUpdate()
    {
        SyncBodyYawWithCamera();
    }

    #endregion

    #region SO Event Callbacks

    private void HandleMoveInput(Vector2 value)
    {
        if (!_inputEnabled) return;
        _moveVector = value;
    }

    private void HandleSprintState(bool value)
    {
        if (!_inputEnabled) return;
        _isSprinting = value;
    }

    private void HandleJumpPressed()
    {
        if (!_inputEnabled) return;

        if (_jumpTimeoutDelta <= 0.0f && (Grounded || (Time.time - _timeLastGrounded <= CoyoteTime)))
        {
            _jumpRequested = true;
        }
    }

    #endregion

    #region Public Methods

    public void SetInvertYAxis(bool value)
    {
        InvertYAxis = value;

        if (_cameraController == null)
        {
            _cameraController = GetComponent<CCameraController>();
        }

        if (_cameraController != null)
        {
            _cameraController.SetInvertYAxis(value);
        }
    }

    public void SetRotationSpeed(float value)
    {
        RotationSpeed = Mathf.Max(0.05f, value);

        if (_cameraController == null)
        {
            _cameraController = GetComponent<CCameraController>();
        }

        if (_cameraController != null)
        {
            _cameraController.SetRotationSpeed(RotationSpeed);
        }
    }

    // IMovementController
    public void SetPosition(Vector3 position) => transform.position = position;
    public void SetRotation(Quaternion rotation) => transform.rotation = rotation;
    public void ApplyExternalForce(Vector3 force) { _externalForce += force; }
    public void SetVerticalVelocity(float velocity) => VerticalVelocity = velocity;

    /// <summary>Smoothly interpolates position to target over time. Cancel with CancelSmoothMove().</summary>
    public Coroutine MoveToSmooth(Vector3 target, Quaternion lookRotation, float duration, bool ignoreY = false)
    {
        if (duration <= 0f) throw new System.ArgumentException("Duration must be positive.", nameof(duration));
        var coroutine = StartCoroutine(MoveToSmoothImpl(target, lookRotation, duration, ignoreY));
        _activeMoveCoroutine = coroutine;
        return coroutine;
    }

    /// <summary>Animated teleport with configurable easing curve. Cancel with CancelSmoothMove().</summary>
    public Coroutine TeleportWithAnimation(Vector3 target, Quaternion lookRotation, float duration, System.Func<float, float> easingCurve = null)
    {
        if (duration <= 0f) throw new System.ArgumentException("Duration must be positive.", nameof(duration));
        var coroutine = StartCoroutine(TeleportWithAnimationImpl(target, lookRotation, duration, easingCurve));
        _activeMoveCoroutine = coroutine;
        return coroutine;
    }

    /// <summary>Cancels any active smooth move or teleport animation.</summary>
    public void CancelSmoothMove()
    {
        if (_activeMoveCoroutine != null)
        {
            StopCoroutine(_activeMoveCoroutine);
            _activeMoveCoroutine = null;
            _isTeleporting = false;
            SetInputEnabled(true);
        }
    }

    /// <summary>Configures player and camera SO input channels programmatically.</summary>
    public void ConfigureInputEvents(
        Vector2Event moveInput,
        Vector2Event lookInput,
        GameEvent jumpPressed,
        BoolEvent sprintStateChanged,
        GameObject cameraTarget = null)
    {
        UnregisterInputListeners();
        onMoveInput = moveInput;
        onLookInput = lookInput;
        onJumpPressed = jumpPressed;
        onSprintStateChanged = sprintStateChanged;
        if (cameraTarget != null)
        {
            CinemachineCameraTarget = cameraTarget;
        }

        if (_inputEnabled && isActiveAndEnabled)
        {
            RegisterInputListeners();
        }

        if (_cameraController == null)
        {
            _cameraController = GetComponent<CCameraController>() ?? gameObject.AddComponent<CCameraController>();
        }

        _cameraController.Configure(onLookInput, CinemachineCameraTarget, RotationSpeed, InvertYAxis, TopClamp, BottomClamp);
        _cameraController.SetInputEnabled(_inputEnabled);
    }

    // IPlayerInputLocking
    public void SetInputEnabled(bool enabled)
    {
        if (_cameraController == null)
        {
            _cameraController = GetComponent<CCameraController>();
        }

        if (_inputEnabled == enabled)
        {
            _cameraController?.SetInputEnabled(enabled);
            return;
        }

        _inputEnabled = enabled;

        if (!enabled)
        {
            UnregisterInputListeners();
            ResetBufferedInputs();
        }
        else if (isActiveAndEnabled)
        {
            RegisterInputListeners();
        }

        _cameraController?.SetInputEnabled(enabled);
    }

    #endregion

    #region Private Methods

    private void RegisterInputListeners()
    {
        if (onMoveInput != null) onMoveInput.RegisterListener(HandleMoveInput);
        if (onJumpPressed != null) onJumpPressed.RegisterListener(HandleJumpPressed);
        if (onSprintStateChanged != null) onSprintStateChanged.RegisterListener(HandleSprintState);
    }

    private void UnregisterInputListeners()
    {
        if (onMoveInput != null) onMoveInput.UnregisterListener(HandleMoveInput);
        if (onJumpPressed != null) onJumpPressed.UnregisterListener(HandleJumpPressed);
        if (onSprintStateChanged != null) onSprintStateChanged.UnregisterListener(HandleSprintState);
    }

    private void ResetBufferedInputs()
    {
        _moveVector = Vector2.zero;
        _isSprinting = false;
        _jumpRequested = false;
        _speed = 0f;
    }

    private void SyncBodyYawWithCamera()
    {
        if (_cameraController == null || _isTeleporting || !_inputEnabled)
        {
            return;
        }

        Vector3 rotation = transform.eulerAngles;
        rotation.y = _cameraController.CurrentYaw;
        transform.rotation = Quaternion.Euler(rotation);
    }

    private void GroundedCheck()
    {
        Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
        Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

        if (Grounded)
        {
            _timeLastGrounded = Time.time;
        }
    }

    private void Move()
    {
        if (!_inputEnabled) return;

        float targetSpeed = _isSprinting ? SprintSpeed : MoveSpeed;

        if (_moveVector == Vector2.zero) targetSpeed = 0.0f;

        float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
        float speedOffset = 0.1f;

        if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
        {
            _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed, Time.deltaTime * SpeedChangeRate);
            _speed = Mathf.Round(_speed * 1000f) / 1000f;
        }
        else
        {
            _speed = targetSpeed;
        }

        Vector3 inputDirection = Vector3.zero;
        if (_moveVector != Vector2.zero)
        {
            inputDirection = transform.right * _moveVector.x + transform.forward * _moveVector.y;
        }
        Vector3 movement = inputDirection.normalized * _speed;

        if (_externalForce.magnitude > 0.01f)
        {
            movement += _externalForce;
            _externalForce = Vector3.Lerp(_externalForce, Vector3.zero, ForceDecayRate * Time.deltaTime);
        }
        else
        {
            _externalForce = Vector3.zero;
        }

        movement.y = _verticalVelocity;

        if (OnSlope() && _moveVector != Vector2.zero)
        {
            movement += Vector3.down * SlopeForce;
        }

        _controller.Move(movement * Time.deltaTime);

        // Footstep trigger: play when walking/running, phase by horizontal distance (06: SoundCueId via GCR port)
        if (_speed > 0.1f && Grounded)
        {
            float xzDist = Vector2.Distance(
                _lastFootstepPositionXZ,
                new Vector2(transform.position.x, transform.position.z));

            if (xzDist >= stepDistanceInterval)
            {
                GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.Footstep, 1f, null, transform);
                _lastFootstepPositionXZ = new Vector2(transform.position.x, transform.position.z);
            }
        }
    }

    private void JumpAndGravity()
    {
        if (!_inputEnabled)
        {
            _jumpRequested = false;
        }

        if (Grounded)
        {
            _fallTimeoutDelta = FallTimeout;

            if (_verticalVelocity < 0.0f)
            {
                _verticalVelocity = -2f;
            }

            if (_jumpRequested && _inputEnabled)
            {
                _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                _jumpRequested = false; // Reset request immediately upon consumption
            }

            if (_jumpTimeoutDelta >= 0.0f)
            {
                _jumpTimeoutDelta -= Time.deltaTime;
            }
        }
        else
        {
            _jumpTimeoutDelta = JumpTimeout;

            if (_fallTimeoutDelta >= 0.0f)
            {
                _fallTimeoutDelta -= Time.deltaTime;
            }

            _jumpRequested = false;
        }

        if (_verticalVelocity < _terminalVelocity)
        {
            _verticalVelocity += Gravity * Time.deltaTime;
        }
    }

    private bool OnSlope()
    {
        if (_jumpRequested || _verticalVelocity > 0) return false;

        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, _controller.height / 2f * SlopeForceRayLength, GroundLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal != Vector3.up) return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
        Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

        if (Grounded) Gizmos.color = transparentGreen;
        else Gizmos.color = transparentRed;

        Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
    }

    private IEnumerator MoveToSmoothImpl(Vector3 target, Quaternion lookRotation, float duration, bool ignoreY)
    {
        SetInputEnabled(false);

        Vector3 startPos = transform.position;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 result;
            if (ignoreY)
            {
                result = Vector3.LerpUnclamped(startPos, target, t);
                result.y = startPos.y;
            }
            else { result = Vector3.LerpUnclamped(startPos, target, t); }

            transform.SetPositionAndRotation(result, Quaternion.Lerp(transform.rotation, lookRotation, t));
        }
        transform.SetPositionAndRotation(target, lookRotation);

        SetInputEnabled(true);
        _activeMoveCoroutine = null;
    }

    private IEnumerator TeleportWithAnimationImpl(Vector3 target, Quaternion lookRotation, float duration, System.Func<float, float> easingCurve)
    {
        _isTeleporting = true;

        SetInputEnabled(false);

        if (easingCurve == null) easingCurve = (t) => Mathf.SmoothStep(0f, 1f, t);

        Vector3 startPos = transform.position;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = easingCurve(t);

            transform.SetPositionAndRotation(Vector3.LerpUnclamped(startPos, target, eased), Quaternion.Lerp(transform.rotation, lookRotation, t));
        }
        transform.SetPositionAndRotation(target, lookRotation);

        if (_cameraController != null)
        {
            _cameraController.SetYaw(lookRotation.eulerAngles.y);
        }

        SetInputEnabled(true);
        _activeMoveCoroutine = null;
        _isTeleporting = false;
    }

    #endregion
}