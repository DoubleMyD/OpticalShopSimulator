using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public class SpawnState : CustomerState
    {
        public override void Enter()
        {
            visuals?.SetWalking(false);
            patience?.PauseDecay();

            if (stateMachine.AssignedStation != null)
                stateMachine.TransitionTo<NavigateToStationState>();
            else
                stateMachine.TransitionTo<ExitAngryState>();
        }
    }

    public class NavigateToStationState : CustomerState
    {
        public override void Enter()
        {
            visuals?.SetWalking(true);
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
                visuals.SetWalking(false);
                patience.ResumeDecay();
                stateMachine.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class WaitAtStationState : CustomerState
    {
        private StationComponent subscribedStation;

        public override void Enter()
        {
            patience?.StartDecay();
            subscribedStation = stateMachine.AssignedStation;


            if (subscribedStation == null)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            visuals?.SetPose(stateMachine.AssignedStation.WaitPose);


            bool isSeated = stateMachine.AssignedStation.WaitPose == StationPose.Sitting;
            patience?.SetPosture(isSeated);

            subscribedStation.OnMinigameStarted += OnMinigameStarted;
            subscribedStation.OnInteractionFinished += OnBowlCompleted;

            stateMachine.AssignedStation.NotifyCustomerArrived(customerObj);
        }

        public override void Exit()
        {
            if (subscribedStation == null) return;
            subscribedStation.OnMinigameStarted -= OnMinigameStarted;
            subscribedStation.OnInteractionFinished -= OnBowlCompleted;
            subscribedStation = null;
        }

        private void OnMinigameStarted()
        {
            subscribedStation.HandleCustomerRequest(stateMachine.Request);
            patience.PauseDecay();
            stateMachine.TransitionTo<WaitMinigameEndState>();
        }

        private void OnBowlCompleted(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.PauseDecay();
                patience.ResetPatience();
                stateMachine.TransitionTo<QueueState>();
            }
            else
            {
                stateMachine.TransitionTo<ExitAngryState>();
            }
        }
    }

    public class WaitMinigameEndState : CustomerState
    {
        private bool arrived = false;
        private StationComponent subscribedStation;
        private const float CHAIR_SLIDE_DURATION = 1f;

        public override void Enter()
        {
            patience.PauseDecay();
            subscribedStation = stateMachine.AssignedStation;


            if (subscribedStation == null)
            {
                patience.ResumeDecay();
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            Transform targetPoint = stateMachine.AssignedStation.GetWaitMinigamePoint();
            navigator.SmoothMoveToTarget(targetPoint, CHAIR_SLIDE_DURATION, () => visuals?.SetPose(stateMachine.AssignedStation.WaitMinigamePose));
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
                visuals.SetPose(stateMachine.AssignedStation.WaitMinigamePose);
                arrived = true;
            }
        }

        private void OnInteractionFinished(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.ResetPatience();
                stateMachine.TransitionTo<QueueState>();
                //FIX MEEEEE: WHEN exma chari station end successfull it goes into queeu state, which is wrong
            }
            else
            {
                patience.ResumeDecay();
                stateMachine.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class QueueState : CustomerState
    {
        public override void Enter()
        {
            stateMachine.ReleaseAssignedStation();
            visuals?.SetPose(StationPose.Walking);

            if (stateMachine.QueuePoint != null)
                navigator.MoveTo(stateMachine.QueuePoint.position);
            else
                stateMachine.TransitionTo<ExitSatisfiedState>();
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                visuals?.SetWalking(false);
                stateMachine.TransitionTo<ExitSatisfiedState>();
            }
        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            stateMachine.ReleaseAssignedStation();
            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }
            navigator.MoveTo(CustomerManager.Instance.DespawnPoint.position);
        }

        public override void Update()
        {
            if (!navigator.HasReachedDestination()) return;


            if (CustomerManager.Instance != null) CustomerManager.Instance.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }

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

            patience?.PauseDecay();
            m_hasReachedQueueSlot = false;
            m_navStartTime = Time.time;
            m_myQueuePos = m_deskStation.EnqueueNPC(customerObj);


            WalkToQueuePosition();
            m_deskStation.OnDeskAvailableForQueuedNPC += OnDeskAvailable;
        }

        private void WalkToQueuePosition()
        {
            Vector3 queuePos = m_deskStation.ComputeNextQueuePosition();
            if (queuePos == Vector3.zero) return;


            visuals?.SetWalking(true);
            navigator.MoveTo(queuePos, m_deskStation.transform.rotation);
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
                patience?.ResetPatience();
                patience?.PauseDecay();
            }
            else if (npc == null && m_myQueuePos > 0)
            {
                ShiftForwardInQueue();
            }
        }

        private void ShiftForwardInQueue()
        {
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

        public override void Update()
        {
            if (m_myQueuePos == -1) return;

            if (m_deskStation != null && m_deskStation.GetQueuePosition(customerObj) == -1 && !stateMachine.IsDispatchedFromQueue)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            if (!m_hasReachedQueueSlot && (navigator.HasReachedDestination() || Time.time - m_navStartTime > NAV_TIMEOUT))
            {
                MarkQueueSlotReached();
            }
        }

        private void MarkQueueSlotReached()
        {
            m_hasReachedQueueSlot = true;
            visuals?.SetWalking(false);
            visuals?.SetPose(StationPose.Standing);
            patience?.SetPosture(false);
            patience?.StartDecay();
        }
    }

    public class ExitAngryState : CustomerState
    {
        private const float ANGRY_EXIT_XP_PENALTY = -5f;

        public override void Enter()
        {
            base.Enter();
            stateMachine.ReleaseAssignedStation();

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }

            EconomyManager.Instance?.AddReputationXP(ANGRY_EXIT_XP_PENALTY);
            navigator.MoveTo(CustomerManager.Instance.DespawnPoint.position);
        }

        public override void Update()
        {
            if (!navigator.HasReachedDestination()) return;


            if (CustomerManager.Instance != null) CustomerManager.Instance.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }
}