using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Pickup
{
    /// <summary>
    /// Defines contract for objects that can be picked up, carried, and dropped by player.
    /// It inherits from IInteractable so it can be picked up via the core interaction system.
    /// </summary>
    public interface IPickableItem : IInteractable
    {
        /// <summary>
        /// Whether this item can currently be picked up.
        /// </summary>
        bool CanBePickedUp { get; }

        /// <summary>
        /// The GameObject this pickable item is attached to.
        /// </summary>
        UnityEngine.GameObject gameObject { get; }

        /// <summary>
        /// Offset from hold position.
        /// </summary>
        Vector3 HoldPositionOffset { get; }

        /// <summary>
        /// Offset from hold rotation.
        /// </summary>
        Quaternion HoldRotationOffset { get; }

        /// <summary>
        /// Type of pickup behavior: standard carry or transformative (e.g., paper crumples).
        /// </summary>
        PickupType PickUpAction { get; }

        /// <summary>
        /// Called when item is picked up. For transformative items, can instantiate new prefab.
        /// Returns GameObject to hold — typically same instance or replacement for transformative pickups.
        /// </summary>
        /// <param name="holdPosition">Transform anchor point attached to player where object will visually follow</param>
        /// <returns>The actual GameObject that should be held after pickup (may differ from this.transform.gameObject)</returns>
        GameObject OnPickup(Transform holdPosition);

        /// <summary>
        /// Called when item is dropped or consumed/destroyed. Cleanup hook for spawned items.
        /// </summary>
        void OnDestroy();

        /// <summary>
        /// Called when the player triggers a 'use' action while holding this item (e.g., using a key on a door).
        /// Returns true if the use was handled and the item should NOT be dropped automatically.
        /// Default returns false (auto-drop after use). Override for custom behavior.
        /// </summary>
        bool OnUse(GameObject user);

        /// <summary>
        /// Force multiplier applied to the throw when this object is dropped.
        /// Thrown force = mainTransform.forward * ThrowForce * mass — heavier objects launch with proportional power.
        /// Default 1.0f. Override for items that should throw harder or softer (e.g., paper plane = 8f).
        /// </summary>
        float ThrowForce { get; }
    }

    public enum PickupType
    {
        Standard,      // Normal pickup/drop with physics toggle
        Transformative // Spawns replacement prefab on pickup (e.g., flat paper → crumpled ball)
    }
}
