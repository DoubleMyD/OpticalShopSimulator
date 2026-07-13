using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public class CInputHandler : MonoBehaviour
{
    #region Fields

    [Header("Minigame Settings")]
    [Tooltip("Event to raise when the player wants to switch to the minigame input map.")]
    [SerializeField] private GameEvent onSwitchToMinigameInputMap;
    [Tooltip("Event to raise when the drag start action is pressed.")]
    [SerializeField] private Vector2Event onDragStart;
    [Tooltip("Event to raise when the drag action is performed.")]
    [SerializeField] private Vector2Event onDragPerformed;
    [Tooltip("Event to raise when the drag end action is released.")]
    [SerializeField] private GameEvent onDragEnd;

    private Vector2 _currentPointerPosition;

    [Header("Core Game Events")]
    [Tooltip("Raised when the player wants to switch to the player input map.")]
    [SerializeField] private GameEvent onSwitchToPlayerInputMap;
    [Tooltip("Raised when the player provides movement input.")]
    [SerializeField] private Vector2Event onMoveInput;
    [Tooltip("Raised when the player provides look/camera input.")]
    [SerializeField] private Vector2Event onLookInput;
    [Tooltip("Raised when the jump button is pressed.")]
    [SerializeField] private GameEvent onJumpPressed;
    [Tooltip("Raised when the jump button is released.")]
    [SerializeField] private GameEvent onJumpReleased;
    [Tooltip("Raised when the sprint state changes (pressed or released).")]
    [SerializeField] private BoolEvent onSprintStateChanged;
    [Tooltip("Raised when the primary action button is pressed.")]
    [SerializeField] private GameEvent onPrimaryActionPressed;
    [Tooltip("Raised when the primary action button is released.")]
    [SerializeField] private GameEvent onPrimaryActionReleased;
    [Tooltip("Raised when the secondary action button is pressed.")]
    [SerializeField] private GameEvent onSecondaryActionPressed;
    [Tooltip("Raised when the secondary action button is released.")]
    [SerializeField] private GameEvent onSecondaryActionReleased;
    [Tooltip("Raised when the menu button is pressed.")]
    [SerializeField] private GameEvent onMenuPressed;





    private GameplayInputSystem_Actions m_InputActions;

    #endregion

    [Header("Mouse Cursor Settings")]
    public bool cursorLocked = true;
    public bool cursorInputForLook = true;

    #region Unity Lifecycle

    private void Awake()
    {
        // Initialize the auto-generated Input Action class
        m_InputActions = new GameplayInputSystem_Actions();
    }

    private void OnEnable()
    {
        // Enable the action maps and register callbacks
        m_InputActions.Player.Enable();
        RegisterPlayerMapInputActions();
        RegisterMinigameMapInputActions();

        onSwitchToMinigameInputMap.RegisterListener(SwitchToMinigameMode);
        onSwitchToPlayerInputMap.RegisterListener(SwitchToPlayerMode);
    }

    private void OnDisable()
    {
        // Unregister callbacks and disable the action maps to avoid memory leaks
        UnregisterPlayerMapInputActions();
        UnregisterMinigameMapInputActions();

        onSwitchToMinigameInputMap.UnregisterListener(SwitchToMinigameMode);
        onSwitchToPlayerInputMap.UnregisterListener(SwitchToPlayerMode);

        m_InputActions.Player.Disable();
        m_InputActions.Minigame.Disable();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetCursorState(cursorLocked);
    }

    #endregion

    private void SetCursorState(bool newState)
    {
        Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
    }

    #region Input Registration

    private void RegisterPlayerMapInputActions()
    {
        m_InputActions.Player.Move.performed += HandleMove;
        m_InputActions.Player.Move.canceled += HandleMove;

        m_InputActions.Player.Look.performed += HandleLook;
        m_InputActions.Player.Look.canceled += HandleLook;

        m_InputActions.Player.Jump.performed += HandleJumpPressed;
        m_InputActions.Player.Jump.canceled += HandleJumpReleased;

        m_InputActions.Player.Sprint.started += HandleSprintState;
        m_InputActions.Player.Sprint.canceled += HandleSprintState;

        m_InputActions.Player.PrimaryAction.started += HandlePrimaryActionPressed;
        m_InputActions.Player.PrimaryAction.canceled += HandlePrimaryActionReleased;

        m_InputActions.Player.SecondaryAction.started += HandleSecondaryActionPressed;
        m_InputActions.Player.SecondaryAction.canceled += HandleSecondaryActionReleased;

        m_InputActions.Player.Menu.performed += HandleMenuPressed;

    }

    private void UnregisterPlayerMapInputActions()
    {
        m_InputActions.Player.Move.performed -= HandleMove;
        m_InputActions.Player.Move.canceled -= HandleMove;

        m_InputActions.Player.Look.performed -= HandleLook;
        m_InputActions.Player.Look.canceled -= HandleLook;

        m_InputActions.Player.Jump.performed -= HandleJumpPressed;
        m_InputActions.Player.Jump.canceled -= HandleJumpReleased;

        m_InputActions.Player.Sprint.started -= HandleSprintState;
        m_InputActions.Player.Sprint.canceled -= HandleSprintState;

        m_InputActions.Player.PrimaryAction.started -= HandlePrimaryActionPressed;
        m_InputActions.Player.PrimaryAction.canceled -= HandlePrimaryActionReleased;

        m_InputActions.Player.SecondaryAction.started -= HandleSecondaryActionPressed;
        m_InputActions.Player.SecondaryAction.canceled -= HandleSecondaryActionReleased;

        m_InputActions.Player.Menu.performed -= HandleMenuPressed;
    }

    private void RegisterMinigameMapInputActions()
    {
        m_InputActions.Minigame.PrimaryAction.performed += HandleMinigamePrimaryActionPressed;
        m_InputActions.Minigame.PrimaryAction.canceled += HandleMinigamePrimaryActionReleased;
        m_InputActions.Minigame.Point.performed += HandleMinigamePointerMove;
    }

    private void UnregisterMinigameMapInputActions()
    {
        m_InputActions.Minigame.PrimaryAction.performed -= HandleMinigamePrimaryActionPressed;
        m_InputActions.Minigame.PrimaryAction.canceled -= HandleMinigamePrimaryActionReleased;
        m_InputActions.Minigame.Point.performed -= HandleMinigamePointerMove;
    }

    #endregion

    #region Input Handlers

    private void HandleMove(InputAction.CallbackContext context)
    {
        onMoveInput?.Raise(context.ReadValue<Vector2>());
    }

    private void HandleLook(InputAction.CallbackContext context)
    {
        if (cursorInputForLook)
        {
            onLookInput?.Raise(context.ReadValue<Vector2>());
        }
    }

    //player map events
    private void HandleJumpPressed(InputAction.CallbackContext context) => onJumpPressed?.Raise();
    private void HandleJumpReleased(InputAction.CallbackContext context) => onJumpReleased?.Raise();
    private void HandleSprintState(InputAction.CallbackContext context) => onSprintStateChanged?.Raise(context.ReadValueAsButton());
    private void HandlePrimaryActionPressed(InputAction.CallbackContext context) => onPrimaryActionPressed?.Raise();
    private void HandlePrimaryActionReleased(InputAction.CallbackContext context) => onPrimaryActionReleased?.Raise();
    private void HandleSecondaryActionPressed(InputAction.CallbackContext context) => onSecondaryActionPressed?.Raise();
    private void HandleSecondaryActionReleased(InputAction.CallbackContext context) => onSecondaryActionReleased?.Raise();
    private void HandleMenuPressed(InputAction.CallbackContext context) => onMenuPressed?.Raise();

    //Minigame map events
    private void HandleMinigamePrimaryActionPressed(InputAction.CallbackContext context) => onDragStart?.Raise(_currentPointerPosition);

    private void HandleMinigamePointerMove(InputAction.CallbackContext context)
    {
        _currentPointerPosition = context.ReadValue<Vector2>();
        onDragPerformed?.Raise(_currentPointerPosition);

    }
    private void HandleMinigamePrimaryActionReleased(InputAction.CallbackContext context) => onDragEnd?.Raise();

    #endregion

    #region Input switching

    public void SwitchToMinigameMode()
    {
        m_InputActions.Player.Disable();
        m_InputActions.Minigame.Enable();
        SetCursorState(false); // Unlock cursor
    }

    public void SwitchToPlayerMode()
    {
        m_InputActions.Minigame.Disable();
        m_InputActions.Player.Enable();
        SetCursorState(true); // Lock cursor
    }

    #endregion
}