using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Unity.VisualScripting;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>Why: initial validation state. Ensures station assignment exists before starting movement. Transitions to navigation on next frame.</summary>
    public class SpawnState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(false);
            patience?.PauseDecay(); // Freeze patience — don't drain until reaching station or entering queue

            if (stateMachine.AssignedStation != null)
            {
                stateMachine.TransitionTo<NavigateToStationState>();
            }
            else
            {
                // If no station assigned (shouldn't happen unless full), leave angry
                stateMachine.TransitionTo<ExitAngryState>();
            }
        }
    }

    /// <summary>Why: transfers control to the NavMesh agent. Once reached, NPC is at the correct station and transitions to waiting.</summary>
    public class NavigateToStationState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(true);

            patience.PauseDecay();
            if (stateMachine.AssignedStation != null)
            {
                Transform approachPoint = stateMachine.AssignedStation.GetApproachPoint();
                navigator.MoveTo(approachPoint.position, approachPoint.rotation);
            }
            else
            {
                stateMachine.TransitionTo<ExitAngryState>();
            }
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                patience.ResumeDecay();
                stateMachine.TransitionTo<WaitAtStationState>();
            }
        }
    }

    /// <summary>Why: NPC has arrived at the station and is standing with full patience, waiting for player interaction. Hands off to WaitMinigameEndState when minigame starts. Re-enters on cancel with fresh patience reset.</summary>
    public class WaitAtStationState : CustomerState
    {
        private StationComponent subscribedStation;

        public override void Enter()
        {
            patience?.StartDecay(); // Start draining when customer reaches station (direct-desk path)

            subscribedStation = stateMachine.AssignedStation;
            if (subscribedStation == null)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            if (visuals != null)
            {
                visuals.SetPose(stateMachine.AssignedStation.WaitPose);
            }

            stateMachine.AssignedStation.NotifyCustomerArrived(customerObj);

            subscribedStation.OnMinigameStarted += OnMinigameStarted;
            // Listen for bowl auto-purchase completion (FrameSale/AccessoryPurchase with stock)
            subscribedStation.OnInteractionFinished += OnBowlCompleted;
        }

        public override void Exit()
        {
            if (subscribedStation != null)
            {
                subscribedStation.OnMinigameStarted -= OnMinigameStarted;
                subscribedStation.OnInteractionFinished -= OnBowlCompleted;
                subscribedStation = null;
            }
        }

        /// <summary>Why: player triggered interaction — transition to the state that owns minigame-wait (patience paused). Hands off request data to the station.</summary>
        private void OnMinigameStarted()
        {
            // Pass request data to the station so it can prepare its session
            subscribedStation.HandleCustomerRequest(stateMachine.Request);

            patience.PauseDecay();
            stateMachine.TransitionTo<WaitMinigameEndState>();
        }

        /// <summary>Why: bowl auto-purchase succeeded — reset patience (reward), transition to post-interaction queue.</summary>
        private void OnBowlCompleted(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.PauseDecay();
                patience.ResetPatience(); // Full patience reward for completed visit
                stateMachine.TransitionTo<QueueState>();
            }
            else
            {
                stateMachine.TransitionTo<ExitAngryState>();
            }
        }
    }

    /// <summary>Why: separate from WaitAtStation because patience semantics differ — decay is paused during player-controlled minigame. Owns the full pause/resume lifecycle and success/cancel transitions.</summary>
    public class WaitMinigameEndState : CustomerState
    {
        private bool arrived = false;
        private StationComponent subscribedStation;

        public override void Enter()
        {
            // Patience must not drain while player controls the pace
            patience.PauseDecay();

            subscribedStation = stateMachine.AssignedStation;
            if (subscribedStation == null)
            {
                patience.ResumeDecay();
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            Transform targetPoint = stateMachine.AssignedStation.GetWaitMinigamePoint();

            // Smoothly slide/rotate into the chair over 0.3 seconds instead of teleporting
            navigator.SmoothMoveToTarget(targetPoint, 1f, () =>
            {
                if (visuals != null)
                {
                    visuals.SetPose(stateMachine.AssignedStation.WaitMinigamePose);
                }
            });

            // Listen for minigame completion (success or cancel)

            subscribedStation.OnInteractionFinished += OnInteractionFinished;
        }

        public override void Exit()
        {
            // Always restore decay when leaving, regardless of outcome
            patience.ResumeDecay();
            if (subscribedStation != null)
            {
                subscribedStation.OnInteractionFinished -= OnInteractionFinished;
                subscribedStation = null;
            }
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination() && !arrived)
            {
                visuals.SetPose(stateMachine.AssignedStation.WaitMinigamePose);
                arrived = true;
            }

        }

        /// <summary>Why: success → full patience restore (reward). Cancel → resume decay from current value (no free-reset exploit).</summary>
        private void OnInteractionFinished(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.ResetPatience();
                stateMachine.TransitionTo<QueueState>();
            }
            else
            {
                patience.ResumeDecay();
                stateMachine.TransitionTo<WaitAtStationState>();
            }
        }
    }

    /// <summary>Why: post-interaction waiting area before departure. Reclaims station reservation, moves NPC to queue point. Purely transitional.</summary>
    public class QueueState : CustomerState
    {
        public override void Enter()
        {
            // Free the station
            if (stateMachine.AssignedStation != null)
            {
                if (stateMachine.AssignedStation.IsOccupiedBy(customerObj))
                {
                    stateMachine.AssignedStation.ReleaseStation();
                }
                stateMachine.SetAssignedStation(null); // Clear it so it isn't released again
            }

            if (visuals != null)
            {
                visuals.SetPose(StationPose.Walking);
            }

            if (stateMachine.QueuePoint != null)
            {
                navigator.MoveTo(stateMachine.QueuePoint.position);
            }
            else
            {
                // Fallback
                stateMachine.TransitionTo<ExitSatisfiedState>();
            }
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                if (visuals != null) visuals.SetWalking(false);
                // The actual queue logic is out of scope. We'll transition to ExitSatisfied for now to complete loop.
                stateMachine.TransitionTo<ExitSatisfiedState>();
            }
        }
    }

    /// <summary>Why: NPC completed its visit successfully. Rewards patience, plays happy reaction, walks to exit and returns to pool.</summary>
    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            if (stateMachine.AssignedStation != null)

            {
                if (stateMachine.AssignedStation.IsOccupiedBy(customerObj))
                {
                    stateMachine.AssignedStation.ReleaseStation();
                }
                stateMachine.SetAssignedStation(null); // Clear it so it isn't released again
            }

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }
            // TODO: Add reputation, process payment here

            navigator.MoveTo(CustomerManager.Instance.DespawnPoint.position); // Mock door position
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                if (CustomerManager.Instance != null)
                    CustomerManager.Instance.ReturnToPool(customerObj);
                else
                    GameObject.Destroy(customerObj);
            }
        }
    }

    /// <summary>Why: NPC is waiting at desk queue. Patience decays normally. Transitions to WaitAtStationState when desk opens.</summary>
    public class QueueAtDeskState : CustomerState
    {
        private CustomerDeskStation m_deskStation;
        private int m_myQueuePos = -1;
        private float m_navStartTime;
        private const float NAV_TIMEOUT = 2.5f;
        private bool m_hasReachedQueueSlot;

        public override void Enter()
        {
            m_deskStation = stateMachine.AssignedStation as CustomerDeskStation;
            if (m_deskStation == null)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            patience?.PauseDecay(); // Freeze patience while walking to the queue slot
            m_hasReachedQueueSlot = false;
            m_navStartTime = Time.time;

            m_myQueuePos = m_deskStation.EnqueueNPC(customerObj);

            WalkToQueuePosition();

            m_deskStation.OnDeskAvailableForQueuedNPC += OnDeskAvailable;
        }

        private void WalkToQueuePosition()
        {
            Vector3 queuePos = m_deskStation.ComputeNextQueuePosition();
            if (queuePos != Vector3.zero)
            {
                visuals?.SetWalking(true);
                navigator.MoveTo(queuePos, m_deskStation.transform.rotation);
            }
        }

        public override void Exit()
        {
            if (m_deskStation != null && m_myQueuePos > 0 && !stateMachine.IsDispatchedFromQueue)
                m_deskStation.RemoveFromQueue(customerObj);
            if (m_deskStation != null)
                m_deskStation.OnDeskAvailableForQueuedNPC -= OnDeskAvailable;
        }

        private void OnDeskAvailable(GameObject npc)
        {
            if (npc == customerObj)
            {
                // Desk is now mine — transition to waiting at the bowl
                patience?.ResetPatience();
                patience?.PauseDecay();
            }
            else if (npc == null && m_myQueuePos > 0)
            {
                // Queue shifted — pause decay while stepping forward
                patience?.PauseDecay();
                m_hasReachedQueueSlot = false;
                m_navStartTime = Time.time;

                int newPos = m_deskStation.GetQueuePosition(customerObj);
                if (newPos > 0)
                {
                    Vector3 queuePos = m_deskStation.ComputeQueuePositionForIndex(newPos - 1);
                    visuals?.SetWalking(true);
                    navigator.MoveTo(queuePos, m_deskStation.transform.rotation);
                }
            }
        }

        public override void Update()
        {
            if (m_myQueuePos == -1) return;

            if (m_deskStation != null)
            {
                int pos = m_deskStation.GetQueuePosition(customerObj);
                if (pos == -1) // No longer in queue — desk taken by new customer before we could take it
                {
                    stateMachine.TransitionTo<ExitAngryState>();
                    return;
                }
            }

            // Start patience decay ONLY when the NPC physically arrives at its queue slot
            if (!m_hasReachedQueueSlot)
            {
                if (navigator.HasReachedDestination() || Time.time - m_navStartTime > NAV_TIMEOUT)
                {
                    m_hasReachedQueueSlot = true;
                    visuals?.SetWalking(false);
                    visuals?.SetPose(StationPose.Standing);
                    patience?.StartDecay();
                }

            }
        }
    }

    /// <summary>Why: patience depleted at any point triggers this emergency exit. NPC abandons the queue, plays angry reaction, and returns to pool.</summary>
    public class ExitAngryState : CustomerState
    {
        public override void Enter()
        {
            base.Enter();
            if (stateMachine.AssignedStation != null)

            {
                if (stateMachine.AssignedStation.IsOccupiedBy(customerObj))
                {
                    stateMachine.AssignedStation.ReleaseStation();
                }
                stateMachine.SetAssignedStation(null); // Clear it so it isn't released again
            }

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }
            // TODO: Subtract reputation here

            navigator.MoveTo(CustomerManager.Instance.DespawnPoint.position); // Mock door position
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                if (CustomerManager.Instance != null)
                    CustomerManager.Instance.ReturnToPool(customerObj);
                else
                    GameObject.Destroy(customerObj);
            }
        }
    }
}
