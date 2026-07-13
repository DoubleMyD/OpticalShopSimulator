using UnityEngine;

[System.Serializable]
public class DragHandlerWrapper
{
    // By using Object, we can assign ANY Component or GameObject
    // We then validate it at runtime or in the editor
    [SerializeField] private UnityEngine.Object _target;

    public IDragHandler Handler => _target as IDragHandler;

    // Optional: Validation to ensure you only drop objects with the interface
    public bool IsValid => Handler != null;
}