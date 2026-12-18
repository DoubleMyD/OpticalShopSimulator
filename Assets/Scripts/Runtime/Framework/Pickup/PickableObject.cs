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
    [SerializeField] private string _interactionPromptText = "[F] Pick Up";
    [SerializeField] private bool _canBePickedUp = true;
    [SerializeField] private float _throwForceMultiplier = 1f;
    [SerializeField] private bool _useProximityDetection = false;
    [SerializeField] private Vector3 holdPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 holdRotationOffset = Vector3.zero;

    #endregion

    #region IPickableItem / IInteractable Implementation (Exposing fields to interfaces)

    public PickupType PickUpAction => PickupType.Standard;
    public InteractionTriggerMode TriggerMode => _triggerMode;
    public int Priority => _priority;
    public virtual string InteractionPromptText => _interactionPromptText;
    public bool CanBePickedUp => _canBePickedUp;
    public float ThrowForce => _throwForceMultiplier;
    public bool UseProximityDetection => _useProximityDetection;
    public Vector3 HoldPositionOffset => holdPositionOffset;
    public Quaternion HoldRotationOffset => Quaternion.Euler(holdRotationOffset);

    #endregion

    #region Private State

    private bool _isHeld = false;

    #endregion

    #region IInteractable Implementation

    public virtual bool CanBeFocused(GameObject interactor)
    {
        // If it is already held or deactivated in the scene, make it invisible to the UI.
        if (_isHeld || !gameObject.activeInHierarchy) return false;

        return true;
    }

    public virtual bool CanInteract(GameObject interactor)
    {
        if (!CanBePickedUp) return false;

        Debug.Log("[PickableObject] CanInteract called by '" + interactor.name + "'");
        return true;
    }

    public virtual void Interact(GameObject interactor)
    {
        //Debug.Log($"[PickableObject] '{name}' Interact called by '{interactor.name}'");
        var pickupAddon = interactor.GetComponent<PickupAddon>();
        if (pickupAddon != null)
        {
            //Debug.Log($"[PickableObject] Found PickupAddon on '{interactor.name}', calling TryPickUp");
            pickupAddon.TryPickUp(this);
        }
    }

    public virtual void InteractionFailed(GameObject interactor)
    {
        Debug.Log($"[PickableObject] '{name}' Interaction failed (CanBePickedUp is false).");
        // Because this is virtual, any specific keys, tools, or heavy objects 
        // that inherit from PickableObject can override this to play custom sounds.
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
