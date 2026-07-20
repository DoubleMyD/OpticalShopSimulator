using Blocks.Gameplay.Customers.Events;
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
        public override void Enter()
        {
            if (stateMachine.AssignedStation == null)
            {
                stateMachine.TransitionTo<ExitAngryState>();
                return;
            }

            if (visuals != null)
            {
                visuals.SetWalking(false);
                if (stateMachine.Animator != null)
                {
                    stateMachine.Animator.SetBool(stateMachine.AssignedStation.GetWaitAnimationTrigger(), true);
                }
            }

            // Snap to wait point

            customerObj.transform.position = stateMachine.AssignedStation.GetWaitPoint().position;
            customerObj.transform.rotation = stateMachine.AssignedStation.GetWaitPoint().rotation;

            // Restore patience and notify station
            patience.ResetPatience();
            stateMachine.AssignedStation.NotifyCustomerArrived(customerObj);

            // Wait for player to trigger interact
            stateMachine.AssignedStation.OnInteractionFinished += OnInteractionFinished;

            // Also listen to the CustomerInteractionEvent in case legacy system uses it

            if (stateMachine.InteractionEvent != null)
            {
                stateMachine.InteractionEvent.RegisterListener(OnLegacyInteractionCompleted);
            }
        }

        public override void Exit()
        {
            if (stateMachine.AssignedStation != null)
            {
                stateMachine.AssignedStation.OnInteractionFinished -= OnInteractionFinished;
            }
            if (stateMachine.InteractionEvent != null)
            {
                stateMachine.InteractionEvent.UnregisterListener(OnLegacyInteractionCompleted);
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

        private void OnLegacyInteractionCompleted(CustomerInteractionPayload payload)
        {
            if (payload.CustomerObj == customerObj)
            {
                OnInteractionFinished(payload.WasSuccessful);
            }
        }
    }

    public class InteractState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(false);
            patience.PauseDecay();

            // We can transition to InteractState when minigame starts. 
            // Wait, who transitions us to InteractState? 
            // If the station doesn't actively tell us "Interact Started", we might just stay in WaitAtStationState 
            // and pause patience when OnEyeTestStarted fires, but that couples us.
            // Let's rely on WaitAtStationState handling the completion for now. 
            // So InteractState is unused unless we explicitly trigger it.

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
                visuals.SetWalking(true);
                if (stateMachine.Animator != null)
                {
                    // Reset animation trigger, e.g. "Walk"
                    stateMachine.Animator.SetTrigger("Walk");
                }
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
