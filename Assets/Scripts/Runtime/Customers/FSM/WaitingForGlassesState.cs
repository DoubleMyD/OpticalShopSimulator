using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Optical customers wait here after returning from the exam chair while lenses are cut on the Lens Cutter.
    /// GDD Section 6:
    /// - Seated patience decays at 1.0 u/s (with active modifiers), EXCEPT it freezes at 0 u/s whenever
    ///   the player is actively operating the Lens Cutter Machine, and resumes upon exit.
    /// - Closing grace 2.0x and 540s forced cutoff are driven by DayCycle / TickCustomerPatienceUseCase.
    /// </summary>
    public class WaitingForGlassesState : StationCustomerState
    {
        private bool m_claimedStation;
        private bool m_startedWalking;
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

            m_claimedStation = false;
            m_startedWalking = false;
            m_arrived = false;

            EnsureAgentOnNavMesh();
            TryClaimStationAndWalk(station);
        }

        public override void Exit()
        {
            UnsubscribeFromCutterState();
            patience?.SetFrozen(false);
            base.Exit();
        }

        public override void Update()
        {
            if (!m_claimedStation)
            {
                TryClaimStationAndWalk(SubscribedStation);
                return;
            }

            if (m_startedWalking && !m_arrived && navigator != null && navigator.HasReachedDestination())
            {
                m_arrived = true;
                visuals?.SetWalking(false);
                visuals?.SetPose(StationPose.Standing);
            }
        }

        protected override void OnStationUnbound(StationComponent station)
        {
            UnsubscribeFromCutterState();
            patience?.SetFrozen(false);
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

        private void TryClaimStationAndWalk(StationComponent station)
        {
            if (station == null)
                return;

            if (station is CustomerDeskStation desk)
            {
                if (!desk.IsOccupiedBy(customerObj))
                {
                    if (desk.IsDeskBusy || !desk.TryReserve(customerObj))
                        return;
                }

                if (m_fsm != null && m_fsm.HasRequest)
                {
                    desk.GetComponent<DeskTransactionManager>()?.SetActiveRequest(m_fsm.Request, m_fsm.CustomerId);
                }
            }

            m_claimedStation = true;
            station.NotifyCustomerArrived(customerObj);

            Transform approach = station.GetApproachPoint();
            if (approach != null && navigator != null)
            {
                var agent = customerObj != null ? customerObj.GetComponent<UnityEngine.AI.NavMeshAgent>() : null;
                if (agent != null && agent.isOnNavMesh)
                {
                    m_startedWalking = true;
                    visuals?.SetWalking(true);
                    navigator.MoveTo(approach.position, approach.rotation);
                    return;
                }
            }

            m_arrived = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
        }

        private void EnsureAgentOnNavMesh()
        {
            if (customerObj == null || navigator == null)
                return;

            navigator.SetEnabled(true);
            var agent = customerObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null && !agent.isOnNavMesh)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(
                        customerObj.transform.position,
                        out UnityEngine.AI.NavMeshHit hit,
                        2.5f,
                        UnityEngine.AI.NavMesh.AllAreas))
                {
                    navigator.WarpTo(hit.position, customerObj.transform.rotation);
                }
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
            patience?.SetFrozen(isCutterOperating);
        }
    }
}