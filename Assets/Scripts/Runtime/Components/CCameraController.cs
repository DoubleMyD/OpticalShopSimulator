using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class CCameraController : MonoBehaviour
{
    [Header("Event Listeners")]
    [Tooltip("The same event asset assigned to the input handler for looking.")]
    [SerializeField] private Vector2Event onLookInput;

    [Header("Camera")]
    [SerializeField] private GameObject cinemachineCameraTarget;
    [SerializeField] private float rotationSpeed = 1.0f;
    [SerializeField] private bool invertYAxis;
    [SerializeField] private float topClamp = 89.0f;
    [SerializeField] private float bottomClamp = -89.0f;

    public float CurrentYaw => _yaw;
    public float CurrentPitch => _pitch;
    public bool IsInputEnabled => _inputEnabled;
    public float RotationSpeed => rotationSpeed;
    public bool InvertYAxis => invertYAxis;

    private float _pitch;
    private float _yaw;
    private float _yMultiplier = 1f;
    private bool _inputEnabled = true;
    private PlayerInput _playerInput;

    private const float Threshold = 0.01f;

    private bool IsCurrentDeviceMouse
    {
        get
        {
            if (_playerInput != null)
            {
                return _playerInput.currentControlScheme == "KeyboardMouse" ||
                       _playerInput.currentControlScheme == "Keyboard&Mouse";
            }

            return Mouse.current != null || !Application.isPlaying;
        }
    }

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _yaw = transform.eulerAngles.y;
        SetInvertYAxis(invertYAxis);
    }

    private void OnEnable()
    {
        SyncLookListenerRegistration();
    }

    private void OnDisable()
    {
        if (onLookInput != null)
        {
            onLookInput.UnregisterListener(HandleLookInput);
        }
    }

    private void LateUpdate()
    {
        if (cinemachineCameraTarget == null)
        {
            return;
        }

        cinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_pitch, 0.0f, 0.0f);
    }

    public void Configure(Vector2Event lookInputEvent, GameObject cameraTarget, float sensitivity, bool invertY, float maxPitch, float minPitch)
    {
        if (onLookInput != lookInputEvent)
        {
            if (onLookInput != null)
            {
                onLookInput.UnregisterListener(HandleLookInput);
            }

            onLookInput = lookInputEvent;
        }

        SyncLookListenerRegistration();

        cinemachineCameraTarget = cameraTarget;
        rotationSpeed = sensitivity;
        topClamp = maxPitch;
        bottomClamp = minPitch;
        invertYAxis = invertY;
        SetInvertYAxis(invertYAxis);
    }

    /// <summary>Enables or disables camera look input processing and listener registration.</summary>
    public void SetInputEnabled(bool enabled)
    {
        if (_inputEnabled == enabled)
        {
            SyncLookListenerRegistration();
            return;
        }

        _inputEnabled = enabled;
        SyncLookListenerRegistration();
    }

    public void SetInvertYAxis(bool value)
    {
        invertYAxis = value;
        _yMultiplier = value ? -1f : 1f;
    }

    public void SetRotationSpeed(float value)
    {
        rotationSpeed = Mathf.Max(0.05f, value);
    }

    private void SyncLookListenerRegistration()
    {
        if (onLookInput == null)
        {
            return;
        }

        if (_inputEnabled && isActiveAndEnabled)
        {
            onLookInput.RegisterListener(HandleLookInput);
        }
        else
        {
            onLookInput.UnregisterListener(HandleLookInput);
        }
    }

    private void HandleLookInput(Vector2 lookInput)
    {
        if (!_inputEnabled)
        {
            return;
        }

        bool isMouse = IsCurrentDeviceMouse;

        // Fixed: Mice do not have analog stick drift, so they should completely bypass the deadzone threshold.
        if (!isMouse && lookInput.sqrMagnitude < Threshold)
        {
            return;
        }

        float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

        _pitch -= lookInput.y * rotationSpeed * deltaTimeMultiplier * _yMultiplier;
        _yaw += lookInput.x * rotationSpeed * deltaTimeMultiplier;

        _pitch = ClampAngle(_pitch, bottomClamp, topClamp);
    }

    private static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360f) angle += 360f;
        if (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }

    public void SetYaw(float newYaw)
    {
        _yaw = newYaw;
    }
}
