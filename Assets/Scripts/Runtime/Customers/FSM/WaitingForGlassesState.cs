using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// FrameSale customers wait here after returning from exam chair (or direct check-in for fashion frames),
    /// before assembled glasses arrive at the bowl.
    /// GDD Section 6 & 7:
    /// - Patience is fully paused until glasses are placed in the bowl (or customer leaves).
    /// - At closing time, a 60-second grace window begins, after which patience drains at 2x base decay rate.
    /// - Desk is single-occupancy; new customers wait in lobby/queue.
    /// </summary>
    public class WaitingForGlassesState : StationCustomerState
    {
        private bool m_arrived;

        protected override void OnStationBound(StationComponent station)
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.WaitingForGlasses);
            patience?.PauseDecay();
            patience?.SetPosture(false);
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            m_arrived = false;

            workflow?.StartClosingTimeGraceMonitor();
            station.NotifyCustomerArrived(customerObj);
        }

        public override void Exit()
        {
            workflow?.StopClosingTimeGraceMonitor();
            base.Exit();
        }

        public override void Update()
        {
            if (!m_arrived)
            {
                visuals?.SetWalking(true);

                Vector3 walkTarget = SubscribedStation != null
                    ? SubscribedStation.GetApproachPoint().position
                    : Vector3.zero;

                navigator?.MoveTo(walkTarget, Quaternion.identity);
                m_arrived = true;
                visuals?.SetWalking(false);
                visuals?.SetPose(StationPose.Standing);
            }
        }

        protected override void OnStationUnbound(StationComponent station)
        {
            workflow?.StopClosingTimeGraceMonitor();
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
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }
    }
}

