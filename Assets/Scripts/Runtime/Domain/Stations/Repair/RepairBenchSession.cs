using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.Repair
{
    /// <summary>
    /// Repair Bench Session executing walk-in repair micro-tasks with the Single Attempt Rule (GDD Section 7.3).
    /// Pure C# domain model.
    /// </summary>
    public class RepairBenchSession : IStationSession
    {
        public const decimal REPAIR_BASE_FEE = 25.00m; // $25 base fee per GDD Section 7.3 & D5
        public const int REPAIR_SUCCESS_XP = 5;
        public const int REPAIR_FAIL_XP = -5;

        public bool IsActive { get; private set; }
        public RepairTaskType TaskType { get; }
        public bool HasAttempted { get; private set; }
        public bool IsSuccess { get; private set; }

        public RepairBenchSession(RepairTaskType taskType)
        {
            TaskType = taskType;
            IsActive = true;
            HasAttempted = false;
            IsSuccess = false;
        }

        /// <summary>
        /// Executes the single attempt for the task.
        /// </summary>
        /// <param name="normalizedInput">Value between 0.0 and 1.0 representing timing or position.</param>
        public MinigameOutcome AttemptTask(float normalizedInput)
        {
            if (HasAttempted)
                return MinigameOutcome.Failure("Only single attempt allowed per repair customer.", REPAIR_FAIL_XP);

            HasAttempted = true;
            IsActive = false;

            bool success = TaskType switch
            {
                RepairTaskType.LooseScrew => normalizedInput >= 0.40f && normalizedInput <= 0.60f, // Green zone meter
                RepairTaskType.BentFrame => normalizedInput >= 0.45f && normalizedInput <= 0.55f,  // Central needle target
                RepairTaskType.BrokenArm => normalizedInput >= 0.85f,                              // Sockets snapped
                _ => false
            };

            IsSuccess = success;

            if (success)
            {
                return MinigameOutcome.Success(REPAIR_BASE_FEE, REPAIR_SUCCESS_XP, false, "Repair completed successfully.");
            }
            else
            {
                return MinigameOutcome.Failure("Repair attempt failed. Customer leaves unrepaired.", REPAIR_FAIL_XP);
            }
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
