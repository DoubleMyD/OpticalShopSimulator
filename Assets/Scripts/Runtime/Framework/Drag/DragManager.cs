using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragManager : MonoBehaviour
{
    [Header("Drag Inputs")]
    [Tooltip("Event to raise when the drag start action is pressed.")]
    [SerializeField] private Vector2Event onDragStart;
    [Tooltip("Event to raise when the drag action is performed.")]
    [SerializeField] private Vector2Event onDragPerformed;
    [Tooltip("Event to raise when the drag end action is released.")]
    [SerializeField] private GameEvent onDragEnd;

    private IDraggable _currentTarget;
    private Vector2 _lastPointerPosition;


    private void OnEnable()
    {
        onDragStart.RegisterListener(HandleDragStart);
        onDragPerformed.RegisterListener(OnDragPerformed);
        onDragEnd.RegisterListener(OnDragEnd);
    }

    private void OnDisable()
    {
        onDragStart.UnregisterListener(HandleDragStart);
        onDragPerformed.UnregisterListener(OnDragPerformed);
        onDragEnd.UnregisterListener(OnDragEnd);
    }

    private void HandleDragStart(Vector2 position)
    {
        // Perform Raycast to find IDraggable
        Ray ray = Camera.main.ScreenPointToRay(position);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.collider.TryGetComponent(out IDraggable draggable))
            {
                OnDragStart(draggable, position);
            }
        }
    }


    // Call this from your Input System's "Started" action
    private void OnDragStart(IDraggable target, Vector2 position)
    {
        _currentTarget = target;
        _lastPointerPosition = position;
        foreach (var h in _currentTarget.Handlers) h.OnDragStart(_currentTarget);
    }

    // Call this from your Input System's "Performed" action
    private void OnDragPerformed(Vector2 currentPosition)
    {
        if (_currentTarget == null) return;
        Vector3 delta = CalculateDelta(_lastPointerPosition, currentPosition);
        foreach (var h in _currentTarget.Handlers) h.OnDrag(_currentTarget, delta);
        _lastPointerPosition = currentPosition;
    }

    private void OnDragEnd()
    {
        if (_currentTarget == null) return;
        foreach (var h in _currentTarget.Handlers) h.OnDragEnd(_currentTarget);
        _currentTarget = null;
    }

    private Vector3 CalculateDelta(Vector2 start, Vector2 current)
    {
        // Implementation of camera-relative math goes here
        return new Vector3(current.x - start.x, current.y - start.y, 0);
    }
}