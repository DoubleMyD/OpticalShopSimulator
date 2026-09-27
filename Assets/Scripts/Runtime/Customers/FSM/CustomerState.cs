using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Abstract base class for all Customer AI states.
    /// </summary>
    public abstract class CustomerState
    {
        protected CustomerStateMachine m_fsm;
        protected GameObject customerObj;
        protected CustomerNavigator navigator;
        protected CustomerPatience patience;
        protected CustomerVisuals visuals;
        protected NPCDispatchHandler dispatchHandler;

        public virtual void Initialize(CustomerStateMachine sm)
        {
            m_fsm = sm;
            customerObj = sm.gameObject;
            navigator = sm.Navigator;
            patience = sm.Patience;
            visuals = sm.Visuals;
            dispatchHandler = sm.DispatchHandler;
        }

        public CustomerStateMachine FSM => m_fsm;

        public virtual void Enter() { }
        public virtual void Update() { }
        public virtual void Exit() { }
    }
}
