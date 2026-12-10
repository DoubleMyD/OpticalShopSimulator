using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Adapter component that coordinates station lookups and dispatches for customers.
    /// Delegates domain workflow transitions directly to the CustomerWorkflowController / CustomerStateMachine.
    /// </summary>
    public class NPCDispatchHandler : MonoBehaviour
    {
        private CustomerStateMachine m_fsm;
        private CustomerWorkflowController m_workflow;

        private void Awake()
        {
            m_fsm = GetComponent<CustomerStateMachine>();
            m_workflow = GetComponent<CustomerWorkflowController>();
        }

        private CustomerWorkflowController Workflow => m_workflow != null ? m_workflow : (m_workflow = GetComponent<CustomerWorkflowController>());
        private CustomerStateMachine FSM => m_fsm != null ? m_fsm : (m_fsm = GetComponent<CustomerStateMachine>());

        /// <summary>
        /// Dispatches NPC to Exam Chair. Delegates station management and state transitions to the workflow controller.
        /// </summary>
        public void DispatchToExamChair(bool keepDeskReserved)
        {
            var examChair = FindExamChairStation();
            if (examChair == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
                FSM?.TransitionTo<ExitAngryState>();
                return;
            }

            if (Workflow != null)
                Workflow.DispatchToExamChair(examChair, keepDeskReserved);
            else
                FSM?.DispatchToExamChair(examChair, keepDeskReserved);
        }

        /// <summary>
        /// Dispatches NPC to Repair Workbench.
        /// </summary>
        public void DispatchToRepairBench()
        {
            var bench = FindRepairWorkbenchStation();
            if (bench == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No RepairWorkbenchStation available.");
                FSM?.TransitionTo<ExitAngryState>();
                return;
            }

            if (Workflow != null)
                Workflow.DispatchToRepairBench(bench);
            else
                FSM?.DispatchToRepairBench(bench);
        }

        /// <summary>
        /// Dispatches NPC back to the CustomerDeskStation after exam completion.
        /// </summary>
        public void DispatchToCustomerDesk()
        {
            if (Workflow != null)
                Workflow.ReturnToDeskOrFallback(null, null);
            else
                FSM?.ReturnToDeskOrFallback(null, null);
        }

        /// <summary>
        /// Auto-dispatches NPC based on request type (called from Desk Presenter and BowlComponent).
        /// Respects GDD Decision D22: fashion frame customers skip the exam and wait for crafting directly.
        /// </summary>
        public void AutoDispatch()
        {
            if (FSM == null || !FSM.HasRequest) return;

            var request = FSM.Request;
            switch (request.Type)
            {
                case RequestType.RepairJob:
                    DispatchToRepairBench();
                    break;

                case RequestType.SnellenTest:
                    // Pure eye exam: moves to chair without retaining desk
                    DispatchToExamChair(keepDeskReserved: false);
                    break;

                case RequestType.FrameSale:
                    if (request.IsFashionFrame)
                    {
                        // GDD Decision D22: Fashion frame skips Snellen exam, waits directly for glasses
                        FSM.TransitionTo<WaitingForGlassesState>();
                    }
                    else
                    {
                        // Prescription frame sale: requires exam, keeps desk reserved
                        DispatchToExamChair(keepDeskReserved: true);
                    }
                    break;

                case RequestType.AccessoryPurchase:
                    FSM.TransitionTo<ExitSatisfiedState>();
                    break;
            }
        }

        private SnellenTestStation FindExamChairStation()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery as StationQueryService;
            if (stationQuery == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationQuery available.");

            return stationQuery != null
                ? stationQuery.FindClosestAvailableStation<SnellenTestStation>(transform.position)
                : null;
        }

        private RepairWorkbenchStation FindRepairWorkbenchStation()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery as StationQueryService;
            if (stationQuery == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationQuery available.");

            return stationQuery != null
                ? stationQuery.FindClosestAvailableStation<RepairWorkbenchStation>(transform.position)
                : null;
        }
    }
}
