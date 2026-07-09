using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Abstract base class for all station prefabs. Implements IInteractable contract and provides
    /// template methods so derived classes only need to implement OnCanInteract() and OnInteract().
    /// Auto-registers to StationRegistry on awake.
    /// </summary>
    public abstract class StationComponent : MonoBehaviour, IInteractable
    {
        private void Awake()
        {
            StationRegistry.Instance?.Register(this);
        }

        private void OnDestroy()
        {
            StationRegistry.Instance?.Unregister(this);
        }

        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Interact";
        [SerializeField] protected bool useProximityDetection = false;

        /// <summary>
        /// Override to add phase-specific gating (e.g. only allowed in Open Phase).
        /// Base class already checks IsActive and CurrentPhase == Morning for Morning-only stations.
        /// </summary>
        protected virtual bool OnCanInteract(GameObject interactor) => true;

        /// <summary>
        /// Override with station-specific interaction logic (open UI, trigger minigame, etc.).
        /// </summary>
        protected abstract void OnInteract(GameObject interactor);

        #region IInteractable Implementation

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanInteract(GameObject interactor)
        {
            Debug.Log("[StationComponent] CanInteract");
            if (!this.enabled || !gameObject.activeInHierarchy) return false;
            return OnCanInteract(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            OnInteract(interactor);
        }

        #endregion
    }
}
