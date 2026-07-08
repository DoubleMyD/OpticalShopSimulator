using Blocks.Gameplay.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Event Listeners")]
        [Tooltip("The same event asset assigned to StarterAssetsInputs for movement.")]
        [SerializeField] private Vector2Event onMoveInput;
        [Tooltip("The same event asset assigned to StarterAssetsInputs for looking.")]
        [SerializeField] private Vector2Event onLookInput;
        [Tooltip("The same event asset assigned to StarterAssetsInputs for jump press.")]
        [SerializeField] private GameEvent onJumpPressed;
        [Tooltip("The same event asset assigned to StarterAssetsInputs for sprint state.")]
        [SerializeField] private BoolEvent onSprintStateChanged;

        [Header("Player")]
        public float MoveSpeed = 4.0f;
        public float SprintSpeed = 6.0f;
        public float RotationSpeed = 1.0f;
        public float SpeedChangeRate = 10.0f;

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

        [Header("Cinemachine")]
        public GameObject CinemachineCameraTarget;
        public float TopClamp = 90.0f;
        public float BottomClamp = -90.0f;

        // Local state copies derived from events
        private Vector2 _moveVector;
        private Vector2 _lookVector;
        private bool _isSprinting;
        private bool _jumpRequested;

        // cinemachine
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private CharacterController _controller;
        private GameObject _mainCamera;

        private const float _threshold = 0.01f;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
                return false;
#endif
            }
        }

        private void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _controller = GetComponent<CharacterController>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
            Debug.LogError("Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        private void OnEnable()
        {
            // Subscribe to your SO Event architecture
            if (onMoveInput != null) onMoveInput.RegisterListener(HandleMoveInput);
            if (onLookInput != null) onLookInput.RegisterListener(HandleLookInput);
            if (onJumpPressed != null) onJumpPressed.RegisterListener(HandleJumpPressed);
            if (onSprintStateChanged != null) onSprintStateChanged.RegisterListener(HandleSprintState);
        }

        private void OnDisable()
        {
            // Unsubscribe to protect against memory leaks
            if (onMoveInput != null) onMoveInput.UnregisterListener(HandleMoveInput);
            if (onLookInput != null) onLookInput.UnregisterListener(HandleLookInput);
            if (onJumpPressed != null) onJumpPressed.UnregisterListener(HandleJumpPressed);
            if (onSprintStateChanged != null) onSprintStateChanged.UnregisterListener(HandleSprintState);
        }

        private void Update()
        {
            JumpAndGravity();
            GroundedCheck();
            Move();
        }

        private void LateUpdate()
        {
            CameraRotation();
        }

        #region SO Event Callbacks

        private void HandleMoveInput(Vector2 value) => _moveVector = value;
        private void HandleLookInput(Vector2 value) => _lookVector = value;
        private void HandleSprintState(bool value) => _isSprinting = value;
        private void HandleJumpPressed()
        {
            if (_jumpTimeoutDelta <= 0.0f && Grounded)
            {
                _jumpRequested = true;
            }
        }

        #endregion

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
        }

        private void CameraRotation()
        {
            if (_lookVector.sqrMagnitude >= _threshold)
            {
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
                
                _cinemachineTargetPitch += _lookVector.y * RotationSpeed * deltaTimeMultiplier;
                _rotationVelocity = _lookVector.x * RotationSpeed * deltaTimeMultiplier;

                _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

                CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);
                transform.Rotate(Vector3.up * _rotationVelocity);
            }
            
            // Frame-by-frame mouse input shouldn't carry over continuously if mouse stops moving
            if (IsCurrentDeviceMouse)
            {
                _lookVector = Vector2.zero;
            }
        }

        private void Move()
        {
            float targetSpeed = _isSprinting ? SprintSpeed : MoveSpeed;

            if (_moveVector == Vector2.zero) targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            
            // Assuming default digital movement since analog flag was removed from input script
            float inputMagnitude = 1f; 

            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            Vector3 inputDirection = new Vector3(_moveVector.x, 0.0f, _moveVector.y).normalized;

            if (_moveVector != Vector2.zero)
            {
                inputDirection = transform.right * _moveVector.x + transform.forward * _moveVector.y;
            }

            _controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;

                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                if (_jumpRequested)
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

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
        }
    }
}