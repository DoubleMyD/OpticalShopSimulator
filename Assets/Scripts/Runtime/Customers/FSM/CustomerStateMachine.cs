using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.Queue;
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

        public StationComponent AssignedStation { get; private set; }
        public StationComponent ReservedDesk { get; private set; }

        /// <summary>The slot this NPC currently occupies in a queue, if any.</summary>
        public IQueueSlot ActiveQueueSlot { get; private set; }

        public bool HasRequest => m_requestHasValue;
        private CustomerRequest m_requestData;
        private bool m_requestHasValue;
        private bool m_hasCompletedEyeExam;
        public bool HasCompletedEyeExam => m_hasCompletedEyeExam;

        internal void MarkEyeExamCompleted()
        {
            if (currentState is WaitMinigameEndState)
                m_hasCompletedEyeExam = true;
        }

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

        /// <summary>
        /// Assigns a queue slot to this NPC. The slot's <see cref="IQueueSlot.OnTurnReady"/>
        /// event is wired so that when the desk fires it, the NPC self-transitions to
        /// <see cref="NavigateToStationState"/>.
        /// </summary>
        public void AssignQueueSlot(IQueueSlot slot)
        {
            ReleaseQueueSlot(); // clean up any previous subscription
            ActiveQueueSlot = slot;
            if (slot != null)
                slot.OnTurnReady += OnQueueSlotTurnReady;
        }

        /// <summary>Detach from the slot without releasing it (e.g., on angry exit where queue handles cleanup).</summary>
        public void ReleaseQueueSlot()
        {
            if (ActiveQueueSlot != null)
            {
                ActiveQueueSlot.OnTurnReady -= OnQueueSlotTurnReady;
                ActiveQueueSlot = null;
            }
        }

        private void OnQueueSlotTurnReady(StationComponent desk)
        {
            // Slot fires this; the NPC self-transitions. The desk never touched us.
            AssignedStation = desk;
            Patience?.ResetPatience();
            Patience?.PauseDecay();
            TransitionTo<NavigateToStationState>();
        }

        public CustomerState CurrentState => currentState;

        public void InitializeForStation(StationComponent station, Transform queuePoint)
        {
            AssignedStation = station;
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

            Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
        }

        public void Restart(StationComponent station, Transform queuePoint)
        {
            ReleaseQueueSlot();
            AssignedStation = station;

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
            if (currentState != null && currentState.GetType() != typeof(ExitAngryState))
            {
                TransitionTo<ExitAngryState>();
            }
        }

        private void OnDestroy()
        {
            ReleaseQueueSlot();
            if (Patience != null)
            {
                Patience.OnPatienceDepleted.RemoveListener(HandlePatienceDepleted);
            }
        }
    }
}
