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
        private BowlComponent m_activeBowl;

        public override void Enter()
        {
            patience?.PauseDecay();
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false);
            m_arrived = false;

            // Resolve the bowl from children of the assigned station — works without casting to CustomerDeskStation.
            m_activeBowl = m_fsm.AssignedStation?.GetComponentInChildren<BowlComponent>();

            if (m_activeBowl != null)
            {
                m_activeBowl.OnNPCActiveChanged += OnNPCClear;
                m_activeBowl.CompletePurchase += OnPurchaseCompleted;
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

            if (m_activeBowl != null)
            {
                m_activeBowl.OnNPCActiveChanged -= OnNPCClear;
                m_activeBowl.CompletePurchase -= OnPurchaseCompleted;
                m_activeBowl = null;
            }
        }

        private void OnPurchaseCompleted()
        {
            if (m_fsm.CurrentState is ExitSatisfiedState) return;
            patience?.PauseDecay();
            m_fsm.TransitionTo<ExitSatisfiedState>();
        }

        private void OnNPCClear(GameObject npc)
        {
            if (m_fsm.CurrentState is ExitSatisfiedState) return;
            patience?.PauseDecay();
            m_fsm.TransitionTo<ExitSatisfiedState>();
        }
    }
}
