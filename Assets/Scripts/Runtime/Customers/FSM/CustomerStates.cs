using UnityEngine;
using Blocks.Gameplay.Customers.Events;

namespace Blocks.Gameplay.Customers
{
    public class SpawnState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(false);
            // Initialize basic data like request type, then transition
            stateMachine.TransitionTo<EvaluateSpaceState>();
        }
    }

    public class EvaluateSpaceState : CustomerState
    {
        public override void Enter()
        {
            // The customer queries the environment for empty chairs or queues.
            // Placeholder: instantly go to wait.
            stateMachine.TransitionTo<WaitState>();
        }
    }

    public class WaitState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null)
            {
                visuals.SetWalking(false);
                visuals.StartIdleShuffle(); // replaces CityPeople auto-play
            }
            patience.SetDecayMultiplier(0.5f); // sits down, slower decay
        }

        public override void Exit()
        {
            if (visuals != null) visuals.StopIdleShuffle();
            patience.SetDecayMultiplier(1.0f);
        }
    }

    public class QueueState : CustomerState
    {
        private Vector3 targetPos;

        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(true);
            // Move to queue position (Placeholder)
            targetPos = customerObj.transform.position + new Vector3(2f, 0, 2f);
            navigator.MoveTo(targetPos);
        }

        public override void Update()
        {
            if (navigator.HasReachedDestination())
            {
                if (visuals != null) visuals.SetWalking(false);
                stateMachine.TransitionTo<InteractState>();
            }
        }
    }

    public class InteractState : CustomerState
    {
        public override void Enter()
        {
            if (visuals != null) visuals.SetWalking(false);
            patience.PauseDecay();

            if (stateMachine.InteractionEvent != null)
            {
                stateMachine.InteractionEvent.RegisterListener(OnInteractionCompleted);
            }
            else
            {
                Debug.LogWarning("[InteractState] InteractionEvent is null on StateMachine!");
            }
        }

        public override void Exit()
        {
            patience.ResumeDecay();
            if (stateMachine.InteractionEvent != null)
            {
                stateMachine.InteractionEvent.UnregisterListener(OnInteractionCompleted);
            }
        }

        private void OnInteractionCompleted(CustomerInteractionPayload payload)
        {
            // Verify if the event payload is meant for THIS customer
            if (payload.CustomerObj == customerObj)
            {
                if (payload.WasSuccessful)
                    stateMachine.TransitionTo<ExitSatisfiedState>();
                else
                    stateMachine.TransitionTo<ExitAngryState>();
            }
        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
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
