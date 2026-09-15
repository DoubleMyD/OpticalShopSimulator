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

        /// <summary>Called when player clicks "Go to Exam Chair" button. Dispatches this NPC to the nearest ExamChairStation.</summary>
        public void DispatchToExamChair()
        {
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

            DispatchTo(examChair, false);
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

        /// <summary>Dispatches NPC back to the CustomerDeskStation after exam completion.
        /// FrameSale customers go to WaitingForGlassesState (frozen patience, no re-enqueue).
        /// EyeExam customers go to QueueAtDeskState for normal departure flow.</summary>
        public void DispatchToCustomerDesk()
        {
            if (m_fsm == null) return;
            var desk = StationRegistry.Instance != null

                ? StationRegistry.Instance.FindClosestAvailableStation<CustomerDeskStation>(transform.position)
                : FindAnyObjectByType<CustomerDeskStation>();

            if (desk == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No CustomerDeskStation available.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            if (m_fsm.AssignedStation != desk)
            {
                m_fsm.ReleaseAssignedStation();
            }

            m_fsm.SetAssignedStation(desk);

            // FrameSale: customer stays at desk with frozen patience until assembled glasses arrive.
            // Prevents re-enqueueing and new customers displacing them during the crafting gap.
            if (m_fsm.HasRequest && m_fsm.Request.Type == RequestType.FrameSale)
            {
                m_fsm.TransitionTo<WaitingForGlassesState>();
            }
            else
            {
                m_fsm.TransitionTo<QueueAtDeskState>();
            }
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
                case RequestType.FrameSale:
                    // FrameSale requires an eye exam first to get the prescription ticket!
                    DispatchToExamChair();
                    break;
                case RequestType.AccessoryPurchase:
                    // Handled by bowl auto-purchase at desk — no dispatch needed
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                    break;
            }
        }

        /// <summary>
        /// Dispatches NPC to the specified station, optionally releasing the current assigned station first.
        /// </summary>
        private void DispatchTo(StationComponent station, bool releaseAssignedStationOnDispatch = true)
        {
            if (!station.TryReserve())
            {
                Debug.LogWarning("[NPCDispatchHandler] Station reservation failed — already in use.");
                m_fsm.TransitionTo<ExitAngryState>();
                return;
            }

            // Release the current desk station before moving to the new one.
            // Without this, Bowl.IsBusy stays true and the desk queue is permanently blocked.
            if (releaseAssignedStationOnDispatch && m_fsm.AssignedStation != station)
            {
                m_fsm.ReleaseAssignedStation();
            }

            m_fsm.SetAssignedStation(station);
            m_fsm.TransitionTo<NavigateToStationState>();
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
