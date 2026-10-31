using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.Queue;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Fast decision-routing state that evaluates available waiting space (lobby chairs vs standing aisle queue).
    /// GDD Section 6: If chairs are free, joins seated waiting; if no chairs free, stands in aisle queue.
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
    /// GDD Section 6: Standard patience decay rate (1.0x posture multiplier).
    /// Self-transitions to NavigateToStationState when IQueueSlot.OnTurnReady fires.
    /// </summary>
    public class SeatedQueueState : CustomerState
    {
        private SeatedQueueSlot m_seatedSlot;
        private bool m_isSitting = false;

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
            patience?.PauseDecay();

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

                patience?.SetPosture(true); // Seated = 1.0x decay (GDD Section 6)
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
    /// Standing queue waiting state behind a station/desk.
    /// GDD Section 6: Double patience decay rate (2.0x posture multiplier for standing in aisle/queue).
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

            patience?.PauseDecay();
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
                (navigator != null && navigator.HasReachedDestination() || Time.time - m_navStartTime > NAV_TIMEOUT))
            {
                MarkSlotReached();
            }
        }

        private void MarkSlotReached()
        {
            m_hasReachedQueueSlot = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false); // Standing = 2.0x decay rate (GDD Section 6)
            patience?.StartDecay();
        }
    }

    /// <summary>
    /// Backward-compatible alias for existing callers referencing QueueAtStationState.
    /// </summary>
    public class QueueAtStationState : StandingQueueState { }
}

