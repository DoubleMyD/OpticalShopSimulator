using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Queue;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Customers;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Executes the Customer Finite State Machine and acts as the runtime entrypoint/facade
    /// implementing ICustomerController. Business logic and station dispatch workflows
    /// are delegated to CustomerWorkflowController according to Clean Architecture principles.
    /// </summary>
    [RequireComponent(typeof(CustomerNavigator))]
    [RequireComponent(typeof(CustomerPatience))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(CustomerWorkflowController))]
    public class CustomerStateMachine : MonoBehaviour, ICustomerController
    {
        // 14: per-instance identity for clean-side domain events (stable across pooling restarts).
        public Guid CustomerId { get; } = Guid.NewGuid();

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

            // Register all states
            RegisterState(new SpawnState());
            RegisterState(new NavigateToStationState());
            RegisterState(new WaitAtStationState());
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

            if (Patience != null)
            {
                Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
            }
        }

        private void Update()
        {
            currentState?.Update();
        }

        #region State Management

        public void TransitionTo<T>() where T : CustomerState
        {
            var type = typeof(T);
            if (states.TryGetValue(type, out var newState))
            {
                var previous = currentState;
                var fromId = MapStateId(previous);
                currentState?.Exit();
                currentState = newState;
                var toId = MapStateId(newState);

                // 14: legacy FSM drives, domain events mirror transitions 1:1 (wayfinder 14 D1/D2).
                // Publish BEFORE Enter: a nested TransitionTo inside Enter would otherwise leave
                // currentState moved and publish the wrong event; re-entrancy here means Enter's
                // transition publishes its own event first, then this outer one lands last.
                // Skip when both sides map to the same logical state (intermediate states).
                if (previous != newState && fromId != toId)
                {
                    GameCompositionRoot.Instance?.EventBus?.Publish(
                        new CustomerStateChangedDomainEvent(CustomerId, fromId, toId));
                }

                currentState.Enter();
            }
            else
            {
                Debug.LogError($"[CustomerStateMachine] TransitionTo<{typeof(T).Name}>: state NOT registered.");
            }
        }

        /// <summary>
        /// Maps a legacy FSM state instance onto its clean-side CustomerStateId (wayfinder 14 D1).
        /// Unmapped/intermediate states (NavigateToStation, WaitAtStation, JoinQueueState) publish as
        /// unchanged PreviousState, mirroring the clean transition semantics.
        /// </summary>
        private static CustomerStateId MapStateId(CustomerState state) => state switch
        {
            SpawnState => CustomerStateId.Spawned,
            // Alias subclasses (QueueState, QueueAtLobbyChairState, QueueAtStationState) match
            // via their base arms — pattern matching is on type, subclasses included.
            JoinQueueState => CustomerStateId.LobbyQueuing,
            SeatedQueueState => CustomerStateId.AtFrontDesk,
            StandingQueueState => CustomerStateId.LobbyQueuing,
            SnellenTestMinigameState => CustomerStateId.AtSnellenExam,
            RepairWorkbenchMinigameState => CustomerStateId.WaitingForRepair,
            WaitingForGlassesState => CustomerStateId.WaitingForGlasses,
            CheckoutCashRegisterState => CustomerStateId.AtCheckoutRegister,
            ExitSatisfiedState => CustomerStateId.ExitSatisfied,
            ExitNeutralState => CustomerStateId.ExitNeutral,
            ExitAngryState => CustomerStateId.ExitAngry,
            _ => CustomerStateId.Spawned
        };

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
            // 14: clean side observes depletion on the bus (wayfinder 14 D3).
            GameCompositionRoot.Instance?.EventBus?.Publish(
                new CustomerPatienceDepletedDomainEvent(CustomerId, MapStateId(currentState)));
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
