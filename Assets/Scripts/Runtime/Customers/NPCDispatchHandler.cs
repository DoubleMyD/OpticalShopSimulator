using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.RepairWorkbench;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>Handles NPC dispatch to exam chairs / repair benches for EyeExam and RepairJob requests.</summary>
    public class NPCDispatchHandler : MonoBehaviour
    {
        CustomerStateMachine m_fsm;

        void Awake() => m_fsm = GetComponent<CustomerStateMachine>();

        /// <summary>
        /// Dispatches NPC to Exam Chair. 
        /// </summary>
        /// <param name="keepDeskReserved">If true, saves the current desk to ReservedDesk before moving.</param>
        public void DispatchToExamChair(bool keepDeskReserved)
        {
            if (m_fsm == null) return;

            var examChair = FindExamChairStation();
            if (examChair == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            if (!examChair.TryReserve())
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // CRITICAL FIX: Handle the desk correctly before moving!
            if (keepDeskReserved)
            {
                // FrameSale: Save the desk so we can return to it later
                m_fsm.ReserveDesk(m_fsm.AssignedStation);
            }
            else
            {
                // EyeExam: We are done with the desk. Let other customers use it!
                m_fsm.ReleaseAssignedStation();
            }

            // Safely assign the chair
            m_fsm.SetAssignedStation(examChair);
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        public void DispatchToRepairBench()
        {
            if (m_fsm == null) return;
            var bench = FindRepairWorkbenchStation();
            if (bench == null || !bench.TryReserve())
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // Repair jobs don't need the desk anymore
            m_fsm.ReleaseAssignedStation();
            m_fsm.SetAssignedStation(bench);
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        /// <summary>Dispatches NPC back to the CustomerDeskStation after exam completion.
        /// FrameSale customers go to WaitingForGlassesState (frozen patience, no re-enqueue).
        /// EyeExam customers go to QueueAtDeskState for normal departure flow.</summary>
        public void DispatchToCustomerDesk()
        {
            if (m_fsm == null) return;

            // CRITICAL FIX: Check if we already have a reserved desk!
            if (m_fsm.ReservedDesk != null)
            {
                // Release the exam chair
                m_fsm.ReleaseAssignedStation();

                // Return to our reserved desk
                m_fsm.SetAssignedStation(m_fsm.ReservedDesk);
                m_fsm.TransitionTo<WaitingForGlassesState>();
                return;
            }

            // (Fallback logic if they somehow don't have a reserved desk)
            var desk = StationRegistry.Instance != null
                ? StationRegistry.Instance.FindClosestAvailableStation<CustomerDeskStation>(transform.position)
                : FindAnyObjectByType<CustomerDeskStation>();

            if (desk == null || !desk.TryReserve())
            {
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            m_fsm.ReleaseAssignedStation();
            m_fsm.SetAssignedStation(desk);
            m_fsm.TransitionTo<QueueAtStationState>();
        }

        /// <summary>Auto-dispatch NPC based on request type (called from BowlComponent ProcessCheckIn).</summary>
        public void AutoDispatch()
        {
            if (m_fsm == null || !m_fsm.HasRequest) return;

            switch (m_fsm.Request.Type)
            {
                case RequestType.RepairJob:
                    DispatchToRepairBench();
                    break;

                case RequestType.EyeExam:
                    // Only wants an exam. They don't need the desk anymore!
                    DispatchToExamChair(keepDeskReserved: false);
                    break;

                case RequestType.FrameSale:
                    // Wants glasses, which requires an exam. KEEP THE DESK RESERVED!
                    DispatchToExamChair(keepDeskReserved: true);
                    break;

                case RequestType.AccessoryPurchase:
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                    break;
            }
        }

        private ExamChairStation FindExamChairStation()
        {
            if (StationRegistry.Instance == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationRegistry available.");

            // Automatically picks the closest chair that is NOT currently reserved
            return StationRegistry.Instance.FindClosestAvailableStation<ExamChairStation>(transform.position);
        }

        private StationComponent FindRepairWorkbenchStation()
        {
            if (StationRegistry.Instance == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationRegistry available.");

            // Automatically picks the closest bench that is NOT currently reserved
            return StationRegistry.Instance.FindClosestAvailableStation<RepairWorkbenchStation>(transform.position);
        }
    }
}
