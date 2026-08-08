using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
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
                return;
            }

            DispatchTo(examChair);
        }

        /// <summary>Called when player clicks "Go to Repair Bench" button. Stub — implemented when RepairBenchStation exists.</summary>
        public void DispatchToRepairBench()
        {
            Debug.LogWarning("[NPCDispatchHandler] DispatchToRepairBench not yet implemented.");
        }

        private void DispatchTo(StationComponent station)
        {
            m_fsm.AssignedStation = station;
            if (station.TryReserve())
            {
                m_fsm.TransitionTo<NavigateToStationState>();
            }
            else
            {
                Debug.LogWarning("[NPCDispatchHandler] Station reservation failed — already in use.");
            }
        }

        private ExamChairStation FindExamChairStation()
        {
            IEnumerable<StationComponent> stations = StationRegistry.Instance != null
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
    }
}
