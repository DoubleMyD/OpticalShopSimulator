using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Queue;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using UnityEngine;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Executes the Customer Finite State Machine and acts as the runtime entrypoint/facade
    /// implementing ICustomerController. Synchronizes transitions with OpticalShop.Domain.Customers.Customer
    /// and notifies DailyRosterScheduler / ShopCapacityTracker.
    /// </summary>
    [RequireComponent(typeof(CustomerNavigator))]
    [RequireComponent(typeof(CustomerPatience))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(CustomerWorkflowController))]
    public class CustomerStateMachine : MonoBehaviour, ICustomerController
    {
        public Guid CustomerId { get; private set; } = Guid.NewGuid();
        public DomainCustomer DomainCustomer =>
            m_domainCustomer ?? GameCompositionRoot.Instance?.CustomerRepository?.GetCustomerById(CustomerId);

        public CustomerNavigator Navigator { get; private set; }
        public CustomerPatience Patience { get; private set; }
        public CustomerVisuals Visuals { get; private set; }
        public NPCDispatchHandler DispatchHandler { get; private set; }
        public CustomerWorkflowController Workflow { get; private set; }

        public StationComponent AssignedStation => Workflow != null ? Workflow.AssignedStation : null;
        public StationComponent ReservedDesk => Workflow != null ? Workflow.ReservedDesk : null;
        public IQueueSlot ActiveQueueSlot => Workflow != null ? Workflow.ActiveQueueSlot : null;

        public bool HasRequest => Workflow != null && Workflow.HasRequest;
        public CustomerRequest Request => Workflow != null ? Workflow.Request : default;
        public bool HasCompletedEyeExam => Workflow != null && Workflow.HasCompletedEyeExam;
        public CustomerLifecycleStage LifecycleStage => Workflow != null ? Workflow.LifecycleStage : CustomerLifecycleStage.Spawned;

        public CustomerState CurrentState => currentState;

        private CustomerState currentState;
        private DomainCustomer m_domainCustomer;
        private bool m_walkoutAudioPlayed;
        private bool m_managerExitNotified;
        private readonly Dictionary<Type, CustomerState> states = new Dictionary<Type, CustomerState>();

        private void Awake()
        {
            Navigator = GetComponent<CustomerNavigator>();
            Patience = GetComponent<CustomerPatience>();
            Visuals = GetComponent<CustomerVisuals>();
            DispatchHandler = GetComponent<NPCDispatchHandler>();
            Workflow = GetComponent<CustomerWorkflowController>();
            if (Workflow == null) Workflow = gameObject.AddComponent<CustomerWorkflowController>();

            Workflow.Initialize(this, Navigator, Patience, Visuals);

            RegisterState(new SpawnState());
            RegisterState(new NavigateToStationState());
            RegisterState(new WaitAtStationState());
            RegisterState(new ExteriorQueueState());
            RegisterState(new StandAsideWaitingState());
            RegisterState(new JoinQueueState());
            RegisterState(new QueueState());
            RegisterState(new SeatedQueueState());
            RegisterState(new QueueAtLobbyChairState());
            RegisterState(new StandingQueueState());
            RegisterState(new QueueAtStationState());
            RegisterState(new SnellenTestMinigameState());
            RegisterState(new RepairWorkbenchMinigameState());
            RegisterState(new WaitMinigameEndState());
            RegisterState(new WaitingForGlassesState());
            RegisterState(new CheckoutCashRegisterState());
            RegisterState(new ExitSatisfiedState());
            RegisterState(new ExitNeutralState());
            RegisterState(new ExitAngryState());
            RegisterState(new ExitWalkoutState());

            if (Patience != null)
            {
                Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
            }
        }

        private void Update()
        {
            currentState?.Update();
        }

        public void BindDomainCustomer(DomainCustomer domainCustomer)
        {
            m_domainCustomer = domainCustomer;
            CustomerId = domainCustomer != null ? domainCustomer.Id : Guid.NewGuid();
            m_walkoutAudioPlayed = false;
            m_managerExitNotified = false;

            if (Patience != null)
            {
                if (domainCustomer != null)
                    Patience.BindDomainCustomer(domainCustomer);
                else
                    Patience.UnbindDomainCustomer();
            }
        }

        public bool TryMarkWalkoutAudioPlayed()
        {
            if (m_walkoutAudioPlayed)
                return false;

            m_walkoutAudioPlayed = true;
            return true;
        }

        public bool TryMarkManagerExitNotified()
        {
            if (m_managerExitNotified)
                return false;

            m_managerExitNotified = true;
            return true;
        }

        #region State Management

        public void TransitionTo<T>() where T : CustomerState
        {
            var type = typeof(T);
            if (!states.TryGetValue(type, out var newState))
            {
                Debug.LogError($"[CustomerStateMachine] TransitionTo<{typeof(T).Name}>: state NOT registered.");
                return;
            }

            var previous = currentState;
            var fromId = MapStateId(previous);
            currentState?.Exit();
            currentState = newState;
            var toId = MapStateId(newState);

            var gcr = GameCompositionRoot.Instance;
            var domainCustomer = DomainCustomer;

            if (domainCustomer != null)
            {
                if (!domainCustomer.IsFinished && toId != domainCustomer.CurrentState && toId != CustomerStateId.Spawned)
                {
                    if (toId == CustomerStateId.ExitWalkout)
                        domainCustomer.TriggerWalkout("Patience depleted");
                    else if (toId == CustomerStateId.ExitNeutral)
                        domainCustomer.ExitOutOfStock("Out of stock");
                    else
                        domainCustomer.TransitionTo(toId);
                }

                if (gcr?.EventBus != null && domainCustomer.DomainEvents.Count > 0)
                {
                    gcr.EventBus.PublishAll(domainCustomer.DomainEvents);
                    domainCustomer.ClearDomainEvents();
                }

                if (toId == CustomerStateId.WaitingForRepair || toId == CustomerStateId.WaitingForGlasses)
                {
                    gcr?.ActiveDailyRoster?.NotifyCustomerStateChanged(domainCustomer);
                }
            }
            else if (previous != newState && fromId != toId)
            {
                gcr?.EventBus?.Publish(new CustomerStateChangedDomainEvent(CustomerId, fromId, toId));
            }

            SyncDomainCapacityTracker(gcr, toId);
            currentState.Enter();
        }

        private void SyncDomainCapacityTracker(GameCompositionRoot gcr, CustomerStateId stateId)
        {
            var tracker = gcr?.CapacityTracker;
            if (tracker == null || CustomerId == Guid.Empty)
                return;

            if (tracker.GetCustomerLocation(CustomerId) == CustomerOccupancyLocation.None)
                return;

            switch (stateId)
            {
                case CustomerStateId.AtFrontDesk:
                case CustomerStateId.AtCheckoutRegister:
                    tracker.TryAcquireResource(CustomerId, ShopResourceType.Counter, stateId);
                    break;
                case CustomerStateId.AtSnellenExam:
                    tracker.TryAcquireResource(CustomerId, ShopResourceType.ExamChair, stateId);
                    break;
                case CustomerStateId.WaitingForGlasses:
                    if (AssignedStation is Stations.LobbyChair.LobbyChairStation)
                        tracker.TryAcquireResource(CustomerId, ShopResourceType.WaitingSeat, stateId);
                    break;
            }
        }

        private CustomerStateId MapStateId(CustomerState state)
        {
            switch (state)
            {
                case SpawnState:
                    return CustomerStateId.Spawned;
                case NavigateToStationState:
                    if (AssignedStation is SnellenTestStation) return CustomerStateId.AtSnellenExam;
                    if (AssignedStation is RepairWorkbenchStation) return CustomerStateId.WaitingForRepair;
                    return DomainCustomer?.CurrentState ?? CustomerStateId.LobbyQueuing;
                case WaitAtStationState:
                    if (AssignedStation is SnellenTestStation) return CustomerStateId.AtSnellenExam;
                    if (AssignedStation is RepairWorkbenchStation) return CustomerStateId.WaitingForRepair;
                    if (AssignedStation is CustomerDeskStation) return CustomerStateId.AtFrontDesk;
                    return CustomerStateId.LobbyQueuing;
                case ExteriorQueueState:
                case StandAsideWaitingState:
                case JoinQueueState:
                case SeatedQueueState:
                case StandingQueueState:
                    return CustomerStateId.LobbyQueuing;
                case SnellenTestMinigameState:
                    return CustomerStateId.AtSnellenExam;
                case RepairWorkbenchMinigameState:
                    return CustomerStateId.WaitingForRepair;
                case WaitingForGlassesState:
                    return CustomerStateId.WaitingForGlasses;
                case CheckoutCashRegisterState:
                    return CustomerStateId.AtCheckoutRegister;
                case ExitSatisfiedState:
                    return CustomerStateId.ExitSatisfied;
                case ExitNeutralState:
                    return CustomerStateId.ExitNeutral;
                case ExitAngryState:
                    return CustomerStateId.ExitAngry;
                case ExitWalkoutState:
                    return CustomerStateId.ExitWalkout;
                default:
                    return CustomerStateId.Spawned;
            }
        }

        private void RegisterState(CustomerState state)
        {
            state.Initialize(this);
            states.Add(state.GetType(), state);
        }

        #endregion

        #region ICustomerController & Workflow Delegation

        public void SetRequest(CustomerRequest request) => Workflow.SetRequest(request);

        public void MarkSnellenTestCompleted()
        {
            if (currentState is WaitMinigameEndState || currentState is SnellenTestMinigameState)
                Workflow.MarkSnellenTestCompleted();
        }

        public void SetAssignedStation(StationComponent station) => Workflow.SetAssignedStation(station);
        public void ReleaseAssignedStation() => Workflow.ReleaseAssignedStation();
        public void ReleaseAllStationReservations() => Workflow.ReleaseAllStationReservations();
        public void ReserveDesk(StationComponent desk) => Workflow.ReserveDesk(desk);
        public void ClearReservedDesk() => Workflow.ClearReservedDesk();
        public void AssignQueueSlot(IQueueSlot slot) => Workflow.AssignQueueSlot(slot);
        public void ReleaseQueueSlot() => Workflow.ReleaseQueueSlot();

        public void DispatchToStation(StationComponent target, bool keepCurrentStation)
            => Workflow.DispatchToStation(target, keepCurrentStation);

        public void DispatchToExamChair(SnellenTestStation examChair, bool keepDeskReserved)
            => Workflow.DispatchToExamChair(examChair, keepDeskReserved);

        public void DispatchToRepairBench(RepairWorkbenchStation bench)
            => Workflow.DispatchToRepairBench(bench);

        public void ReturnToDeskOrFallback(CustomerDeskStation fallbackDesk = null, Transform queuePoint = null)
            => Workflow.ReturnToDeskOrFallback(fallbackDesk, queuePoint);

        public void CompleteStationInteraction(bool success)
            => Workflow.CompleteStationInteraction(success);

        public void RouteRepairCustomerToCheckout()
            => Workflow.RouteRepairCustomerToCheckout();

        public void CompleteRepairFailure()
            => Workflow.CompleteRepairFailure();

        public void AbandonDueToPatience()
            => Workflow.HandlePatienceDepleted();

        public void InitializeForStation(StationComponent station, Transform queuePoint)
        {
            Workflow.SetAssignedStation(station);
        }

        public void Restart(StationComponent station, Transform queuePoint)
        {
            if (currentState != null)
            {
                currentState.Exit();
                currentState = null;
            }

            m_domainCustomer = null;
            CustomerId = Guid.NewGuid();
            m_walkoutAudioPlayed = false;
            m_managerExitNotified = false;
            Patience?.UnbindDomainCustomer();

            Workflow.ResetCustomer();
            Workflow.SetAssignedStation(station);

            Patience?.ResetPatience();

            var animator = GetComponent<Animator>();
            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }

            if (Visuals != null)
            {
                Visuals.SetWalking(false);
            }
        }

        #endregion

        private void HandlePatienceDepleted()
        {
            var gcr = GameCompositionRoot.Instance;
            if (DomainCustomer == null)
            {
                gcr?.EventBus?.Publish(
                    new CustomerPatienceDepletedDomainEvent(CustomerId, MapStateId(currentState)));
            }

            Workflow.HandlePatienceDepleted();
        }

        private void OnDestroy()
        {
            if (Patience != null)
            {
                Patience.OnPatienceDepleted.RemoveListener(HandlePatienceDepleted);
            }
        }
    }
}
