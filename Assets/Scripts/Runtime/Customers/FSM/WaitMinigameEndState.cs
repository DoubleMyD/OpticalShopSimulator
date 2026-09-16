using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers.States
{
    public class WaitMinigameEndState : CustomerState
    {
        private ExamChairStation m_examChair;

        public WaitMinigameEndState(CustomerStateMachine fsm, ExamChairStation chair)
        {
            m_examChair = chair;
        }

        public override void Enter()
        {
            // Subscribe to the station's event when entering the state
            m_examChair.OnExamFinished += HandleInteractionFinished;
        }

        public override void Exit()
        {
            // Always unsubscribe to prevent memory leaks and ghost events
            m_examChair.OnExamFinished -= HandleInteractionFinished;
        }

        private void HandleInteractionFinished(bool success)
        {
            if (success)
            {
                // 1. Mark progress in the FSM
                m_fsm.HasCompletedEyeExam = true;

                // 2. Route based on the original Request Type
                if (m_fsm.Request.Type == RequestType.FrameSale) //[cite: 11]
                {
                    if (m_fsm.ReservedDesk != null)
                    {
                        // Restore the reserved desk as the active station
                        m_fsm.SetAssignedStation(m_fsm.ReservedDesk);
                        m_fsm.TransitionTo<NavigateToStationState>();
                    }
                    else
                    {
                        Debug.LogWarning("Customer finished exam but has no ReservedDesk!");
                        m_fsm.TransitionTo<QueueState>();
                    }
                }
                else if (m_fsm.Request.Type == RequestType.EyeExam) //[cite: 11]
                {
                    // Eye exam only requests are complete
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                }
            }
            else
            {
                // Handle minigame failure (e.g., leave the store)
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }
    }
}