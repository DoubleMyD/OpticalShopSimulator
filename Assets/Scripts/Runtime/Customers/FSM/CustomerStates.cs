using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Customers.Events;
using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public class SpawnState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(false);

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

    public class NavigateToStationState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(true);


            if (stateMachine.AssignedStation != null)
            {
                navigator.MoveTo(stateMachine.AssignedStation.GetApproachPoint().position);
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
                stateMachine.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class WaitAtStationState : CustomerState
    {
        private StationComponent subscribedStation;

        public override void Enter()
        {
            subscribedStation = stateMachine.AssignedStation; //[cite: 4]
            if (subscribedStation == null)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            if (visuals != null)
            {
                // Apply whatever pose the station requires (Sitting, Standing, etc.)
                visuals.SetPose(stateMachine.AssignedStation.WaitPose);
            }

            // Snap to wait point

            customerObj.transform.position = stateMachine.AssignedStation.GetWaitPoint().position;
            customerObj.transform.rotation = stateMachine.AssignedStation.GetWaitPoint().rotation;

            // Restore patience and notify station
            patience.ResetPatience();
            stateMachine.AssignedStation.NotifyCustomerArrived(customerObj);

            // Wait for player to trigger interact
            subscribedStation.OnInteractionFinished += OnInteractionFinished;
        }

        public override void Exit()
        {
            if (subscribedStation != null)
            {
                subscribedStation.OnInteractionFinished -= OnInteractionFinished;
                subscribedStation = null;
            }
        }

        private void OnInteractionFinished(bool wasSuccessful)
        {
            if (wasSuccessful)
                stateMachine.TransitionTo<QueueState>();
            else
            {
                // Minigame cancelled mid-session, stay in WaitAtStationState (patience resumes implicitly since we don't leave state)
                patience.ResumeDecay();
            }
        }
    }

    public class QueueState : CustomerState
    {
        public override void Enter()
        {
            // Free the station
            if (stateMachine.AssignedStation != null)
            {
                stateMachine.AssignedStation.ReleaseStation();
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

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            if (stateMachine.AssignedStation != null) stateMachine.AssignedStation.ReleaseStation();

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }
            // TODO: Add reputation, process payment here

            navigator.MoveTo(new Vector3(0, 0, -10f)); // Mock door position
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

    public class ExitAngryState : CustomerState
    {
        public override void Enter()
        {
            if (stateMachine.AssignedStation != null) stateMachine.AssignedStation.ReleaseStation();

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }
            // TODO: Subtract reputation here

            navigator.MoveTo(new Vector3(0, 0, -10f)); // Mock door position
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
