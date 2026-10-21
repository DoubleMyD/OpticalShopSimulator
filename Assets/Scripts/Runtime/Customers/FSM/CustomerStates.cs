using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Queue;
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

            Debug.Log("[WaitAtStationState] OnMinigameStarted with station type: " + subscribedStation.Type.ToString());

            switch (subscribedStation.Type)
            {
                case StationType.SnellenTest:
                    m_fsm.TransitionTo<SnellenTestMinigameState>();
                    break;
                // case StationType.CustomerDesk:
                //     m_fsm.TransitionTo<CustomerDeskWaitState>();
                //     break;
                // case StationType.RepairWorkbench:
                //     m_fsm.TransitionTo<RepairWorkbenchWaitState>();
                //     break;
                default:
                    m_fsm.TransitionTo<WaitMinigameEndState>();
                    break;
            }
        }

        private void OnBowlCompleted(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience.PauseDecay();
                patience.ResetPatience();
                m_fsm.TransitionTo<ExitSatisfiedState>();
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

    public class QueueState : CustomerState
    {
        public override void Enter()
        {
            // The currently assigned station must be a queueable desk
            var queueableDesk = m_fsm.AssignedStation as IQueueableStation;
            if (queueableDesk == null)
            {
                m_fsm.TransitionTo<ExitSatisfiedState>();
                return;
            }

            // Request a slot — the queue will pick seated or standing automatically
            var slot = queueableDesk.JoinQueue(customerObj);
            if (slot == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // If it's a seated slot, use the dedicated lobby chair state
            if (slot is SeatedQueueSlot seatedSlot)
            {
                // Reserve desk so the NPC can return after sitting
                m_fsm.ReserveDesk(m_fsm.AssignedStation);
                m_fsm.AssignQueueSlot(slot);
                m_fsm.TransitionTo<QueueAtLobbyChairState>();
            }
            else
            {
                m_fsm.AssignQueueSlot(slot);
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
                var reserved = m_fsm.ReservedDesk;
                m_fsm.ClearReservedDesk();
                if (reserved != m_fsm.AssignedStation)
                {
                    reserved.ReleaseStation();
                }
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

    /// <summary>
    /// Waits in a standing physical queue line behind the desk.
    /// Uses <see cref="IQueueSlot.OnTurnReady"/> (wired via <see cref="CustomerStateMachine.AssignQueueSlot"/>)
    /// to self-transition when the desk is free — no direct dependency on the desk or queue internals.
    /// </summary>
    public class QueueAtStationState : CustomerState
    {
        private IQueueableStation m_queueStation;
        private IQueueSlot m_slot;
        private float m_navStartTime;
        private const float NAV_TIMEOUT = 2.5f;
        private bool m_hasReachedQueueSlot;

        public override void Enter()
        {
            m_queueStation = m_fsm.AssignedStation as IQueueableStation;
            m_slot = m_fsm.ActiveQueueSlot;

            if (m_queueStation == null || m_slot == null)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            patience?.PauseDecay();
            m_hasReachedQueueSlot = false;
            m_navStartTime = Time.time;

            WalkToSlotPosition();
        }

        private void WalkToSlotPosition()
        {
            Vector3 pos = m_slot.GetWaitPosition();
            if (pos == Vector3.zero) return;

            visuals?.SetWalking(true);
            navigator.MoveTo(pos, m_fsm.AssignedStation.transform.rotation);
        }

        public override void Exit()
        {
            // If we are leaving the queue without being dispatched (e.g., angry exit),
            // tell the queue to remove us and release our slot.
            if (m_queueStation != null)
                m_queueStation.LeaveQueue(customerObj);

            // Detach from the slot event (slot may already be released, but detach is safe)
            m_fsm.ReleaseQueueSlot();
        }

        public override void Update()
        {
            if (m_slot == null) return;

            if (!m_hasReachedQueueSlot &&
                (navigator.HasReachedDestination() || Time.time - m_navStartTime > NAV_TIMEOUT))
            {
                MarkSlotReached();
            }
        }

        private void MarkSlotReached()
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
            // Release reserved desk so it accepts a new customer (matching ExitSatisfiedState behavior)
            if (m_fsm.ReservedDesk != null)
            {
                var reserved = m_fsm.ReservedDesk;
                m_fsm.ClearReservedDesk();
                if (reserved != m_fsm.AssignedStation)
                {
                    reserved.ReleaseStation();
                }
            }

            m_fsm.ReleaseQueueSlot();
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