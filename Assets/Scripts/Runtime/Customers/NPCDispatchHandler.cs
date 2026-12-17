using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Adapter component that coordinates station lookups and dispatches for customers.
    /// Delegates workflow transitions to CustomerWorkflowController / CustomerStateMachine.
    /// Every optical customer takes the Snellen exam before lens cutting (GDD §6).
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

        public void DispatchToCustomerDesk()
        {
            if (Workflow != null)
                Workflow.ReturnToDeskOrFallback(null, null);
            else
                FSM?.ReturnToDeskOrFallback(null, null);
        }

        /// <summary>
        /// Auto-dispatches NPC based on request type per GDD §6:
        /// - FrameSale: always enters SnellenExamState (keeping desk reserved)
        /// - RepairJob: enters RepairWorkbench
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

                case RequestType.FrameSale:
                    DispatchToExamChair(keepDeskReserved: true);
                    break;
            }
        }

        private SnellenTestStation FindExamChairStation()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationQuery available.");

            return stationQuery != null
                ? stationQuery.FindClosestAvailableStation<SnellenTestStation>(transform.position)
                : null;
        }

        private RepairWorkbenchStation FindRepairWorkbenchStation()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery == null)
                Debug.LogWarning("[NPCDispatchHandler] No StationQuery available.");

            return stationQuery != null
                ? stationQuery.FindClosestAvailableStation<RepairWorkbenchStation>(transform.position)
                : null;
        }
    }
}
