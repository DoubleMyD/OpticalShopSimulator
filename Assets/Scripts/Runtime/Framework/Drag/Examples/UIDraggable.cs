using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIDraggable : IDraggable, IDisposable
{
    private VisualElement _element;
    private readonly List<IDragHandler> _handlers = new();
    public IReadOnlyList<IDragHandler> Handlers => _handlers;

    /// <summary>Base position captured after first layout pass. Used as the origin for all drag offsets.</summary>
    private Vector2? _basePosition;

    public UIDraggable(VisualElement element) => _element = element;

    /// <summary>
    /// Adds a handler to this draggable. Call before starting to drag.
    /// </summary>
    public void AddHandler(IDragHandler handler) => _handlers.Add(handler);

    /// <summary>
    /// Removes a previously added handler.
    /// </summary>
    public void RemoveHandler(IDragHandler handler) => _handlers.Remove(handler);

    private Vector2 EnsureBasePosition()
    {
        if (_basePosition == null)
            _basePosition = new Vector2(_element.layout.x, _element.layout.y);
        return _basePosition.Value;
    }

    public void ApplyDragPosition(Vector3 delta)
    {
        if (_element == null) return;

        var origin = EnsureBasePosition();
        _element.style.left = origin.x + delta.x;
        _element.style.top = origin.y + delta.y;
    }

    public void ApplyDragRotation(Quaternion delta)
    {
        if (_element == null) return;
        var angles = delta.eulerAngles;
        _element.style.rotate = new Rotate(Angle.Degrees(angles.z));
    }

    public void Dispose()
    {
        _handlers.Clear();
        _element = null;
    }
}
