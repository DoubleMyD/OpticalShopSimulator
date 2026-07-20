using UnityEngine;
using System.Collections.Generic;
using System;
using Blocks.Gameplay.Stations;

namespace Blocks.Gameplay.Customers
{
    [RequireComponent(typeof(CustomerNavigator))]
    [RequireComponent(typeof(CustomerPatience))]
    public class CustomerStateMachine : MonoBehaviour
    {
        public CustomerNavigator Navigator { get; private set; }
        public CustomerPatience Patience { get; private set; }
        public Animator Animator { get; private set; }
        public CustomerVisuals Visuals { get; private set; }

        public StationComponent AssignedStation { get; private set; }
        public Transform QueuePoint { get; private set; }

        public CustomerState CurrentState => currentState;

        [Header("Global Events")]
        public Blocks.Gameplay.Customers.Events.CustomerInteractionEvent InteractionEvent;

        public void InitializeForStation(StationComponent station, Transform queuePoint)
        {
            AssignedStation = station;
            QueuePoint = queuePoint;
        }

        private CustomerState currentState;
        private Dictionary<Type, CustomerState> states = new Dictionary<Type, CustomerState>();

        private void Awake()
        {
            Navigator = GetComponent<CustomerNavigator>();
            Patience = GetComponent<CustomerPatience>();
            Animator = GetComponentInChildren<Animator>();
            Visuals = GetComponent<CustomerVisuals>();

            // Register all states
            RegisterState(new SpawnState());
            RegisterState(new NavigateToStationState());
            RegisterState(new WaitAtStationState());
            RegisterState(new QueueState());
            RegisterState(new InteractState());
            RegisterState(new ExitSatisfiedState());
            RegisterState(new ExitAngryState());
            
            // Listen to patience depletion
            Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
        }

        private void Start()
        {
            TransitionTo<SpawnState>();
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
            if (currentState.GetType() != typeof(ExitAngryState))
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
