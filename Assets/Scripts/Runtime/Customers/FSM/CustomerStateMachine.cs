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

        /// <summary>The NPC that was last dispatched to the reserved desk (used to restore transaction state on return).</summary>
        internal GameObject LastDispatchedNPC { get; private set; }

        /// <summary>The slot this NPC currently occupies in a queue, if any.</summary>
        public IQueueSlot ActiveQueueSlot { get; private set; }

        public bool HasRequest => m_requestHasValue;
        private CustomerRequest m_requestData;
        private bool m_requestHasValue;
        private bool m_hasCompletedEyeExam;
        public bool HasCompletedEyeExam => m_hasCompletedEyeExam;

        internal void MarkSnellenTestCompleted()
        {
            if (currentState is WaitMinigameEndState || currentState is SnellenTestMinigameState)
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

        /// <summary>Atomically: exit current state → set station reference → navigate. Fires Exit() on old state before mutating fields.</summary>
        public void DispatchToStation(StationComponent target, bool keepCurrentStation)
        {
            if (currentState != null) currentState.Exit();

            // Always release queue slot so NPC doesn't zombie-persist in m_queue
            ReleaseQueueSlot();

            if (keepCurrentStation)
            {
                // ADD THIS: Actually reserve the desk before leaving it
                ReserveDesk(AssignedStation);
            }
            else
            {
                ReleaseAssignedStation();
            }

            AssignedStation = target;
            TransitionTo<NavigateToStationState>();
        }

        /// <summary>Dispatch customer to an exam chair with optional desk reservation. Replaces NPCDispatchHandler.DispatchToExamChair logic.</summary>
        public void DispatchToExamChair(SnellenTestStation examChair, bool keepDeskReserved)
        {
            if (currentState == null || examChair == null) return;

            if (!examChair.TryReserve())
            {
                currentState?.Exit();
                TransitionTo<ExitAngryState>();
                return;
            }

            // Track which NPC is dispatched so we can restore desk state on return
            LastDispatchedNPC = gameObject;

            DispatchToStation(examChair, keepDeskReserved);
        }

        /// <summary>Dispatch to repair bench. Replaces NPCDispatchHandler.DispatchToRepairBench.</summary>
        public void DispatchToRepairBench(RepairWorkbenchStation bench)
        {
            if (currentState == null || bench == null) return;

            if (!bench.TryReserve())
            {
                currentState?.Exit();
                TransitionTo<ExitAngryState>();
                return;
            }

            DispatchToStation(bench, keepCurrentStation: false);
        }

        /// <summary>Return to reserved desk (FrameSale flow) or fallback desk. Cleans up exam chair.</summary>
        public void ReturnToDeskOrFallback(CustomerDeskStation? fallbackDesk, Transform? queuePoint)
        {
            if (currentState == null) return;

            currentState.Exit();
            ReleaseAssignedStation();

            StationComponent reserved = ReservedDesk;
            ReservedDesk = null;

            if (reserved != null)
            {
                AssignedStation = reserved;

                // Restore active request on the desk — ReleaseStation() cleared it when NPC left for exam.
                // Presenter needs SetActiveRequest() to re-render measured prescription values.
                var lastNPC = LastDispatchedNPC;
                if (lastNPC != null)
                {
                    var fsm2 = lastNPC.GetComponent<CustomerStateMachine>();
                    if (fsm2?.HasRequest == true)
                    {
                        var desk = reserved as CustomerDeskStation;
                        if (desk != null)
                            desk.GetComponent<DeskTransactionManager>()?.SetActiveRequest(fsm2.Request);
                    }
                }

                TransitionTo<WaitingForGlassesState>();
            }
            else if (fallbackDesk != null && fallbackDesk.TryReserve())
            {
                AssignedStation = fallbackDesk;
                TransitionTo<QueueAtStationState>();
            }
            else
            {
                TransitionTo<ExitAngryState>();
            }
        }

        /// <summary>Complete a station interaction: release station, cleanup, transition to exit state.</summary>
        public void CompleteStationInteraction(bool success)
        {
            if (currentState == null) return;

            currentState.Exit();
            ReleaseAssignedStation();
            ReleaseQueueSlot();

            if (success)
                TransitionTo<ExitSatisfiedState>();
            else
                TransitionTo<ExitAngryState>();
        }

        private void OnQueueSlotTurnReady(StationComponent desk)
        {
            ClearReservedDesk();
            desk.TryReserve();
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
            RegisterState(new SnellenTestMinigameState());

            Patience.OnPatienceDepleted.AddListener(HandlePatienceDepleted);
        }

        public void Restart(StationComponent station, Transform queuePoint)
        {
            // Reset state to prevent desync between logic and visuals (Finding #7 from spec)
            if (currentState != null)
            {
                currentState.Exit();
                currentState = null;
            }

            ReleaseQueueSlot();
            AssignedStation = station;

            Patience.ResetPatience();

            m_hasCompletedEyeExam = false;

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
                Debug.LogError($"[CustomerStateMachine] TransitionTo<{typeof(T).Name}>: state NOT registered.");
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
