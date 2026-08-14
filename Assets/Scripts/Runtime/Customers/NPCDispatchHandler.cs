using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>Handles NPC dispatch to exam chairs / repair benches for EyeExam and RepairJob requests.</summary>
    public class NPCDispatchHandler : MonoBehaviour
    {
        CustomerStateMachine m_fsm;

        void Awake() => m_fsm = GetComponent<CustomerStateMachine>();

        /// <summary>Called when player clicks "Go to Exam Chair" button. Dispatches this NPC to the nearest ExamChairStation.</summary>
        public void DispatchToExamChair()
        {
            Debug.Log("[NPCDispatchHandler] Dispatching to ExamChair");
            if (m_fsm == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No FSM found");
                return;
            }

            var examChair = FindExamChairStation();
            if (examChair == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            Debug.Log("[NPCDispatchHandler] Found ExamChairStation: " + examChair.name);
            DispatchTo(examChair);
        }

        /// <summary>Called when player clicks "Go to Repair Bench" button.</summary>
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

            DispatchTo(bench);
        }

        /// <summary>Auto-dispatch NPC based on request type (called from BowlComponent ProcessCheckIn).</summary>
        public void AutoDispatch()
        {
            if (m_fsm == null || !m_fsm.HasRequest) return;

            var req = m_fsm.Request;
            switch (req.Type)
            {
                case RequestType.RepairJob:
                    DispatchToRepairBench();
                    break;
                case RequestType.EyeExam:
                    DispatchToExamChair();
                    break;
                case RequestType.FrameSale:
                case RequestType.AccessoryPurchase:
                    // These are handled by bowl auto-purchase at desk — no dispatch needed
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                    break;
            }
        }

        private void DispatchTo(StationComponent station)
        {
            Debug.Log("[NPCDispatchHandler] Dispatching to " + station.name);
            if (!station.TryReserve())
            {
                Debug.LogWarning("[NPCDispatchHandler] Station reservation failed — already in use.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // Release the current desk station before moving to the new one.
            // Without this, Bowl.IsBusy stays true and the desk queue is permanently blocked.
            var currentStation = m_fsm.AssignedStation;
            if (currentStation != null && currentStation != station)
            {
                if (currentStation.IsOccupiedBy(gameObject))
                    currentStation.ReleaseStation();
                else
                    m_fsm.SetAssignedStation(null); // Clear ref without triggering release twice
            }

            m_fsm.SetAssignedStation(station);
            m_fsm.TransitionTo<NavigateToStationState>();
            Debug.Log("NPC Dispatch Handler: Dispatched to " + station.name);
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
