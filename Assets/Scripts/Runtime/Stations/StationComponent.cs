using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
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
        protected GameObject m_currentCustomer;

        public virtual bool IsOccupiedBy(GameObject customer)
        {
            return m_currentCustomer == customer;
        }

        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Interact";
        [SerializeField] protected bool useProximityDetection = false;

        #region Unity lifecycle

        private void Start()
        {
            StationRegistry.Instance?.Register(this);
            Debug.Log("[StationComponent] Station registered: " + gameObject.name);
        }



        private void OnDestroy()
        {
            StationRegistry.Instance?.Unregister(this);
        }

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
            // Clear any active customer request on bowl components
            foreach (var bowl in GetComponentsInChildren<Blocks.Gameplay.Stations.CustomerDesk.BowlComponent>())
            {
                bowl.ClearRequest();
            }
        }

        public virtual Transform GetApproachPoint() => transform;
        public virtual StationPose WaitPose => StationPose.Standing;
        public virtual Transform GetWaitMinigamePoint() => transform;
        public virtual StationPose WaitMinigamePose => StationPose.Sitting;
        public virtual void NotifyCustomerArrived(GameObject customer) { }

        public virtual void HandleCustomerRequest(CustomerRequest request) { }

        public event System.Action<bool> OnInteractionFinished;
        /// <summary>Fired when a minigame/session begins (distinct from completion). Used to transition NPC FSM between states.</summary>
        public event System.Action OnMinigameStarted;
        /// <summary>Subclasses invoke this to fire OnMinigameStarted (derived classes cannot directly invoke base events).</summary>
        protected void FireMinigameStarted() => OnMinigameStarted?.Invoke();

        public void CompleteInteraction(bool success)
        {
            OnInteractionFinished?.Invoke(success);
        }

        #endregion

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
