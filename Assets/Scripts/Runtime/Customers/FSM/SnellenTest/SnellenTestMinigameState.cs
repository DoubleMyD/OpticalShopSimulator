using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public class SnellenTestMinigameState : StationCustomerState
    {
        private bool arrived = false;
        private const float CHAIR_SLIDE_DURATION = 1f;

        protected override void OnNoStationAssigned()
        {
            Debug.LogError("[SnellenTestMinigameState] No assigned station, going to exit");
            base.OnNoStationAssigned();
        }

        protected override void OnStationBound(StationComponent station)
        {
            arrived = false;
            Transform targetPoint = station.GetWaitMinigamePoint();
            navigator.SmoothMoveToTarget(targetPoint, CHAIR_SLIDE_DURATION, () => visuals?.SetPose(station.WaitMinigamePose));
        }

        protected override void OnStationUnbound(StationComponent station)
        {
            patience.ResumeDecay();
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination() && !arrived && SubscribedStation != null)
            {
                visuals.SetPose(SubscribedStation.WaitMinigamePose);
                arrived = true;
            }
            if (patience.IsDepleted)
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        protected override void OnInteractionFinished(bool success)
        {
            Debug.Log("[SnellenTestMinigameState.OnInteractionFinished] success=" + success + " requestType=" + m_fsm.Request.Type + " ReservedDesk=" + (m_fsm.ReservedDesk != null));
            Debug.Log("[SnellenTestMinigameState] MeasuredOD.Sphere=" + m_fsm.Request.MeasuredOD.Sphere + " MeasuredOD.Cylinder=" + m_fsm.Request.MeasuredOD.Cylinder + " Axis=" + m_fsm.Request.MeasuredOD.Axis);
            Debug.Log("[SnellenTestMinigameState] MeasuredOS.Sphere=" + m_fsm.Request.MeasuredOS.Sphere + " MeasuredOS.Cylinder=" + m_fsm.Request.MeasuredOS.Cylinder + " Axis=" + m_fsm.Request.MeasuredOS.Axis);
            Debug.Log("[SnellenTestMinigameState] TargetOD.Sphere=" + m_fsm.Request.TargetOD.Sphere + " TargetOD.Cylinder=" + m_fsm.Request.TargetOD.Cylinder + " Axis=" + m_fsm.Request.TargetOD.Axis);
            Debug.Log("[SnellenTestMinigameState] TargetOS.Sphere=" + m_fsm.Request.TargetOS.Sphere + " TargetOS.Cylinder=" + m_fsm.Request.TargetOS.Cylinder + " Axis=" + m_fsm.Request.TargetOS.Axis);

            if (success)
            {
                // Use FSM-side validated method instead of direct property set
                m_fsm.MarkSnellenTestCompleted();
                Debug.Log("[SnellenTestMinigameState] Marked eye exam complete. MeasuredOD=" + m_fsm.Request.MeasuredOD.Sphere + " MeasuredOS=" + m_fsm.Request.MeasuredOS.Sphere);

                if (m_fsm.Request.Type == RequestType.FrameSale)
                {
                    if (m_fsm.ReservedDesk != null)
                    {
                        Debug.Log("[SnellenTestMinigameState] Returning to reserved desk");
                        // Use FSM dispatch — handles exit/enter sequencing for reserved desk return
                        m_fsm.ReturnToDeskOrFallback(null, null);
                        return;
                    }
                    else
                    {
                        Debug.Log("[SnellenTestMinigameState] No reserved desk, going to queue");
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