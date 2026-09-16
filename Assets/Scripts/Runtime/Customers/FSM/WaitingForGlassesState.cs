using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Unity.VisualScripting.FullSerializer;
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

            // Wire to bowl completion and station completion as fallback paths.
            var desk = stateMachine.AssignedStation as CustomerDeskStation;
            if (desk != null)
            {
                desk.Bowl.OnNPCActiveChanged += OnNPCClear;
            }

            m_activeBowl = desk?.Bowl;
            if (m_activeBowl != null)
                m_activeBowl.CompletePurchase += OnPurchaseCompleted;
        }

        public override void Update()
        {
            if (!m_arrived)
            {
                visuals.SetWalking(true);

                Vector3 walkTarget;
                var desk = stateMachine.AssignedStation as CustomerDeskStation;
                Debug.Log($"Tipo di AssignedStation: {stateMachine.AssignedStation.GetType()}");
                if (desk != null)
                {
                    Debug.Log("[WaitingForGlassesState] desk is finded");
                    walkTarget = desk.GetDeskWaitPoint().position;
                }
                else
                {
                    Debug.Log("[WaitingForGlassesState] desk not finded");
                    walkTarget = Vector3.zero;
                }

                navigator.MoveTo(walkTarget, Quaternion.identity);
                m_arrived = true;
                visuals.SetWalking(false);
                visuals.SetPose(StationPose.Standing);
            }
        }

        public override void Exit()
        {
            patience?.ResumeDecay();

            var desk = stateMachine.AssignedStation as CustomerDeskStation;
            if (desk != null && desk.Bowl != null)
                desk.Bowl.OnNPCActiveChanged -= OnNPCClear;

            if (m_activeBowl != null)
                m_activeBowl.CompletePurchase -= OnPurchaseCompleted;
        }

        private void OnPurchaseCompleted()
        {
            // Already transitioning — guard against double-transition.
            if (stateMachine.CurrentState is ExitSatisfiedState) return;
            patience?.PauseDecay();
            stateMachine.TransitionTo<ExitSatisfiedState>();
        }

        private void OnNPCClear(GameObject npc)
        {
            // NPC cleared from bowl — purchase finalized, customer departed.
            if (stateMachine.CurrentState is ExitSatisfiedState) return;
            patience?.PauseDecay();
            stateMachine.TransitionTo<ExitSatisfiedState>();
        }
    }
}
