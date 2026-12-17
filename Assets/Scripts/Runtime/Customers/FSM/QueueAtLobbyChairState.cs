using Blocks.Gameplay.Customers.Animations;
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
    /// Exterior overflow FIFO queue state when interior StoreCap (4 -> 6 -> 8) is full (GDD §6).
    /// </summary>
    public class ExteriorQueueState : CustomerState
    {
        private bool m_hasArrivedAtQueue;

        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.ExteriorWaiting);
            patience?.SetPosture(false);
            patience?.StartDecay();
            m_hasArrivedAtQueue = false;

            var manager = GameCompositionRoot.Instance?.CustomerManager;
            if (manager != null && manager.TryGetExteriorQueueSlotTransform(customerObj, out Vector3 pos, out Quaternion rot))
            {
                visuals?.SetWalking(true);
                navigator?.MoveTo(pos, rot);
            }
            else
            {
                visuals?.SetWalking(false);
                visuals?.SetPose(StationPose.Standing);
                m_hasArrivedAtQueue = true;
            }
        }

        public void RefreshQueuePosition(Vector3 pos, Quaternion rot)
        {
            m_hasArrivedAtQueue = false;
            visuals?.SetWalking(true);
            navigator?.MoveTo(pos, rot);
        }

        public override void Update()
        {
            if (!m_hasArrivedAtQueue && navigator != null && navigator.HasReachedDestination())
            {
                m_hasArrivedAtQueue = true;
                visuals?.SetWalking(false);
                visuals?.SetPose(StationPose.Standing);
            }
        }
    }

    /// <summary>
    /// Interior stand-aside waiting state when a customer is inside StoreCap but their target
    /// exclusive station or waiting seat is currently occupied (GDD §6 &amp; Decision D10).
    /// Decays at the customer's archetype base rate (standing) until the resource opens.
    /// </summary>
    public class StandAsideWaitingState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.LobbyWaiting);
            patience?.SetPosture(false);
            patience?.StartDecay();
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
        }

        public override void Update()
        {
            TryAdvanceToTargetResource();
        }

        public bool TryAdvanceToTargetResource()
        {
            if (workflow == null)
                return false;

            var gcr = GameCompositionRoot.Instance;
            var stationQuery = gcr?.StationQuery;
            if (stationQuery == null)
                return false;

            CustomerStateId targetState = workflow.DesiredStandAsideTarget;
            if (targetState == CustomerStateId.AtSnellenExam)
            {
                var examChair = stationQuery.FindClosestAvailableStation<SnellenTestStation>(customerObj.transform.position);
                if (examChair != null && examChair.TryReserve(customerObj))
                {
                    workflow.ClearStandAsideTarget();
                    workflow.DispatchToStation(examChair, workflow.KeepDeskReservedOnStandAside);
                    return true;
                }
            }
            else if (targetState == CustomerStateId.WaitingForRepair)
            {
                var bench = stationQuery.FindClosestAvailableStation<RepairWorkbenchStation>(customerObj.transform.position);
                if (bench != null && bench.TryReserve(customerObj))
                {
                    workflow.ClearStandAsideTarget();
                    workflow.DispatchToStation(bench, keepCurrentStation: false);
                    return true;
                }
            }
            else
            {
                var desk = stationQuery.FindClosestAvailableStation<CustomerDeskStation>(customerObj.transform.position);
                if (desk != null && !desk.IsDeskBusy && desk.TryReserve(customerObj))
                {
                    workflow.ClearStandAsideTarget();
                    workflow.ReleaseQueueSlot();
                    workflow.SetAssignedStation(desk);
                    m_fsm.TransitionTo<NavigateToStationState>();
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Fast decision-routing state that evaluates available waiting space (lobby chairs vs standing aisle queue).
    /// GDD Section 6: If chairs are free, joins seated waiting (1.0 u/s); if no chairs free, stands in aisle queue (archetype base rate).
    /// </summary>
    public class JoinQueueState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.LobbyWaiting);

            var queueableDesk = m_fsm.AssignedStation as IQueueableStation;
            if (queueableDesk == null)
            {
                m_fsm.TransitionTo<ExitSatisfiedState>();
                return;
            }

            var slot = queueableDesk.JoinQueue(customerObj);
            if (slot == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            if (slot is SeatedQueueSlot)
            {
                m_fsm.ReserveDesk(m_fsm.AssignedStation);
                m_fsm.AssignQueueSlot(slot);
                m_fsm.TransitionTo<SeatedQueueState>();
            }
            else
            {
                m_fsm.AssignQueueSlot(slot);
                m_fsm.TransitionTo<StandingQueueState>();
            }
        }
    }

    /// <summary>
    /// Backward-compatible alias for existing callers referencing QueueState.
    /// </summary>
    public class QueueState : JoinQueueState { }

    /// <summary>
    /// Seated waiting state in a lobby chair.
    /// GDD Section 6: Seated patience decay rate (1.0 u/sec).
    /// Self-transitions to NavigateToStationState when IQueueSlot.OnTurnReady fires.
    /// </summary>
    public class SeatedQueueState : CustomerState
    {
        private SeatedQueueSlot m_seatedSlot;
        private bool m_isSitting;

        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.LobbyWaiting);
            m_seatedSlot = m_fsm.ActiveQueueSlot as SeatedQueueSlot;

            if (m_seatedSlot == null || m_fsm.ReservedDesk == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            m_isSitting = false;
            visuals?.SetWalking(true);
            patience?.SetPosture(true);

            Vector3 sitPos = m_seatedSlot.GetWaitPosition();
            Transform approachPoint = m_seatedSlot.Chair?.GetApproachPoint();
            navigator?.MoveTo(sitPos, approachPoint != null ? approachPoint.rotation : Quaternion.identity);
        }

        public override void Update()
        {
            if (!m_isSitting && navigator != null && navigator.HasReachedDestination())
            {
                m_isSitting = true;
                visuals?.SetWalking(false);
                visuals?.SetPose(StationPose.Sitting);

                m_seatedSlot.Chair?.NotifyCustomerArrived(customerObj);

                patience?.SetPosture(true); // Seated = 1.0 u/sec (GDD Section 6)
                patience?.StartDecay();
            }
        }

        public override void Exit()
        {
            if (m_fsm.ActiveQueueSlot != null)
            {
                var queueStation = m_fsm.ReservedDesk as IQueueableStation;
                if (queueStation != null)
                    queueStation.LeaveQueue(customerObj);
            }

            workflow?.ReleaseQueueSlot();
        }
    }

    /// <summary>
    /// Backward-compatible alias for existing callers referencing QueueAtLobbyChairState.
    /// </summary>
    public class QueueAtLobbyChairState : SeatedQueueState { }

    /// <summary>
    /// Standing interior queue waiting state behind a station/desk.
    /// GDD Section 6: Standing patience uses the customer's archetype base rate (1.4 / 2.0 / 2.8 u/sec).
    /// </summary>
    public class StandingQueueState : CustomerState
    {
        private IQueueableStation m_queueStation;
        private IQueueSlot m_slot;
        private float m_navStartTime;
        private const float NAV_TIMEOUT = 2.5f;
        private bool m_hasReachedQueueSlot;

        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.LobbyWaiting);
            m_queueStation = m_fsm.AssignedStation as IQueueableStation;
            m_slot = m_fsm.ActiveQueueSlot;

            if (m_queueStation == null || m_slot == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            patience?.SetPosture(false);
            patience?.StartDecay();
            m_hasReachedQueueSlot = false;
            m_navStartTime = Time.time;

            WalkToSlotPosition();
        }

        private void WalkToSlotPosition()
        {
            Vector3 pos = m_slot.GetWaitPosition();
            if (pos == Vector3.zero) return;

            visuals?.SetWalking(true);
            navigator?.MoveTo(pos, m_fsm.AssignedStation.transform.rotation);
        }

        public override void Exit()
        {
            if (m_queueStation != null)
                m_queueStation.LeaveQueue(customerObj);

            workflow?.ReleaseQueueSlot();
        }

        public override void Update()
        {
            if (m_slot == null) return;

            if (!m_hasReachedQueueSlot &&
                ((navigator != null && navigator.HasReachedDestination()) || Time.time - m_navStartTime > NAV_TIMEOUT))
            {
                MarkSlotReached();
            }
        }

        private void MarkSlotReached()
        {
            m_hasReachedQueueSlot = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false);
            patience?.StartDecay();
        }
    }

    /// <summary>
    /// Backward-compatible alias for existing callers referencing QueueAtStationState.
    /// </summary>
    public class QueueAtStationState : StandingQueueState { }
}
