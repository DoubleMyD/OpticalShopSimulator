using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Queue;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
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
            RegisterState(new ExitSatisfiedState());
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
                currentState?.Exit();
                currentState = newState;
                currentState.Enter();
            }
            else
            {
                Debug.LogError($"[CustomerStateMachine] TransitionTo<{typeof(T).Name}>: state NOT registered.");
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
