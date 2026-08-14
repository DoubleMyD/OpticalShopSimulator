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
            if (m_fsm == null) return;
            var examChair = FindExamChairStation();
            if (examChair == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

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
            if (!station.TryReserve())
            {
                Debug.LogWarning("[NPCDispatchHandler] Station reservation failed — already in use.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            m_fsm.SetAssignedStation(station);
            m_fsm.TransitionTo<NavigateToStationState>();
        }

        private ExamChairStation FindExamChairStation()
        {
            var stations = StationRegistry.Instance != null
                ? StationRegistry.Instance.GetStationsOfType(typeof(ExamChairStation))
                : Enumerable.Empty<StationComponent>();

            float closestDist = Mathf.Infinity;
            ExamChairStation best = null;

            foreach (var s in stations)
            {
                if (!s.enabled || !s.gameObject.activeInHierarchy) continue;
                float dist = Vector3.Distance(transform.position, s.transform.position);
                if (dist < closestDist && dist <= 50f)
                {
                    closestDist = dist;
                    best = s as ExamChairStation;
                }
            }

            return best;
        }

        private StationComponent FindRepairWorkbenchStation()
        {
            var stations = StationRegistry.Instance != null
                ? StationRegistry.Instance.GetStationsOfType(typeof(RepairWorkbenchStation))
                : Enumerable.Empty<StationComponent>();

            float closestDist = Mathf.Infinity;
            StationComponent best = null;

            foreach (var s in stations)
            {
                if (!s.enabled || !s.gameObject.activeInHierarchy) continue;
                float dist = Vector3.Distance(transform.position, s.transform.position);
                if (dist < closestDist && dist <= 50f)
                {
                    closestDist = dist;
                    best = s;
                }
            }

            return best;
        }
    }
}
