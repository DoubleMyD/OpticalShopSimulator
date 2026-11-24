using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Unity bridge for the Repair Bench (GDD Section 7 & Decision D8).
    /// Manages 3 micro-tasks (Loose Screw meter, Bent Frame dial, Broken Arm snap)
    /// and enforces the Single Attempt Rule ($25 & +5 XP on success, -5 XP on failure).
    /// </summary>
    public class RepairBenchStationBridge : StationBridgeBase<RepairBenchSession>
    {
        public void StartRepairJob(RepairTaskType taskType)
        {
            var session = new RepairBenchSession(taskType);
            StartSession(session);
        }

        public void AttemptRepairAction(float playerInputPrecision)
        {
            if (!IsSessionActive) return;

            var compRoot = GameCompositionRoot.Instance;
            if (compRoot?.RepairMinigameUseCase != null)
            {
                var result = compRoot.RepairMinigameUseCase.Execute(ActiveSession, playerInputPrecision);
                if (result.IsSuccess)
                {
                    CompleteSession(result.Value);
                }
                else
                {
                    CompleteSession(MinigameOutcome.Failure(result.Error, RepairBenchSession.REPAIR_FAIL_XP));
                }
            }
            else
            {
                var outcome = ActiveSession.AttemptTask(playerInputPrecision);
                CompleteSession(outcome);
            }
        }
    }
}
