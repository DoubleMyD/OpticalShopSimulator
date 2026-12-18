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
    /// Orchestrator for scene customer workflow, station reservations, queue slots,
    /// stand-aside waiting, and exit routing aligned with Master GDD §6 (zero WaitForSeconds coroutines).
    /// </summary>
    public class CustomerWorkflowController : MonoBehaviour
    {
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
        public CustomerStateId DesiredStandAsideTarget { get; private set; } = CustomerStateId.LobbyQueuing;
        public bool KeepDeskReservedOnStandAside { get; private set; }

        private CustomerRequest m_requestData;
        private bool m_requestHasValue;
        private bool m_hasCompletedEyeExam;
        private bool m_standaloneWalkoutPenaltyApplied;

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
        }

        public bool TryMarkStandaloneWalkoutPenaltyApplied()
        {
            if (m_standaloneWalkoutPenaltyApplied)
                return false;

            m_standaloneWalkoutPenaltyApplied = true;
            return true;
        }

        #region Request Assignment

        public void SetRequest(CustomerRequest request)
        {
            m_requestData = request;
            m_requestHasValue = true;
            // Every optical customer takes the Snellen exam (fashion frame bypass retired per GDD §6).
            m_hasCompletedEyeExam = request.ExamCompleted;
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

        public void SetStandAsideTarget(CustomerStateId targetState, bool keepDeskReserved)
        {
            DesiredStandAsideTarget = targetState;
            KeepDeskReservedOnStandAside = keepDeskReserved;
        }

        public void ClearStandAsideTarget()
        {
            DesiredStandAsideTarget = CustomerStateId.LobbyQueuing;
            KeepDeskReservedOnStandAside = false;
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
            desk.TryReserve(gameObject);
            AssignedStation = desk;
            // GDD §6: Never reset patience on queue promotion; preserve remaining patience units.
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        #endregion

        #region Dispatches

        public void DispatchToStation(StationComponent target, bool keepCurrentStation)
        {
            if (m_fsm.CurrentState != null) m_fsm.CurrentState.Exit();

            ReleaseQueueSlot();

            StationComponent previousStation = AssignedStation;
            ReleaseAssignedStation();

            if (keepCurrentStation && previousStation != null)
            {
                ReserveDesk(previousStation);
            }

            AssignedStation = target;
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        public void DispatchToExamChair(SnellenTestStation examChair, bool keepDeskReserved)
        {
            if (examChair == null) return;

            if (!examChair.TryReserve(gameObject))
            {
                // GDD §6: Stand aside inside StoreCap keeping target state until Exam Chair frees.
                StationComponent previousDesk = AssignedStation;
                ReleaseAssignedStation();
                if (keepDeskReserved && previousDesk != null)
                {
                    ReserveDesk(previousDesk);
                }
                SetStandAsideTarget(CustomerStateId.AtSnellenExam, keepDeskReserved);
                GameCompositionRoot.Instance?.CapacityTracker?.TryAcquireResource(
                    m_fsm.CustomerId, ShopResourceType.ExamChair, CustomerStateId.AtSnellenExam);
                m_fsm.TransitionTo<StandAsideWaitingState>();
                return;
            }

            ClearStandAsideTarget();
            DispatchToStation(examChair, keepDeskReserved);
        }

        public void DispatchToRepairBench(RepairWorkbenchStation bench)
        {
            if (bench == null) return;

            if (!bench.TryReserve(gameObject))
            {
                // GDD §6: Stand aside inside StoreCap keeping target state until Repair Bench frees.
                ReleaseAssignedStation();
                SetStandAsideTarget(CustomerStateId.WaitingForRepair, keepDeskReserved: false);
                m_fsm.TransitionTo<StandAsideWaitingState>();
                return;
            }

            ClearStandAsideTarget();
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

                var desk = reserved as CustomerDeskStation;
                if (desk != null && (desk.IsOccupiedBy(gameObject) || (!desk.IsDeskBusy && desk.TryReserve(gameObject))))
                {
                    if (HasRequest)
                    {
                        desk.GetComponent<DeskTransactionManager>()?.SetActiveRequest(Request, m_fsm.CustomerId);
                    }
                }

                m_fsm.TransitionTo<WaitingForGlassesState>();
            }
            else if (fallbackDesk != null && fallbackDesk.TryReserve(gameObject))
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

        #region Patience Walkout

        public void HandlePatienceDepleted()
        {
            if (m_fsm == null)
                return;

            if (m_fsm.CurrentState is ExitWalkoutState
                || m_fsm.CurrentState is ExitSatisfiedState
                || m_fsm.CurrentState is ExitNeutralState
                || m_fsm.CurrentState is ExitAngryState)
            {
                return;
            }

            m_fsm.TransitionTo<ExitWalkoutState>();
        }

        #endregion

        #region Reset & Pooling

        public void ResetCustomer()
        {
            ReleaseQueueSlot();
            ClearStandAsideTarget();
            m_hasCompletedEyeExam = false;
            m_requestHasValue = false;
            m_requestData = default;
            m_standaloneWalkoutPenaltyApplied = false;
            LifecycleStage = CustomerLifecycleStage.Spawned;
            AssignedStation = null;
            ReservedDesk = null;
        }

        private void OnDestroy()
        {
            ReleaseQueueSlot();
        }

        #endregion
    }
}
