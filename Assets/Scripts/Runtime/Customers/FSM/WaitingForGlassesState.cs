using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// FrameSale customers wait here after returning from exam chair, before assembled glasses arrive at the bowl.
    /// GDD Section 7: customer completes full cycle (exam -> lens cutter -> bowl checkout) before departing.
    /// Prevents re-enqueueing and freezes patience during the crafting gap.
    /// </summary>
    public class WaitingForGlassesState : CustomerState
    {
        private bool m_arrived;
        private CustomerDeskStation m_deskStation;

        public override void Enter()
        {
            patience?.PauseDecay();
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false);
            m_arrived = false;

            m_deskStation = m_fsm.AssignedStation as CustomerDeskStation;
            if (m_deskStation != null) {
                m_deskStation.NotifyCustomerArrived(m_fsm.gameObject);
                m_deskStation.OnInteractionFinished += HandleInteractionFinished;
            }
        }

        public override void Update()
        {
            if (!m_arrived)
            {
                visuals.SetWalking(true);

                // Use the station's own approach point — no concrete cast needed.
                Vector3 walkTarget = m_fsm.AssignedStation != null
                    ? m_fsm.AssignedStation.GetApproachPoint().position
                    : Vector3.zero;

                navigator.MoveTo(walkTarget, Quaternion.identity);
                m_arrived = true;
                visuals.SetWalking(false);
                visuals.SetPose(StationPose.Standing);
            }
        }

        public override void Exit()
        {
            patience?.ResumeDecay();

            if (m_deskStation != null)
            {
                m_deskStation.OnInteractionFinished -= HandleInteractionFinished;
                m_deskStation = null;
            }
        }

        private void HandleInteractionFinished(bool success)
        {
            if (m_fsm.CurrentState is ExitSatisfiedState) return;

            if (success)
            {
                patience?.PauseDecay();
                m_fsm.TransitionTo<ExitSatisfiedState>();
            }
        }
    }
}
