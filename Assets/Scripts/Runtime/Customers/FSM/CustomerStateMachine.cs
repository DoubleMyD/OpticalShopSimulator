using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    [RequireComponent(typeof(CustomerNavigator))]
    [RequireComponent(typeof(CustomerPatience))]
    [RequireComponent(typeof(Animator))]
    public class CustomerStateMachine : MonoBehaviour
    {
        public CustomerNavigator Navigator { get; private set; }
        public CustomerPatience Patience { get; private set; }
        public CustomerVisuals Visuals { get; private set; }
        public NPCDispatchHandler DispatchHandler { get; private set; }

        public StationComponent AssignedStation { get; internal set; }
        public StationComponent ReservedDesk { get; private set; }

        public Transform QueuePoint { get; private set; }
        public bool HasRequest => m_requestHasValue;
        private CustomerRequest m_requestData;
        private bool m_requestHasValue;
        internal bool IsDispatchedFromQueue { get; private set; }
        public bool HasCompletedEyeExam { get; set; }

        internal void SetDispatchedFromQueue() => IsDispatchedFromQueue = true;

        public CustomerRequest Request => m_requestData;

        public void SetRequest(CustomerRequest request)
        {
            m_requestData = request;
            m_requestHasValue = true;
        }

        public void SetAssignedStation(StationComponent station) => AssignedStation = station;

        public void ReleaseAssignedStation()
        {
            if (AssignedStation != null)
            {
                if (AssignedStation.IsOccupiedBy(gameObject))
                    AssignedStation.ReleaseStation();
                AssignedStation = null;
                Debug.Log("AssignedStation released");
            }
        }


        public void ReserveDesk(StationComponent desk)
        {
            ReservedDesk = desk;
        }

        public void ClearReservedDesk()
        {
            ReservedDesk = null;
        }

        public CustomerState CurrentState => currentState;

        public void InitializeForStation(StationComponent station, Transform queuePoint)
        {
            IsDispatchedFromQueue = false;
            AssignedStation = station;
            QueuePoint = queuePoint;
        }

        private CustomerState currentState;
        private Dictionary<Type, CustomerState> states = new Dictionary<Type, CustomerState>();

        private void Awake()
        {
            Navigator = GetComponent<CustomerNavigator>();
            Patience = GetComponent<CustomerPatience>();
            Visuals = GetComponent<CustomerVisuals>();
            DispatchHandler = GetComponent<NPCDispatchHandler>();

            // Register all states
            RegisterState(new SpawnState());
            RegisterState(new NavigateToStationState());
            RegisterState(new WaitAtStationState());
            RegisterState(new QueueState());
            RegisterState(new ExitSatisfiedState());
            RegisterState(new ExitAngryState());
            RegisterState(new WaitMinigameEndState());
            RegisterState(new QueueAtStationState());
            RegisterState(new WaitingForGlassesState());
            RegisterState(new QueueAtLobbyChairState());

            // Listen to patience depletion

            Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
        }

        public void Restart(StationComponent station, Transform queuePoint)
        {
            IsDispatchedFromQueue = false;
            AssignedStation = station;
            QueuePoint = queuePoint;

            Patience.ResetPatience();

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

        private void RegisterState(CustomerState state)
        {
            state.Initialize(this);
            states.Add(state.GetType(), state);
        }

        private void Update()
        {
            currentState?.Update();
        }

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
                Debug.LogError($"[CustomerStateMachine] State {type} is not registered.");
            }
        }

        private void HandlePatienceDepleted()
        {
            // Instantly override current state, unless we are already exiting angry
            if (currentState != null && currentState.GetType() != typeof(ExitAngryState))
            {
                TransitionTo<ExitAngryState>();
            }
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
