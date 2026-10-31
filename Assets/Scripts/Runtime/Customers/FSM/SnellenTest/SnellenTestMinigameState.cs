using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Abstract base state for any station minigame interaction (Snellen Eye Test, Repair Workbench, etc.).
    /// Encapsulates smooth movement into the station chair/slot, visual pose alignment,
    /// attention budget / patience monitoring, and clean interaction termination.
    /// </summary>
    public abstract class BaseMinigameCustomerState : StationCustomerState
    {
        protected bool m_hasArrived;
        protected virtual float TransitionDuration => 1f;

        protected override void OnNoStationAssigned()
        {
            Debug.LogError($"[{GetType().Name}] No assigned station, transitioning to angry exit.");
            base.OnNoStationAssigned();
        }

        protected override void OnStationBound(StationComponent station)
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.InMinigame);
            m_hasArrived = false;

            Transform targetPoint = station.GetWaitMinigamePoint();
            if (targetPoint != null && navigator != null)
            {
                navigator.SmoothMoveToTarget(targetPoint, TransitionDuration, () =>
                {
                    visuals?.SetPose(station.WaitMinigamePose);
                });
            }
            else
            {
                visuals?.SetPose(station.WaitMinigamePose);
                m_hasArrived = true;
            }
        }

        protected override void OnStationUnbound(StationComponent station)
        {
            patience?.ResumeDecay();
        }

        public override void Update()
        {
            if (!m_hasArrived && navigator != null && navigator.HasReachedDestination() && SubscribedStation != null)
            {
                visuals?.SetPose(SubscribedStation.WaitMinigamePose);
                m_hasArrived = true;
            }

            // GDD Section 6, 7 & Decision D8/D13: Patience / attention drains in real time during minigames
            if (patience != null && patience.IsDepleted)
            {
                workflow?.HandlePatienceDepleted();
            }
        }
    }

    /// <summary>
    /// Active state while customer is undergoing the Snellen Eye Test in the exam chair.
    /// Handles chair slide animation, attention budget (patience drain in real time per GDD D8/D13),
    /// and routing back to desk (FrameSale) or departure (SnellenTest).
    /// </summary>
    public class SnellenTestMinigameState : BaseMinigameCustomerState
    {
        protected override void OnInteractionFinished(bool success)
        {
            if (success)
            {
                workflow?.MarkSnellenTestCompleted();

                if (m_fsm.Request.Type == RequestType.FrameSale)
                {
                    if (m_fsm.ReservedDesk != null)
                    {
                        workflow?.ReturnToDeskOrFallback(null, null);
                    }
                    else
                    {
                        m_fsm.TransitionTo<JoinQueueState>();
                    }
                }
                else if (m_fsm.Request.Type == RequestType.SnellenTest)
                {
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                }
            }
            else
            {
                patience?.ResumeDecay();
                m_fsm.TransitionTo<WaitAtStationState>();
            }
        }
    }

    /// <summary>
    /// Active state while customer is at the Repair Workbench.
    /// GDD Section 7 & Decision D21:
    /// - One attempt per visit.
    /// - Failure: leaves unrepaired, $0 payment, -5 XP.
    /// - Success: $25 fee, +5 XP, leaves satisfied.
    /// - Attention/patience drains in real time during repair minigame.
    /// </summary>
    public class RepairWorkbenchMinigameState : BaseMinigameCustomerState
    {
        protected override void OnInteractionFinished(bool success)
        {
            if (success)
            {
                workflow?.CompleteStationInteraction(true);
            }
            else
            {
                // Failed repair: 1 attempt limit (D21) -> leaves unrepaired (-5 XP)
                workflow?.CompleteStationInteraction(false);
            }
        }
    }

    /// <summary>
    /// Backward-compatible alias for existing inspectors and callers referencing WaitMinigameEndState.
    /// </summary>
    public class WaitMinigameEndState : RepairWorkbenchMinigameState { }
}

