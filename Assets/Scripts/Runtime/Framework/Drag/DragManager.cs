using System.Collections.Generic;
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

    [Header("Configuration")]
    [Tooltip("Minimum pointer delta (in pixels) before OnDrag fires. Suppresses touch/ joystick jitter.")]
    [SerializeField] private float minDeltaThreshold = 0.5f;
    [Tooltip("Layers that can be dragged by raycast.")]
    [SerializeField] private LayerMask dragLayers = -1; // all layers

    private IDraggable _currentTarget;
    private Camera _mainCamera;
    private Vector2 _lastPointerPosition;
    private float _dragDepth;
    private float _lastDeltaThresholdSqr;

    private void Awake()
    {
        _lastDeltaThresholdSqr = minDeltaThreshold * minDeltaThreshold;
    }

    private void OnEnable()
    {
        _mainCamera = Camera.main;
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
        if (_mainCamera == null)
        {
            return;
        }

        Ray ray = _mainCamera.ScreenPointToRay(position);

        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, dragLayers);
        if (hits.Length > 0)
        {
            // Sort hits by distance from camera (closest first)
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            // Iterate through hits to find the first valid IDraggable (ignores obstructing chair/NPC if they aren't draggable)
            foreach (var hit in hits)
            {
                IDraggable draggable = hit.collider.GetComponent<IDraggable>();
                if (draggable != null)
                {
                    StartDrag(draggable, position, hit.distance);
                    return;
                }
            }
        }
    }

    private void StartDrag(IDraggable target, Vector2 position, float depth)
    {
        if (target == null)
        {
            Debug.LogWarning("[DragManager] Hit object does not implement IDraggable. ");
            return;
        }

        if (target.Handlers == null || target.Handlers.Count == 0)
        {
            Debug.LogWarning($"[DragManager] Draggable {target} has 0 handlers.");
            return;
        }

        _currentTarget = target;
        _lastPointerPosition = position;
        _dragDepth = depth;

        foreach (var h in _currentTarget.Handlers)
            h.OnDragStart(_currentTarget);
    }

    private void OnDragPerformed(Vector2 currentPosition)
    {
        if (_currentTarget == null || _currentTarget.Handlers == null) return;

        Vector3 delta = CalculateDelta(_lastPointerPosition, currentPosition, _dragDepth);
        if (delta.sqrMagnitude < _lastDeltaThresholdSqr) return;

        var handlers = _currentTarget.Handlers;
        for (int i = 0; i < handlers.Count; i++)
        {
            if (!handlers[i].OnDrag(_currentTarget, delta))
            {
                break; // handler cancelled drag
            }
        }

        _lastPointerPosition = currentPosition;
    }

    private void OnDragEnd()
    {
        if (_currentTarget == null || _currentTarget.Handlers == null) return;

        var handlers = _currentTarget.Handlers;
        for (int i = 0; i < handlers.Count; i++)
            handlers[i].OnDragEnd(_currentTarget);

        _currentTarget = null;
    }

    private Vector3 CalculateDelta(Vector2 start, Vector2 current, float depth)
    {
        if (_mainCamera == null) return Vector3.zero;

        var screenDelta = new Vector2(current.x - start.x, current.y - start.y);
        var baseDelta = InteractionUtils.ProjectToCameraSpace(screenDelta, _mainCamera);
        // Scale by depth for perspective-correct dragging (pixels at far distance = larger world displacement).
        return baseDelta * depth;
    }
}
