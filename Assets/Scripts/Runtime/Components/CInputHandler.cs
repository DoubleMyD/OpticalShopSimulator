using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public class CInputHandler : MonoBehaviour, GameplayInputSystem_Actions.IPlayerActions,
    GameplayInputSystem_Actions.IMinigameActions, GameplayInputSystem_Actions.IUIActions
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
    [Tooltip("Raised when the scroll wheel input is performed.")]
    [SerializeField] private Vector2Event onMinigameScrollWheelInput;
    [SerializeField] private GameEvent onMinigameSecondaryActionPressed;
    [SerializeField] private GameEvent onMinigameSecondaryActionReleased;
    [SerializeField] private GameEvent onMinigameCancelPressed;

    private Vector2 _currentPointerPosition;

    [Header("Core Game Events")]
    [Tooltip("Raised when the player wants to switch to the player input map.")]
    [SerializeField] private GameEvent onSwitchToPlayerInputMap;
    [Tooltip("Raised when the player provides movement input.")]
    [SerializeField] private Vector2Event onMoveInput;
    [Tooltip("Raised when the player provides look/camera input.")]
    [SerializeField] private Vector2Event onLookInput;
    [Tooltip("Raised when the scroll wheel input is performed.")]
    [SerializeField] private Vector2Event onPlayerScrollWheelInput;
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
    [Tooltip("Raised when the drop button is pressed.")]
    [SerializeField] private GameEvent onDropPressed;
    [Tooltip("Raised when the menu button is pressed.")]
    [SerializeField] private GameEvent onMenuPressed;

    [Header("UI Events")]
    [Tooltip("Raised when the player wants to switch to the UI input map.")]
    [SerializeField] private GameEvent onSwitchToUIInputMap;


    private GameplayInputSystem_Actions m_InputActions;

    #endregion

    [Header("Mouse Cursor Settings")]
    public bool cursorLocked = true;
    public bool cursorInputForLook = true;

    public enum InputState { Player, UI, Minigame }
    private InputState _currentState = InputState.Player;
    public InputState CurrentState => _currentState;

    #region Unity Lifecycle

    private void Awake()
    {
        // Initialize the auto-generated Input Action class
        m_InputActions = new GameplayInputSystem_Actions();

        // Register all maps using the interfaces
        m_InputActions.Player.SetCallbacks(this);
        m_InputActions.Minigame.SetCallbacks(this);
        m_InputActions.UI.SetCallbacks(this);
    }

    private void OnEnable()
    {
        SwitchInputState(InputState.Player);

        onSwitchToMinigameInputMap.RegisterListener(SwitchToMinigameInputMap);
        onSwitchToPlayerInputMap.RegisterListener(SwitchToPlayerInputMap);
        onSwitchToUIInputMap.RegisterListener(SwitchToUIInputMap);
    }

    private void OnDisable()
    {
        m_InputActions?.Disable();

        onSwitchToMinigameInputMap.UnregisterListener(SwitchToMinigameInputMap);
        onSwitchToPlayerInputMap.UnregisterListener(SwitchToPlayerInputMap);
        onSwitchToUIInputMap.UnregisterListener(SwitchToUIInputMap);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetCursorLocked(cursorLocked);
    }

    #endregion

    private void SetCursorLocked(bool newState)
    {
        Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !newState;
        cursorLocked = newState;
    }

    #region Input switching

    public void SwitchToMinigameInputMap() => SwitchInputState(InputState.Minigame);
    public void SwitchToPlayerInputMap() => SwitchInputState(InputState.Player);
    public void SwitchToUIInputMap() => SwitchInputState(InputState.UI);

    public void SwitchInputState(InputState newState)
    {
        _currentState = newState;
        if (m_InputActions != null)
        {
            m_InputActions.Disable();
        }

        switch (newState)
        {
            case InputState.Player:
                m_InputActions?.Player.Enable();
                m_InputActions?.UI.Enable();
                SetCursorLocked(true);
                break;
            case InputState.UI:
                m_InputActions?.UI.Enable();
                SetCursorLocked(false);
                break;
            case InputState.Minigame:
                m_InputActions?.Minigame.Enable();
                m_InputActions?.UI.Enable();
                SetCursorLocked(false);
                break;
        }
    }

    #endregion

    #region IPlayerActions Implementation

    public void OnMove(InputAction.CallbackContext context)
    {
        onMoveInput?.Raise(context.ReadValue<Vector2>());
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        if (cursorInputForLook)
            onLookInput?.Raise(context.ReadValue<Vector2>());
    }

    public void OnPlayerScrollWheel(InputAction.CallbackContext context)
    {
        onPlayerScrollWheelInput?.Raise(context.ReadValue<Vector2>());
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.started) onJumpPressed?.Raise();
        else if (context.canceled) onJumpReleased?.Raise();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        if (context.started || context.canceled)
            onSprintStateChanged?.Raise(context.ReadValueAsButton());
    }

    public void OnPrimaryAction(InputAction.CallbackContext context)
    {
        if (context.started) onPrimaryActionPressed?.Raise();
        else if (context.canceled) onPrimaryActionReleased?.Raise();
    }

    public void OnSecondaryAction(InputAction.CallbackContext context)
    {
        if (context.started) onSecondaryActionPressed?.Raise();
        else if (context.canceled) onSecondaryActionReleased?.Raise();
    }

    public void OnDrop(InputAction.CallbackContext context)
    {
        if (context.performed) onDropPressed?.Raise();
    }

    public void OnMenu(InputAction.CallbackContext context)
    {
        if (context.performed) onMenuPressed?.Raise();
    }

    // --- Unused IPlayerActions Methods (Required by Interface) ---
    public void OnPrevious(InputAction.CallbackContext context) { }
    public void OnNext(InputAction.CallbackContext context) { }
    public void OnReload(InputAction.CallbackContext context) { }
    public void OnTransform1(InputAction.CallbackContext context) { }

    #endregion

    #region IMinigameActions Implementation

    // Explicitly implementing IMinigameActions.OnPrimaryAction 
    // to avoid collision with IPlayerActions.OnPrimaryAction
    void GameplayInputSystem_Actions.IMinigameActions.OnPrimaryAction(InputAction.CallbackContext context)
    {
        if (context.started) onDragStart?.Raise(_currentPointerPosition);
        else if (context.canceled) onDragEnd?.Raise();
    }

    // Explicitly implementing IMinigameActions.OnPoint
    // to avoid collision with IUIActions.OnPoint
    void GameplayInputSystem_Actions.IMinigameActions.OnPoint(InputAction.CallbackContext context)
    {
        _currentPointerPosition = context.ReadValue<Vector2>();
        onDragPerformed?.Raise(_currentPointerPosition);
    }

    void GameplayInputSystem_Actions.IMinigameActions.OnSecondaryAction(InputAction.CallbackContext context)
    {
        if (context.started) onMinigameSecondaryActionPressed?.Raise();
        else if (context.canceled) onMinigameSecondaryActionReleased?.Raise();
    }

    void GameplayInputSystem_Actions.IMinigameActions.OnMinigameScrollWheel(InputAction.CallbackContext context)
    {
        onMinigameScrollWheelInput?.Raise(context.ReadValue<Vector2>());
    }

    void GameplayInputSystem_Actions.IMinigameActions.OnCancel(InputAction.CallbackContext context)
    {
        if (context.performed) onMinigameCancelPressed?.Raise();
    }

    #endregion

    #region IUIActions Implementation

    // --- Unused IUIActions Methods (Required by Interface) ---
    public void OnNavigate(InputAction.CallbackContext context) { }
    public void OnSubmit(InputAction.CallbackContext context) { }
    public void OnCancel(InputAction.CallbackContext context) { }
    public void OnPoint(InputAction.CallbackContext context) { }
    public void OnClick(InputAction.CallbackContext context) { }
    public void OnRightClick(InputAction.CallbackContext context) { }
    public void OnMiddleClick(InputAction.CallbackContext context) { }
    public void OnScrollWheel(InputAction.CallbackContext context) { }
    public void OnTrackedDevicePosition(InputAction.CallbackContext context) { }
    public void OnTrackedDeviceOrientation(InputAction.CallbackContext context) { }

    #endregion

    #region Editor Methods

    [ContextMenu("Set Cursor Locked")]
    void SetCursorLockedEditor()
    {
        SetCursorLocked(cursorLocked);
    }

    #endregion
}