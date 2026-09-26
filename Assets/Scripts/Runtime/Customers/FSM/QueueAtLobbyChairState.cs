using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.Queue;
using UnityEngine;

/// <summary>
/// The NPC is sitting in a lobby chair waiting for the desk to become free.
/// It holds an <see cref="SeatedQueueSlot"/> that was assigned by the queue.
/// When <see cref="IQueueSlot.OnTurnReady"/> fires (wired in <see cref="CustomerStateMachine"/>),
/// the NPC self-transitions to <see cref="NavigateToStationState"/>.
///
/// This state only handles navigating to the chair and sitting down.
/// Queue position and desk dispatch are fully managed by <see cref="CustomerQueue"/>.
/// </summary>
public class QueueAtLobbyChairState : CustomerState
{
    private SeatedQueueSlot m_seatedSlot;
    private bool m_isSitting = false;

    public override void Enter()
    {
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
        navigator.MoveTo(sitPos, approachPoint != null ? approachPoint.rotation : Quaternion.identity);
    }

    public override void Update()
    {
        if (!m_isSitting && navigator.HasReachedDestination())
        {
            m_isSitting = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Sitting);

            // Let the chair know it has a customer
            m_seatedSlot.Chair?.NotifyCustomerArrived(customerObj);

            patience?.SetPosture(true); // Seated = slower patience decay
            patience?.StartDecay();
        }
    }

    public override void Exit()
    {
        // If the NPC is leaving before the desk called them (e.g., angry),
        // remove them from the logical queue and release the chair via the slot.
        // If the desk dispatched them, the queue already released the slot — ReleaseQueueSlot is idempotent.
        if (m_fsm.ActiveQueueSlot != null)
        {
            var queueStation = m_fsm.ReservedDesk as Blocks.Gameplay.Stations.IQueueableStation;
            if (queueStation != null)
                queueStation.LeaveQueue(customerObj);
        }

        m_fsm.ReleaseQueueSlot();
    }
}