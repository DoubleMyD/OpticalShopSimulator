using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using UnityEngine;

/// <summary>
/// Base component for standard pickable objects. Implements IPickableItem interface with default behavior: return same instance on pickup, empty cleanup hook.
/// Inherit from this class for simple items without transformation logic (keys, pens, tools). Override OnPickup/OnDestroy only if custom behavior needed like spawning replacement prefabs or playing audio effects.
/// </summary>
public abstract class PickableObject : MonoBehaviour, IPickableItem
{
    #region Serialized Fields

    [Header("Interaction Settings")]
    [SerializeField] private InteractionTriggerMode _triggerMode = InteractionTriggerMode.OnButtonPress;
    [SerializeField] private int _priority = 0;
    [SerializeField] private string _interactionPromptText = "Pick Up";
    [SerializeField] private bool _canBePickedUp = true;
    [SerializeField] private float _throwForceMultiplier = 1f;
    [SerializeField] private bool _useProximityDetection = false;

    #endregion

    #region IPickableItem / IInteractable Implementation (Exposing fields to interfaces)

    public PickupType PickUpAction => PickupType.Standard;
    public InteractionTriggerMode TriggerMode => _triggerMode;
    public int Priority => _priority;
    public virtual string InteractionPromptText => _interactionPromptText;
    public bool CanBePickedUp => _canBePickedUp;
    public float ThrowForce => _throwForceMultiplier;
    public bool UseProximityDetection => _useProximityDetection;

    #endregion

    #region Private State

    private bool _isHeld = false;

    #endregion

    #region IInteractable Implementation

    public virtual bool CanInteract(GameObject interactor)
    {
        if (_isHeld || !CanBePickedUp) return false;
        if (!gameObject.activeInHierarchy) return false;

        Debug.Log("[PickableObject] CanInteract called by '" + interactor.name + "'");
        return true;
    }

    public virtual void Interact(GameObject interactor)
    {
        Debug.Log($"[PickableObject] '{name}' Interact called by '{interactor.name}'");
        var pickupAddon = interactor.GetComponent<PickupAddon>();
        if (pickupAddon != null)
        {
            Debug.Log($"[PickableObject] Found PickupAddon on '{interactor.name}', calling TryPickUp");
            pickupAddon.TryPickUp(this);
        }
    }

    #endregion

    #region Pickup Lifecycle Hooks

    public virtual GameObject OnPickup(Transform holdPosition)
    {
        _isHeld = true;
        transform.parent = null;
        transform.SetPositionAndRotation(holdPosition.position, holdPosition.rotation);
        return gameObject;
    }

    public virtual void OnDestroy()
    {
        _isHeld = false;
    }

    #endregion

    #region Use Hook — override for "use" behavior without pickup

    /// <summary>
    /// Called when the player triggers a 'use' action on this item while holding it.
    /// Default does nothing. Override in derived classes (e.g., KeyItem) to define what happens when E is pressed while holding.
    /// </summary>
    public virtual bool OnUse(GameObject user) { return false; }

    #endregion
}
