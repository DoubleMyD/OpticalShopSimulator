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
        /// Dispatches NPC to Exam Chair. Delegates all station management (reservation, exit/enter) to FSM.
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

            // FSM handles reservation + exit/enter sequencing (no double-reserve here)
            m_fsm.DispatchToExamChair(examChair, keepDeskReserved);
        }

        public void DispatchToRepairBench()
        {
            if (m_fsm == null) return;

            var bench = FindRepairWorkbenchStation();
            if (bench == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No RepairWorkbenchStation available.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // FSM handles reservation + exit/enter sequencing (no double-reserve here)
            m_fsm.DispatchToRepairBench((RepairWorkbenchStation)bench);
        }

        /// <summary>Dispatches NPC back to the CustomerDeskStation after exam completion.
        /// FrameSale customers go to WaitingForGlassesState (frozen patience, no re-enqueue).
        /// EyeExam customers go to QueueAtDeskState for normal departure flow.</summary>
        public void DispatchToCustomerDesk()
        {
            if (m_fsm == null) return;

            // FSM handles reserved desk check and fallback lookup internally
            m_fsm.ReturnToDeskOrFallback(null, null);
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

                case RequestType.SnellenTest:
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

        private SnellenTestStation FindExamChairStation()
        {
            if (StationRegistry.Instance == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationRegistry available.");

            // Automatically picks the closest chair that is NOT currently reserved
            return StationRegistry.Instance.FindClosestAvailableStation<SnellenTestStation>(transform.position);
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
