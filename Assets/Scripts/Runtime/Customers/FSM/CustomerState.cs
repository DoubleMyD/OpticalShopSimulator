using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Abstract base class for all Customer AI states.
    /// </summary>
    public abstract class CustomerState
    {
        protected CustomerStateMachine m_fsm;
        protected CustomerWorkflowController workflow;
        protected GameObject customerObj;
        protected CustomerNavigator navigator;
        protected CustomerPatience patience;
        protected CustomerVisuals visuals;
        protected NPCDispatchHandler dispatchHandler;

        public virtual void Initialize(CustomerStateMachine sm)
        {
            m_fsm = sm;
            workflow = sm.Workflow;
            customerObj = sm.gameObject;
            navigator = sm.Navigator;
            patience = sm.Patience;
            visuals = sm.Visuals;
            dispatchHandler = sm.DispatchHandler;
        }

        public CustomerStateMachine FSM => m_fsm;
        public CustomerWorkflowController Workflow => workflow;

        public virtual void Enter() { }
        public virtual void Update() { }
        public virtual void Exit() { }
    }

    /// <summary>
    /// Base class for customer FSM states that occupy or observe a StationComponent.
    /// Automatically manages subscription and unsubscription to the station's OnLifecycleChanged event stream,
    /// guarantees cleanup on Exit(), and provides clean virtual lifecycle hooks (OnStationBound, OnMinigameStarted,
    /// OnInteractionFinished, OnStationUnbound).
    /// </summary>
    public abstract class StationCustomerState : CustomerState
    {
        protected StationComponent SubscribedStation { get; private set; }

        public override void Enter()
        {
            base.Enter();
            SubscribedStation = m_fsm.AssignedStation;

            if (SubscribedStation == null)
            {
                OnNoStationAssigned();
                return;
            }

            SubscribedStation.OnLifecycleChanged += HandleStationLifecycleChanged;
            OnStationBound(SubscribedStation);
        }

        public override void Exit()
        {
            base.Exit();
            if (SubscribedStation != null)
            {
                SubscribedStation.OnLifecycleChanged -= HandleStationLifecycleChanged;
                OnStationUnbound(SubscribedStation);
                SubscribedStation = null;
            }
        }

        private void HandleStationLifecycleChanged(StationLifecycleEventArgs args)
        {
            // Ignore events explicitly associated with another customer
            if (args.Customer != null && args.Customer != customerObj) return;

            switch (args.NewState)
            {
                case StationLifecycleState.InService:
                    OnMinigameStarted();
                    break;
                case StationLifecycleState.Completed:
                    OnInteractionFinished(args.Success);
                    break;
                case StationLifecycleState.Available:
                    OnStationReleased();
                    break;
            }
        }

        protected virtual void OnNoStationAssigned()
        {
            m_fsm.TransitionTo<ExitAngryState>();
        }

        protected virtual void OnStationBound(StationComponent station) { }
        protected virtual void OnStationUnbound(StationComponent station) { }
        protected virtual void OnMinigameStarted() { }
        protected virtual void OnInteractionFinished(bool success) { }
        protected virtual void OnStationReleased() { }
    }
}
