using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIDraggable : IDraggable
{
    private VisualElement _element;
    public List<IDragHandler> Handlers { get; } = new List<IDragHandler>();

    public UIDraggable(VisualElement element) => _element = element;

    public void ApplyPosition(Vector3 delta)
    {
        _element.style.left = _element.layout.x + delta.x;
        _element.style.top = _element.layout.y + delta.y;
    }

    public void ApplyRotation(Quaternion delta) { /* UI rotation logic */ }
}