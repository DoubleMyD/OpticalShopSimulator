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
    public abstract class StationComponent : MonoBehaviour
    {
        [SerializeField] protected StationType _type;
        public StationType Type => _type;

        protected GameObject m_currentCustomer;
        public GameObject CurrentCustomer => m_currentCustomer;

        public virtual bool IsOccupiedBy(GameObject customer)
        {
            return m_currentCustomer == customer;
        }


        #region Unity lifecycle

        private void Start()
        {
            StationRegistry.Instance?.Register(this);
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
            m_currentCustomer = null;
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

    }
}
