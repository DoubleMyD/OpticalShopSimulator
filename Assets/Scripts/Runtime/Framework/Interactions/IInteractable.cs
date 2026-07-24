using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Defines the contract for any object that can be interacted with by a CoreInteractor.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// Gets the method by which this interaction is triggered.
        /// </summary>
        InteractionTriggerMode TriggerMode { get; }

        /// <summary>
        /// Gets the priority of this interactable. When multiple interactables are detected,
        /// the one with the highest priority value is chosen as the focus.
        /// </summary>
        int Priority { get; }

        /// <summary>
        /// Gets the text to display on the UI prompt.
        /// Should return string.Empty for automatically triggered interactions.
        /// </summary>
        string InteractionPromptText { get; }

        /// <summary>
        /// Whether this interactable can be discovered via proximity sphere detection.
        /// False means the object requires raycast (line-of-sight) to be focused on.
        /// Default is true for backward compatibility.
        /// </summary>
        bool UseProximityDetection { get; }

        /// <summary>
        /// Determines if the object should even be detected by the raycast/proximity checks.
        /// Return false to make the object completely "invisible" to the interaction system.
        /// </summary>
        bool CanBeFocused(GameObject interactor);

        /// <summary>
        /// Determines if the interaction logic can successfully execute right now.
        /// If this returns false while the object is focused, TryInteract will call OnInteractionFailed.
        /// </summary>
        bool CanInteract(GameObject interactor);

        /// <summary>
        /// Executes the primary interaction logic.
        /// </summary>
        void Interact(GameObject interactor);

        /// <summary>
        /// Executes when the player attempts to interact, but CanInteract returns false.
        /// Ideal for "door locked" sounds or warning messages.
        /// </summary>
        void InteractionFailed(GameObject interactor);
    }
}

public enum InteractionTriggerMode
{
    OnButtonPress, // Triggered by player input.
    OnFocusEnter, // Triggered automatically when the object gains focus.
    OnCharacterControllerHit, // Triggered automatically when a CharacterController collides with it.
    OnTriggerEnter, // Triggered by a standard physics trigger collision.
    OnRigidbodyCollision // Triggered by a standard physics collision.
}
