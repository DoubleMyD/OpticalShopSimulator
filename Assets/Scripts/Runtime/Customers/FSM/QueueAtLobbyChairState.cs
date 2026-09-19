using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

public class QueueAtLobbyChairState : CustomerState
{
    private Blocks.Gameplay.Stations.LobbyChair.LobbyChairStation m_chair;
    private CustomerDeskStation m_reservedDesk;
    private bool m_isSitting = false;
    private int m_myQueuePos = -1;

    public override void Enter()
    {
        m_chair = m_fsm.AssignedStation as Blocks.Gameplay.Stations.LobbyChair.LobbyChairStation;
        m_reservedDesk = m_fsm.ReservedDesk as CustomerDeskStation;

        if (m_chair == null || m_reservedDesk == null)
        {
            m_fsm.TransitionTo<ExitAngryState>();
            return;
        }

        // Lock their spot in the desk queue even though they are sitting
        m_myQueuePos = m_reservedDesk.EnqueueNPC(customerObj);

        visuals?.SetWalking(true);
        patience?.PauseDecay();

        Transform sitPoint = m_chair.GetApproachPoint();
        navigator.MoveTo(sitPoint.position, sitPoint.rotation);

        m_reservedDesk.OnStationAvailableForQueuedNPC += OnDeskAvailable;
    }

    public override void Update()
    {
        if (!m_isSitting && navigator.HasReachedDestination())
        {
            m_isSitting = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Sitting);

            // Alert the chair that someone sat in it
            m_chair.NotifyCustomerArrived(customerObj);

            patience?.SetPosture(true); // Slow down patience decay
            patience?.StartDecay();
        }
    }

    private void OnDeskAvailable(GameObject npc)
    {
        // If the desk specifically called ME
        if (npc == customerObj)
        {
            m_fsm.TransitionTo<NavigateToStationState>();
        }
    }

    public override void Exit()
    {
        if (m_reservedDesk != null)
        {
            m_reservedDesk.OnStationAvailableForQueuedNPC -= OnDeskAvailable;

            // Remove them from the logical queue if they got angry and left
            if (!m_fsm.IsDispatchedFromQueue)
            {
                m_reservedDesk.RemoveFromQueue(customerObj);
            }
        }

        if (m_chair != null)
        {
            m_chair.ReleaseStation();
        }
    }
}