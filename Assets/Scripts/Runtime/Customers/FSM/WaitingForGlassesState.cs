using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// FrameSale customers wait here after returning from exam chair, before assembled glasses arrive at the bowl.
    /// GDD Section 7: customer completes full cycle (exam -> lens cutter -> bowl checkout) before departing.
    /// Prevents re-enqueueing and freezes patience during the crafting gap.
    /// </summary>
    public class WaitingForGlassesState : StationCustomerState
    {
        private bool m_arrived;

        protected override void OnStationBound(StationComponent station)
        {
            patience?.PauseDecay();
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false);
            m_arrived = false;

            station.NotifyCustomerArrived(customerObj);
        }

        public override void Update()
        {
            if (!m_arrived)
            {
                visuals.SetWalking(true);

                Vector3 walkTarget = SubscribedStation != null
                    ? SubscribedStation.GetApproachPoint().position
                    : Vector3.zero;

                navigator.MoveTo(walkTarget, Quaternion.identity);
                m_arrived = true;
                visuals.SetWalking(false);
                visuals.SetPose(StationPose.Standing);
            }
        }

        protected override void OnStationUnbound(StationComponent station)
        {
            patience?.ResumeDecay();
        }

        protected override void OnInteractionFinished(bool success)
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
