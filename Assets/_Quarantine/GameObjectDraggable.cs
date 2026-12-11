using System.Collections.Generic;
using UnityEngine;

public class GameObjectDraggable : MonoBehaviour, IDraggable
{
    [Header("Configuration")]
    [Tooltip("Drag handlers to attach to this object. Add components that implement IDragHandler (e.g., RotateHandler).")]
    [SerializeField] private List<IDragHandler> _handlerComponents;

    private readonly List<IDragHandler> _cachedHandlers = new();

    public IReadOnlyList<IDragHandler> Handlers => _cachedHandlers;

    private void Awake()
    {
        if (_handlerComponents != null)
            _cachedHandlers.AddRange(_handlerComponents);
    }

    public void ApplyDragPosition(Vector3 delta) => transform.position += delta;
    public void ApplyDragRotation(Quaternion delta) => transform.rotation *= delta;
}
