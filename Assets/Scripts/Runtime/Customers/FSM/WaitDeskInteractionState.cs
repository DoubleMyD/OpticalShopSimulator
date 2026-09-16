using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers.States
{
    public class WaitDeskInteractionState : CustomerState
    {
        private StationComponent m_deskStation;

        public WaitDeskInteractionState(CustomerStateMachine fsm, StationComponent desk)
        {
            m_deskStation = desk;
        }

        public override void Enter()
        {
            // Subscribe to the desk finishing (assuming your desk has an event like this)
            // m_deskStation.OnDeskInteractionFinished += HandleDeskFinished;
        }

        private void HandleDeskFinished(bool success)
        {
            if (!success)
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // EVALUATE THE NEXT STEP BASED ON THE REQUEST
            switch (m_fsm.Request.Type)
            {
                case RequestType.EyeExam:
                    // They only want an exam. They don't need the desk anymore!
                    // RELEASE THE DESK NOW so other customers can use it.
                    m_deskStation.ReleaseStation();
                    m_fsm.SetAssignedStation(null);

                    // Route to the Exam Chair
                    RouteToAvailableExamChair();
                    break;

                case RequestType.FrameSale:
                    if (!m_fsm.HasCompletedEyeExam)
                    {
                        // PART 1 OF FULL FLOW: They need an exam first.
                        // RESERVE the desk so no one else takes it, but don't release it!
                        m_fsm.ReserveDesk(m_deskStation);

                        RouteToAvailableExamChair();
                    }
                    else
                    {
                        // PART 2 OF FULL FLOW: They finished the exam and came back!
                        // Complete the sale, take their money.
                        CompleteSale();

                        // They are fully done. Release the desk and leave.
                        m_deskStation.ReleaseStation();
                        m_fsm.ClearReservedDesk();
                        m_fsm.TransitionTo<ExitSatisfiedState>();
                    }
                    break;

                case RequestType.AccessoryPurchase:
                case RequestType.RepairJob:
                    // These are quick jobs. Take money, release desk, leave.
                    CompleteSale();
                    m_deskStation.ReleaseStation();
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                    break;
            }
        }

        private void RouteToAvailableExamChair()
        {
            // Logic to find an empty ExamChairStation in your scene
            // ExamChairStation chair = FindEmptyChair();
            // m_fsm.SetAssignedStation(chair);
            // m_fsm.ChangeState(new RouteToStationState(m_fsm));
        }

        private void CompleteSale()
        {
            // Add economy logic here to give the player money
        }
    }
}