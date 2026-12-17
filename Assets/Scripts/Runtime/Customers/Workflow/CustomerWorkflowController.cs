using System;
using System.Collections;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Queue;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Core application orchestrator / use-case controller for customer operations.
    /// Manages the domain lifecycle, station dispatching, GDD patience rules,
    /// closing-time grace window, and service outcomes.
    /// </summary>
    public class CustomerWorkflowController : MonoBehaviour
    {
        private const float ANGRY_WALKOUT_XP_PENALTY = -15f; // GDD Section 3 & 6 (-15 XP on angry walkout)
        private const float REPAIR_FAIL_XP_PENALTY = -5f;    // GDD Section 3 & 7 / D21 (-5 XP on failed repair)
        private const float CLOSING_GRACE_WINDOW_SECONDS = 60f; // GDD Section 6 & D19 (60-second grace window)

        private CustomerStateMachine m_fsm;
        private ICustomerNavigator m_navigator;
        private ICustomerPatience m_patience;
        private ICustomerVisuals m_visuals;

        public CustomerRequest Request => m_requestData;
        public bool HasRequest => m_requestHasValue;
        public bool HasCompletedEyeExam => m_hasCompletedEyeExam;
        public CustomerLifecycleStage LifecycleStage { get; private set; } = CustomerLifecycleStage.Spawned;

        public StationComponent AssignedStation { get; private set; }
        public StationComponent ReservedDesk { get; private set; }
        public IQueueSlot ActiveQueueSlot { get; private set; }

        private CustomerRequest m_requestData;
        private bool m_requestHasValue;
        private bool m_hasCompletedEyeExam;
        private Coroutine m_closingGraceCoroutine;

        public void Initialize(
            CustomerStateMachine fsm,
            ICustomerNavigator navigator,
            ICustomerPatience patience,
            ICustomerVisuals visuals)
        {
            m_fsm = fsm;
            m_navigator = navigator;
            m_patience = patience;
            m_visuals = visuals;
        }

        public void SetLifecycleStage(CustomerLifecycleStage stage)
        {
            LifecycleStage = stage;
            if (stage != CustomerLifecycleStage.WaitingForGlasses && m_closingGraceCoroutine != null)
            {
                StopCoroutine(m_closingGraceCoroutine);
                m_closingGraceCoroutine = null;
            }
        }

        #region Request Assignment

        public void SetRequest(CustomerRequest request)
        {
            m_requestData = request;
            m_requestHasValue = true;

            // GDD Decision D22: Fashion frame customers skip Snellen exam; preserve completed state when updating measured Rx.
            if (request.IsFashionFrame || request.ExamCompleted)
            {
                m_hasCompletedEyeExam = true;
            }
            else
            {
                m_hasCompletedEyeExam = false;
            }
        }

        public void MarkSnellenTestCompleted()
        {
            m_hasCompletedEyeExam = true;
        }

        #endregion

        #region Station & Reservation Management

        public void SetAssignedStation(StationComponent station)
        {
            AssignedStation = station;
        }

        public void ReserveDesk(StationComponent desk)
        {
            ReservedDesk = desk;
        }

        public void ClearReservedDesk()
        {
            ReservedDesk = null;
        }

        public void ReleaseAssignedStation()
        {
            if (AssignedStation != null)
            {
                if (AssignedStation.IsOccupiedBy(gameObject))
                {
                    AssignedStation.ReleaseStation();
                }
                AssignedStation = null;
            }
        }

        public void ReleaseAllStationReservations()
        {
            if (ReservedDesk != null)
            {
                var reserved = ReservedDesk;
                ClearReservedDesk();
                if (reserved != AssignedStation && reserved.IsOccupiedBy(gameObject))
                {
                    reserved.ReleaseStation();
                }
            }

            ReleaseAssignedStation();
        }

        #endregion

        #region Queue Management

        public void AssignQueueSlot(IQueueSlot slot)
        {
            ReleaseQueueSlot();
            ActiveQueueSlot = slot;
            if (slot != null)
            {
                slot.OnTurnReady += OnQueueSlotTurnReady;
            }
        }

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
            ClearReservedDesk();
            desk.TryReserve();
            AssignedStation = desk;
            m_patience?.ResetPatience();
            m_patience?.PauseDecay();
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        #endregion

        #region Dispatches

        public void DispatchToStation(StationComponent target, bool keepCurrentStation)
        {
            if (m_fsm.CurrentState != null) m_fsm.CurrentState.Exit();

            ReleaseQueueSlot();

            if (keepCurrentStation)
            {
                ReserveDesk(AssignedStation);
            }
            else
            {
                ReleaseAssignedStation();
            }

            AssignedStation = target;
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        public void DispatchToExamChair(SnellenTestStation examChair, bool keepDeskReserved)
        {
            if (examChair == null) return;

            if (!examChair.TryReserve())
            {
                m_fsm.CurrentState?.Exit();
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            DispatchToStation(examChair, keepDeskReserved);
        }

        public void DispatchToRepairBench(RepairWorkbenchStation bench)
        {
            if (bench == null) return;

            if (!bench.TryReserve())
            {
                m_fsm.CurrentState?.Exit();
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            DispatchToStation(bench, keepCurrentStation: false);
        }

        public void ReturnToDeskOrFallback(CustomerDeskStation fallbackDesk, Transform queuePoint)
        {
            if (m_fsm.CurrentState == null) return;

            m_fsm.CurrentState.Exit();
            ReleaseAssignedStation();

            StationComponent reserved = ReservedDesk;
            ReservedDesk = null;

            if (reserved != null)
            {
                AssignedStation = reserved;

                // Restore active request on desk so UI displays measured prescription
                if (HasRequest)
                {
                    var desk = reserved as CustomerDeskStation;
                    desk?.GetComponent<DeskTransactionManager>()?.SetActiveRequest(Request);
                }

                m_fsm.TransitionTo<WaitingForGlassesState>();
            }
            else if (fallbackDesk != null && fallbackDesk.TryReserve())
            {
                AssignedStation = fallbackDesk;
                m_fsm.TransitionTo<QueueAtStationState>();
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        public void CompleteStationInteraction(bool success)
        {
            if (m_fsm.CurrentState == null) return;

            m_fsm.CurrentState.Exit();
            ReleaseAssignedStation();
            ReleaseQueueSlot();

            if (success)
            {
                m_fsm.TransitionTo<ExitSatisfiedState>();
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        public void RouteRepairCustomerToCheckout()
        {
            if (m_fsm == null) return;

            m_fsm.CurrentState?.Exit();
            ReleaseAssignedStation();
            ReleaseQueueSlot();
            m_fsm.TransitionTo<CheckoutCashRegisterState>();
        }

        public void CompleteRepairFailure()
        {
            if (m_fsm == null) return;

            m_fsm.CurrentState?.Exit();
            ReleaseAssignedStation();
            ReleaseQueueSlot();
            // Failed repair -5 XP is charged exclusively by ExecuteRepairMinigameUseCase (no duplicate deduction).
            m_fsm.TransitionTo<ExitAngryState>();
        }

        #endregion

        #region Closing-Time Grace Window (GDD Section 6 & D19)

        public void StartClosingTimeGraceMonitor()
        {
            if (m_closingGraceCoroutine != null) StopCoroutine(m_closingGraceCoroutine);
            m_closingGraceCoroutine = StartCoroutine(ClosingTimeGraceRoutine());
        }

        public void StopClosingTimeGraceMonitor()
        {
            if (m_closingGraceCoroutine != null)
            {
                StopCoroutine(m_closingGraceCoroutine);
                m_closingGraceCoroutine = null;
            }
            m_patience?.SetClosingAccelerated(false);
        }

        private IEnumerator ClosingTimeGraceRoutine()
        {
            // 10: phase/timer read via DayCycleStateCache (wayfinder 05) — PhaseManager is retired.
            var cache = FindAnyObjectByType<DayCycleStateCache>();
            // Wait until shop phase ends or clock hits 0
            while (cache != null &&
                   cache.CurrentPhase == DayPhase.Open &&
                   cache.TimerRemaining > 0f)
            {
                yield return new WaitForSeconds(1f);
            }

            // Shop clock expired: 60-second grace window begins
            yield return new WaitForSeconds(CLOSING_GRACE_WINDOW_SECONDS);

            // If still waiting for glasses after grace window, resume patience at 2x decay
            if (LifecycleStage == CustomerLifecycleStage.WaitingForGlasses && m_patience != null)
            {
                m_patience.SetClosingAccelerated(true);
                m_patience.ResumeDecay();
            }
        }

        #endregion

        #region Angry Abandon

        public void HandlePatienceDepleted()
        {
            if (m_fsm.CurrentState is ExitAngryState) return;

            // GDD Section 3 & 6: Angry walkout applies -15 XP penalty — 09: clean reputation engine
            GameCompositionRoot.Instance?.ReputationRepository.GetReputationEngine()
                .RecordAngryWalkout("Patience depleted");
            m_fsm.TransitionTo<ExitAngryState>();
        }

        #endregion

        #region Reset & Pooling

        public void ResetCustomer()
        {
            StopClosingTimeGraceMonitor();
            ReleaseQueueSlot();
            m_hasCompletedEyeExam = false;
            m_requestHasValue = false;
            LifecycleStage = CustomerLifecycleStage.Spawned;
            AssignedStation = null;
            ReservedDesk = null;
        }

        private void OnDestroy()
        {
            StopClosingTimeGraceMonitor();
            ReleaseQueueSlot();
        }

        #endregion
    }
}

