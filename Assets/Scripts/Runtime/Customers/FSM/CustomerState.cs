using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Abstract base class for all Customer AI states.
    /// </summary>
    public abstract class CustomerState
    {
        protected CustomerStateMachine stateMachine;
        protected GameObject customerObj;
        protected CustomerNavigator navigator;
        protected CustomerPatience patience;
        protected CustomerVisuals visuals;

        public virtual void Initialize(CustomerStateMachine sm)
        {
            stateMachine = sm;
            customerObj = sm.gameObject;
            navigator = sm.Navigator;
            patience = sm.Patience;
            visuals = sm.Visuals;
        }

        public virtual void Enter() { }
        public virtual void Update() { }
        public virtual void Exit() { }
    }
}
