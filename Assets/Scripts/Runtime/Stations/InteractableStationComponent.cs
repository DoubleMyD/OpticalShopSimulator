using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Base class for stations that the player can interact with directly.
    /// Implements IInteractable via template methods.
    /// </summary>
    public abstract class InteractableStationComponent : StationComponent, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Interact";
        [SerializeField] protected bool useProximityDetection = false;

        #region Template Hooks for Subclasses

        /// <summary>
        /// Override to dictate if the station is focusable by raycast/proximity.
        /// Ideal for phase-gating (e.g. station disabled during Morning phase).
        /// </summary>
        protected virtual bool OnCanBeFocused(GameObject interactor) => true;

        /// <summary>
        /// Override to dictate if the interaction can actually execute right now.
        /// </summary>
        protected virtual bool OnCanInteract(GameObject interactor) => true;

        /// <summary>
        /// Override to add feedback when the player tries to interact while OnCanInteract returns false.
        /// </summary>
        protected virtual void OnInteractionFailed(GameObject interactor) { }

        /// <summary>
        /// Override with station-specific interaction logic.
        /// </summary>
        protected abstract void OnInteract(GameObject interactor);

        #endregion

        #region IInteractable Implementation

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public virtual string InteractionPromptText => promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanBeFocused(GameObject interactor)
        {
            if (!this.enabled || !gameObject.activeInHierarchy) return false;
            return OnCanBeFocused(interactor);
        }

        public bool CanInteract(GameObject interactor)
        {
            return OnCanInteract(interactor);
        }

        public void InteractionFailed(GameObject interactor)
        {
            OnInteractionFailed(interactor);
        }

        public void Interact(GameObject interactor)
        {
            OnInteract(interactor);
        }

        #endregion
    }
}
