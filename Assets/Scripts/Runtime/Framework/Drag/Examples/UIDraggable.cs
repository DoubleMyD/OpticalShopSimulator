using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIDraggable : IDraggable, IDisposable
{
    private VisualElement _element;
    private readonly List<IDragHandler> _handlers = new();
    public IReadOnlyList<IDragHandler> Handlers => _handlers;

    private readonly Vector2 _basePosition = Vector2.zero;

    public UIDraggable(VisualElement element) => (_element, _basePosition) = (element, new Vector2(element.layout.x, element.layout.y));

    public void ApplyPosition(Vector3 delta)
    {
        if (_element == null) return;
        var offset = new Vector2(_basePosition.x + delta.x, _basePosition.y + delta.y);
        _element.style.left = offset.x;
        _element.style.top = offset.y;
    }

    public void ApplyRotation(Quaternion delta)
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
