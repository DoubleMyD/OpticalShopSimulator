using System.Linq;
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

            if (m_fsm.AssignedStation != null)
                m_fsm.TransitionTo<NavigateToStationState>();
            else
                m_fsm.TransitionTo<ExitAngryState>();
        }
    }

    public class NavigateToStationState : CustomerState
    {
        public override void Enter()
        {
            visuals?.SetWalking(true);
            patience.PauseDecay();


            if (m_fsm.AssignedStation != null)
            {
                Transform approachPoint = m_fsm.AssignedStation.GetApproachPoint();
                navigator.MoveTo(approachPoint.position, approachPoint.rotation);
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                visuals.SetWalking(false);
                patience.ResumeDecay();
                m_fsm.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class WaitAtStationState : CustomerState
    {
        private StationComponent subscribedStation;

        public override void Enter()
        {
            patience?.StartDecay();
            subscribedStation = m_fsm.AssignedStation;


            if (subscribedStation == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            visuals?.SetPose(m_fsm.AssignedStation.WaitPose);


            bool isSeated = m_fsm.AssignedStation.WaitPose == StationPose.Sitting;
            patience?.SetPosture(isSeated);

            subscribedStation.OnMinigameStarted += OnMinigameStarted;
            subscribedStation.OnInteractionFinished += OnBowlCompleted;

            m_fsm.AssignedStation.NotifyCustomerArrived(customerObj);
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
            subscribedStation.HandleCustomerRequest(m_fsm.Request);
            patience.PauseDecay();
            m_fsm.TransitionTo<WaitMinigameEndState>();
        }

        private void OnBowlCompleted(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.PauseDecay();
                patience.ResetPatience();
                m_fsm.TransitionTo<QueueState>();
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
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
            subscribedStation = m_fsm.AssignedStation;


            if (subscribedStation == null)
            {
                patience.ResumeDecay();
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
        }

        private void OnInteractionFinished(bool success)
        {
            if (success)
            {
                m_fsm.HasCompletedEyeExam = true;

                if (m_fsm.Request.Type == RequestType.FrameSale)
                {
                    // Route back to the desk they reserved!
                    if (m_fsm.ReservedDesk != null)
                    {
                        // Re-assign them to their reserved desk
                        m_fsm.SetAssignedStation(m_fsm.ReservedDesk);
                        m_fsm.TransitionTo<NavigateToStationState>();
                    }
                    else
                    {
                        // Fallback in case something went wrong
                        m_fsm.TransitionTo<QueueState>();
                    }
                }
                else if (m_fsm.Request.Type == RequestType.EyeExam)
                {
                    // If it was just an eye exam, they are done. Route to exit.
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

    public class QueueState : CustomerState
    {
        public override void Enter()
        {
            // 1. Get the current assigned desk (where they just checked in)
            var deskStation = m_fsm.AssignedStation as CustomerDeskStation;
            if (deskStation == null)
            {
                m_fsm.TransitionTo<ExitSatisfiedState>(); // Fallback if no desk is assigned
                return;
            }

            // 2. Look for an available lobby chair
            var availableChair = StationRegistry.Instance.GetAvailableStationsOfType<Blocks.Gameplay.Stations.LobbyChair.LobbyChairStation>().FirstOrDefault();

            if (availableChair != null)
            {
                // Reserve the chair so no one else takes it
                availableChair.TryReserve();

                // Assign the chair as their CURRENT station, but keep their reserved desk
                m_fsm.ReserveDesk(deskStation);
                m_fsm.SetAssignedStation(availableChair);

                m_fsm.TransitionTo<QueueAtLobbyChairState>();
            }
            else
            {
                // Fallback to standing in the normal queue line
                m_fsm.TransitionTo<QueueAtStationState>();
            }

        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            if (m_fsm.ReservedDesk != null)
            {
                m_fsm.ReservedDesk.ReleaseStation();
                m_fsm.ClearReservedDesk();
            }

            if (m_fsm.AssignedStation != null)
            {
                m_fsm.AssignedStation.ReleaseStation();
                m_fsm.SetAssignedStation(null);
            }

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

    public class QueueAtStationState : CustomerState
    {
        private IQueueableStation m_queueStation;
        private int m_myQueuePos = -1;
        private float m_navStartTime;
        private const float NAV_TIMEOUT = 2.5f;
        private bool m_hasReachedQueueSlot;

        public override void Enter()
        {
            m_queueStation = m_fsm.AssignedStation as IQueueableStation;
            if (m_queueStation == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            patience?.PauseDecay();
            m_hasReachedQueueSlot = false;
            m_navStartTime = Time.time;
            m_myQueuePos = m_queueStation.EnqueueNPC(customerObj);


            WalkToQueuePosition();
            m_queueStation.OnStationAvailableForQueuedNPC += OnStationAvailable;
        }

        private void WalkToQueuePosition()
        {
            Vector3 queuePos = m_queueStation.ComputeNextQueuePosition();
            if (queuePos == Vector3.zero) return;


            visuals?.SetWalking(true);
            navigator.MoveTo(queuePos, m_fsm.AssignedStation.transform.rotation);
        }

        public override void Exit()
        {
            if (m_queueStation != null && m_myQueuePos > 0 && !m_fsm.IsDispatchedFromQueue)
                m_queueStation.RemoveFromQueue(customerObj);
            if (m_queueStation != null)
                m_queueStation.OnStationAvailableForQueuedNPC -= OnStationAvailable;
        }

        private void OnStationAvailable(GameObject npc)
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

            int newPos = m_queueStation.GetQueuePosition(customerObj);
            if (newPos > 0)
            {
                Vector3 queuePos = m_queueStation.ComputeQueuePositionForIndex(newPos - 1);
                visuals?.SetWalking(true);
                navigator.MoveTo(queuePos, m_fsm.AssignedStation.transform.rotation);
            }
        }

        public override void Update()
        {
            if (m_myQueuePos == -1) return;

            if (m_queueStation != null && m_queueStation.GetQueuePosition(customerObj) == -1 && !m_fsm.IsDispatchedFromQueue)
            {
                m_fsm.TransitionTo<ExitAngryState>();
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
            m_fsm.ReleaseAssignedStation();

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