using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public class SnellenTestMinigameState : CustomerState
    {
        private bool arrived = false;
        private SnellenTestStation subscribedStation;
        private const float CHAIR_SLIDE_DURATION = 1f;

        public override void Enter()
        {
            subscribedStation = m_fsm.AssignedStation as SnellenTestStation;

            if (subscribedStation == null)
            {
                Debug.LogError("[SnellenTestMinigameState] No assigned station, going to exit");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            Transform targetPoint = m_fsm.AssignedStation.GetWaitMinigamePoint();
            navigator.SmoothMoveToTarget(targetPoint, CHAIR_SLIDE_DURATION, () => visuals?.SetPose(m_fsm.AssignedStation.WaitMinigamePose));
            subscribedStation.OnInteractionFinished += OnInteractionFinished;
        }

        public override void Exit()
        {
            patience.ResumeDecay();
            if (subscribedStation == null) return;
            subscribedStation.OnInteractionFinished -= OnInteractionFinished;
            subscribedStation = null;
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination() && !arrived)
            {
                visuals.SetPose(m_fsm.AssignedStation.WaitMinigamePose);
                arrived = true;
            }
            if (patience.IsDepleted)
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        private void OnInteractionFinished(bool success)
        {
            if (success)
            {
                // Use FSM-side validated method instead of direct property set
                m_fsm.MarkSnellenTestCompleted();

                if (m_fsm.Request.Type == RequestType.FrameSale)
                {
                    if (m_fsm.ReservedDesk != null)
                    {
                        // Use FSM dispatch — handles exit/enter sequencing for reserved desk return
                        m_fsm.ReturnToDeskOrFallback(null, null);
                        return;
                    }
                    else
                    {
                        m_fsm.TransitionTo<QueueState>();
                    }
                }
                else if (m_fsm.Request.Type == RequestType.SnellenTest)
                {
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                }
            }
            else
            {
                patience.ResumeDecay();
                m_fsm.TransitionTo<WaitAtStationState>();
            }
        }
    }
}