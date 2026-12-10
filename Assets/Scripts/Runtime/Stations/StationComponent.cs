using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using OpticalShop.Adapters.Composition;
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
    /// Auto-registers to the clean StationQueryService on awake.
    /// </summary>
    public enum StationLifecycleState
    {
        Available = 0,
        Reserved = 1,
        Occupied = 2,
        InService = 3,
        Completed = 4
    }

    public readonly struct StationLifecycleEventArgs
    {
        public readonly StationLifecycleState PreviousState;
        public readonly StationLifecycleState NewState;
        public readonly GameObject Customer;
        public readonly bool Success;

        public StationLifecycleEventArgs(StationLifecycleState previousState, StationLifecycleState newState, GameObject customer, bool success = false)
        {
            PreviousState = previousState;
            NewState = newState;
            Customer = customer;
            Success = success;
        }
    }

    /// <summary>
    /// Abstract base class for all station prefabs. Implements IInteractable contract via template
    /// methods so derived classes only override OnCanInteract() and OnInteract().
    ///
    /// Manages the station lifecycle state machine (Available -> Reserved -> Occupied -> InService -> Completed)
    /// and dispatches both unified OnLifecycleChanged events and backwards-compatible legacy events.
    /// Auto-registers to the clean StationQueryService on awake/start.
    /// </summary>
    public abstract class StationComponent : MonoBehaviour
    {
        [SerializeField] protected StationType _type;
        public StationType Type => _type;

        protected GameObject m_currentCustomer;
        public GameObject CurrentCustomer => m_currentCustomer;

        protected CustomerStateMachine m_currentCustomerFSM;
        public CustomerStateMachine CurrentCustomerStateMachine => m_currentCustomerFSM;

        public bool HasCustomer => m_currentCustomer != null;
        public bool HasActiveRequest => m_currentCustomerFSM != null && m_currentCustomerFSM.HasRequest;
        public CustomerRequest ActiveRequest => HasActiveRequest ? m_currentCustomerFSM.Request : default;

        public StationLifecycleState LifecycleState { get; protected set; } = StationLifecycleState.Available;
        public event System.Action<StationLifecycleEventArgs> OnLifecycleChanged;

        public virtual bool IsOccupiedBy(GameObject customer)
        {
            return customer != null && m_currentCustomer == customer;
        }

        #region Unity lifecycle

        private void Start()
        {
            (GameCompositionRoot.Instance?.StationQuery as StationQueryService)?.Register(this);
        }

        private void OnDestroy()
        {
            (GameCompositionRoot.Instance?.StationQuery as StationQueryService)?.Unregister(this);
        }

        #endregion

        #region Customer API

        public bool IsReserved
        {
            get => LifecycleState != StationLifecycleState.Available;
            protected set
            {
                if (value)
                {
                    if (LifecycleState == StationLifecycleState.Available)
                    {
                        SetLifecycleState(StationLifecycleState.Reserved, m_currentCustomer);
                    }
                }
                else
                {
                    if (LifecycleState != StationLifecycleState.Available)
                    {
                        SetLifecycleState(StationLifecycleState.Available, null);
                    }
                }
            }
        }

        public virtual bool TryReserve()
        {
            return TryReserve(null);
        }

        public virtual bool TryReserve(GameObject customer)
        {
            if (LifecycleState != StationLifecycleState.Available) return false;
            SetLifecycleState(StationLifecycleState.Reserved, customer);
            return true;
        }

        public virtual void ReleaseStation()
        {
            SetLifecycleState(StationLifecycleState.Available, null);
        }

        public virtual void NotifyCustomerArrived(GameObject customer)
        {
            SetLifecycleState(StationLifecycleState.Occupied, customer);
        }

        public virtual void HandleCustomerRequest(CustomerRequest request) { }

        public virtual Transform GetApproachPoint() => transform;
        public virtual StationPose WaitPose => StationPose.Standing;
        public virtual Transform GetWaitMinigamePoint() => transform;
        public virtual StationPose WaitMinigamePose => StationPose.Sitting;

        public event System.Action<bool> OnInteractionFinished;
        /// <summary>Fired when a minigame/session begins (distinct from completion). Used to transition NPC FSM between states.</summary>
        public event System.Action OnMinigameStarted;
        /// <summary>Subclasses invoke this to fire OnMinigameStarted (derived classes cannot directly invoke base events).</summary>
        protected void FireMinigameStarted()
        {
            SetLifecycleState(StationLifecycleState.InService, m_currentCustomer);
            OnMinigameStarted?.Invoke();
        }

        public void CompleteInteraction(bool success)
        {
            SetLifecycleState(StationLifecycleState.Completed, m_currentCustomer, success);
            OnInteractionFinished?.Invoke(success);
        }

        protected void SetLifecycleState(StationLifecycleState newState, GameObject customer, bool success = false)
        {
            if (LifecycleState == newState && m_currentCustomer == customer) return;

            var previousState = LifecycleState;
            LifecycleState = newState;
            m_currentCustomer = customer;
            m_currentCustomerFSM = customer != null ? customer.GetComponent<CustomerStateMachine>() : null;

            OnLifecycleChanged?.Invoke(new StationLifecycleEventArgs(previousState, newState, customer, success));
        }

        #endregion

    }
}
