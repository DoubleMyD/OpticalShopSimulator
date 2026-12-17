using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Optical customers wait here after returning from the exam chair while lenses are cut on the Lens Cutter.
    /// GDD Section 6:
    /// - Seated patience decays at 1.0 u/s (with active modifiers), EXCEPT it freezes at 0 u/s whenever
    ///   the player is actively operating the Lens Cutter Machine, and resumes upon exit.
    /// </summary>
    public class WaitingForGlassesState : StationCustomerState
    {
        private bool m_arrived;
        private bool m_subscribedToCutter;

        protected override void OnStationBound(StationComponent station)
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.WaitingForGlasses);
            patience?.SetPosture(true);
            SyncCutterFreezeState(GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsLensCutterOperating);
            SubscribeToCutterState();
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            m_arrived = false;

            workflow?.StartClosingTimeGraceMonitor();
            station.NotifyCustomerArrived(customerObj);
        }

        public override void Exit()
        {
            UnsubscribeFromCutterState();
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
            UnsubscribeFromCutterState();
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

        private void SubscribeToCutterState()
        {
            if (m_subscribedToCutter) return;
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null) return;

            gcr.OnLensCutterOperationStateChanged += HandleCutterOperationChanged;
            m_subscribedToCutter = true;
        }

        private void UnsubscribeFromCutterState()
        {
            if (!m_subscribedToCutter) return;
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null)
            {
                gcr.OnLensCutterOperationStateChanged -= HandleCutterOperationChanged;
            }
            m_subscribedToCutter = false;
        }

        private void HandleCutterOperationChanged(bool isOperating)
        {
            SyncCutterFreezeState(isOperating);
        }

        private void SyncCutterFreezeState(bool isCutterOperating)
        {
            if (patience == null) return;
            if (isCutterOperating)
                patience.PauseDecay();
            else
                patience.ResumeDecay();
        }
    }
}


