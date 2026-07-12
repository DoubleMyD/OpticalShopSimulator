using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameObjectDraggable : MonoBehaviour, IDraggable
{
    [Header("Configuration")]
    [Tooltip("Drag handlers to attach to this object. Use IPositionHandler, IRotationHandler, etc.")]
    [SerializeField] private List<MonoBehaviour> _handlerComponents; // Drag handlers in inspector
    public List<IDragHandler> Handlers => _handlerComponents.Cast<IDragHandler>().ToList();

    public void ApplyPosition(Vector3 delta) => transform.position += delta;
    public void ApplyRotation(Quaternion delta) => transform.rotation *= delta;
}