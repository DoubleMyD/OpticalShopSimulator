using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Abstract base class for all station prefabs. Implements IInteractable contract via template
    /// methods so derived classes only override OnCanInteract() and OnInteract().
    ///
    /// Interface mapping (IInteractable -> template method):
    ///   CanInteract()       -> calls OnCanInteract(interactor)
    ///   Interact()          -> calls OnInteract(interactor)
    ///   TriggerMode         -> exposed via serialized field
    ///   Priority            -> exposed via serialized field
    ///   InteractionPromptText -> exposed via serialized field
    ///   UseProximityDetection -> exposed via serialized field
    ///
    /// Derived classes MUST override OnCanInteract and OnInteract to define station behavior.
    /// The class automatically implements IInteractable through inheritance - no extra code needed.
    /// Auto-registers to StationRegistry on awake.
    /// </summary>
    public abstract class StationComponent : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Interact";
        [SerializeField] protected bool useProximityDetection = false;

        /// <summary>
        /// Override to add phase-specific gating (e.g. only allowed in Open Phase).
        /// Base class checks IsActive before calling this method.
        /// </summary>
        protected virtual bool OnCanInteract(GameObject interactor) => true;

        /// <summary>
        /// Override with station-specific interaction logic (open UI, trigger minigame, etc.).
        /// </summary>
        protected abstract void OnInteract(GameObject interactor);

        #region Unity lifecycle

        private void Awake()
        {
            StationRegistry.Instance?.Register(this);
        }

        private void OnDestroy()
        {
            StationRegistry.Instance?.Unregister(this);
        }

        #endregion

        #region IInteractable



        #endregion

        #region Customer API


        public bool IsReserved { get; protected set; }

        public virtual bool TryReserve()
        {
            if (IsReserved) return false;
            IsReserved = true;
            return true;
        }

        public virtual void ReleaseStation()
        {
            IsReserved = false;
        }

        public virtual Transform GetApproachPoint() => transform;
        public virtual StationPose WaitPose => StationPose.Standing;
        public virtual Transform GetWaitMinigamePoint() => transform;
        public virtual StationPose WaitMinigamePose => StationPose.Sitting;
        public virtual void NotifyCustomerArrived(GameObject customer) { }

        public event System.Action<bool> OnInteractionFinished;
        /// <summary>Fired when a minigame/session begins (distinct from completion). Used to transition NPC FSM between states.</summary>
        public event System.Action OnMinigameStarted;
        /// <summary>Subclasses invoke this to fire OnMinigameStarted (derived classes cannot directly invoke base events).</summary>
        protected void FireMinigameStarted() => OnMinigameStarted?.Invoke();

        protected void CompleteInteraction(bool success)
        {
            OnInteractionFinished?.Invoke(success);
        }

        #endregion

        #region IInteractable Implementation

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanInteract(GameObject interactor)
        {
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
