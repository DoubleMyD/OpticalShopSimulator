using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.Repair
{
    /// <summary>
    /// Immutable repair completion ticket forwarded from Repair Bench to Checkout Register (GDD §§3, 7.3, 20.5).
    /// </summary>
    public sealed class CompletedRepairResult
    {
        public RepairTaskType TaskType { get; }
        public bool IsFirstAttemptBullseye { get; }
        public bool HasRepairBenchT2 { get; }
        public bool HasUltrasonicDeepClean { get; }
        public decimal BaseFee { get; }
        public decimal PerfectTip { get; }
        public decimal UltrasonicSurcharge { get; }
        public decimal TotalCheckoutSubtotal { get; }
        public decimal TotalCheckoutWithTip { get; }
        public int ExpectedCheckoutXpDelta { get; }

        public CompletedRepairResult(
            RepairTaskType taskType,
            bool isFirstAttemptBullseye,
            bool hasRepairBenchT2,
            bool hasUltrasonicDeepClean,
            decimal baseFee,
            decimal perfectTip,
            decimal ultrasonicSurcharge,
            decimal totalCheckoutSubtotal,
            decimal totalCheckoutWithTip,
            int expectedCheckoutXpDelta)
        {
            TaskType = taskType;
            IsFirstAttemptBullseye = isFirstAttemptBullseye;
            HasRepairBenchT2 = hasRepairBenchT2;
            HasUltrasonicDeepClean = hasUltrasonicDeepClean;
            BaseFee = baseFee;
            PerfectTip = perfectTip;
            UltrasonicSurcharge = ultrasonicSurcharge;
            TotalCheckoutSubtotal = totalCheckoutSubtotal;
            TotalCheckoutWithTip = totalCheckoutWithTip;
            ExpectedCheckoutXpDelta = expectedCheckoutXpDelta;
        }
    }

    /// <summary>
    /// Repair Bench Session implementing Master GDD §§3, 7.3, 17 (D4), 20.5:
    /// - Two-Strike Tolerance (2 complete attempts per job; Bent Frame = 2 passes within 1 attempt, 2nd pass 15% faster)
    /// - Exact tiered fees &amp; XP ($20/+5, $25/+5, $35/+8)
    /// - 1st-attempt bullseye -> +25% base tip + +5 Bonus XP
    /// - 2nd-attempt miss -> ExitAngryState ($0, -5 XP)
    /// - Repair Bench T2 -> +30% wider green/bullseye zones + $10 Ultrasonic Deep Clean surcharge (excluded from tip &amp; R_target)
    /// Pure C# domain model.
    /// </summary>
    public class RepairBenchSession : IStationSession, ISimulationTickable
    {
        public const decimal FEE_LOOSE_SCREW = 20.00m;
        public const decimal FEE_BENT_FRAME = 25.00m;
        public const decimal FEE_BROKEN_ARM = 35.00m;

        public const int XP_LOOSE_SCREW = 5;
        public const int XP_BENT_FRAME = 5;
        public const int XP_BROKEN_ARM = 8;
        public const int XP_PERFECT_BONUS = 5;
        public const int REPAIR_FAIL_XP = -5;

        public const decimal PERFECT_TIP_RATE = 0.25m;
        public const decimal T2_ULTRASONIC_SURCHARGE = 10.00m;
        public const int MAX_ATTEMPTS = 2;
        public const float T2_ZONE_EXPANSION_MULTIPLIER = 1.30f;

        // Loose Screw tuning (GDD §20.5)
        public const float LOOSE_SCREW_FILL_DURATION_SECONDS = 2.5f;
        public const float LOOSE_SCREW_BASE_GREEN_CENTER = 0.725f;
        public const float LOOSE_SCREW_BASE_GREEN_WIDTH = 0.25f;     // 60%..85%
        public const float LOOSE_SCREW_BASE_BULLSEYE_CENTER = 0.75f;
        public const float LOOSE_SCREW_BASE_BULLSEYE_WIDTH = 0.10f;  // 70%..80%

        // Bent Frame tuning (GDD §20.5)
        public const float BENT_FRAME_MAX_ANGLE_DEGREES = 40.0f;
        public const float BENT_FRAME_BASE_PERIOD_SECONDS = 1.8f;
        public const float BENT_FRAME_SECOND_PASS_SPEED_MULTIPLIER = 1.15f;
        public const float BENT_FRAME_BASE_GREEN_HALF_ANGLE = 8.0f;
        public const float BENT_FRAME_BASE_BULLSEYE_HALF_ANGLE = 3.0f;

        private bool _pass1Bullseye;
        private double _oscillationPhase;

        public bool IsActive { get; private set; }
        public RepairTaskType TaskType { get; }
        public bool HasRepairBenchT2 { get; }
        public bool HasUltrasonicDeepClean { get; }

        public int AttemptsUsed { get; private set; }
        public int AttemptsRemaining => Math.Max(0, MAX_ATTEMPTS - AttemptsUsed);
        public bool HasAttempted => AttemptsUsed > 0;
        public bool LastAttemptWasFirstStrikeSlip { get; private set; }

        public bool IsCompleted { get; private set; }
        public bool IsSuccess { get; private set; }
        public bool IsFailed { get; private set; }
        public bool IsPerfectRepair { get; private set; }

        // Bent Frame pass state
        public int CurrentBentFramePass { get; private set; } = 1;
        public float CurrentPassSpeedMultiplier => TaskType == RepairTaskType.BentFrame && CurrentBentFramePass >= 2
            ? BENT_FRAME_SECOND_PASS_SPEED_MULTIPLIER
            : 1.0f;
        public float CurrentBentFramePeriodSeconds => BENT_FRAME_BASE_PERIOD_SECONDS / CurrentPassSpeedMultiplier;

        // Tickable simulation state
        public float TorqueProgress { get; private set; }
        public float CurrentNeedleAngleDegrees { get; private set; }

        // Broken Arm target (2 sides x 3 colors = 6 arms)
        public TempleArmSide RequiredArmSide { get; }
        public TempleArmColor RequiredArmColor { get; }

        // Financial & XP breakdown
        public decimal BaseFeeEarned { get; private set; }
        public decimal PerfectTipEarned { get; private set; }
        public decimal UltrasonicSurchargeEarned { get; private set; }
        public decimal TotalCheckoutSubtotal => BaseFeeEarned + UltrasonicSurchargeEarned;
        public decimal TotalCheckoutWithTip => TotalCheckoutSubtotal + PerfectTipEarned;
        public int XpDelta { get; private set; }

        // Zone bounds (expanded +30% on Repair Bench T2)
        public float LooseScrewGreenWidth => LOOSE_SCREW_BASE_GREEN_WIDTH * (HasRepairBenchT2 ? T2_ZONE_EXPANSION_MULTIPLIER : 1.0f);
        public float LooseScrewGreenMin => LOOSE_SCREW_BASE_GREEN_CENTER - (LooseScrewGreenWidth * 0.5f);
        public float LooseScrewGreenMax => LOOSE_SCREW_BASE_GREEN_CENTER + (LooseScrewGreenWidth * 0.5f);

        public float LooseScrewBullseyeWidth => LOOSE_SCREW_BASE_BULLSEYE_WIDTH * (HasRepairBenchT2 ? T2_ZONE_EXPANSION_MULTIPLIER : 1.0f);
        public float LooseScrewBullseyeMin => LOOSE_SCREW_BASE_BULLSEYE_CENTER - (LooseScrewBullseyeWidth * 0.5f);
        public float LooseScrewBullseyeMax => LOOSE_SCREW_BASE_BULLSEYE_CENTER + (LooseScrewBullseyeWidth * 0.5f);

        public float BentFrameGreenHalfAngle => BENT_FRAME_BASE_GREEN_HALF_ANGLE * (HasRepairBenchT2 ? T2_ZONE_EXPANSION_MULTIPLIER : 1.0f);
        public float BentFrameBullseyeHalfAngle => BENT_FRAME_BASE_BULLSEYE_HALF_ANGLE * (HasRepairBenchT2 ? T2_ZONE_EXPANSION_MULTIPLIER : 1.0f);

        public RepairBenchSession(
            RepairTaskType taskType,
            bool hasRepairBenchT2 = false,
            IRandomProvider randomProvider = null,
            TempleArmSide? requiredArmSide = null,
            TempleArmColor? requiredArmColor = null,
            bool includeUltrasonicDeepClean = true)
        {
            TaskType = taskType;
            HasRepairBenchT2 = hasRepairBenchT2;
            HasUltrasonicDeepClean = hasRepairBenchT2 && includeUltrasonicDeepClean;
            IsActive = true;
            AttemptsUsed = 0;
            CurrentBentFramePass = 1;

            if (requiredArmSide.HasValue)
            {
                RequiredArmSide = requiredArmSide.Value;
            }
            else if (randomProvider != null)
            {
                RequiredArmSide = (TempleArmSide)randomProvider.Next(0, 2);
            }
            else
            {
                RequiredArmSide = TempleArmSide.Left;
            }

            if (requiredArmColor.HasValue)
            {
                RequiredArmColor = requiredArmColor.Value;
            }
            else if (randomProvider != null)
            {
                RequiredArmColor = (TempleArmColor)randomProvider.Next(0, 3);
            }
            else
            {
                RequiredArmColor = TempleArmColor.Black;
            }
        }

        public static decimal GetBaseFee(RepairTaskType taskType) => taskType switch
        {
            RepairTaskType.LooseScrew => FEE_LOOSE_SCREW,
            RepairTaskType.BentFrame => FEE_BENT_FRAME,
            RepairTaskType.BrokenArm => FEE_BROKEN_ARM,
            _ => FEE_LOOSE_SCREW
        };

        public static int GetBaseSuccessXp(RepairTaskType taskType) => taskType switch
        {
            RepairTaskType.LooseScrew => XP_LOOSE_SCREW,
            RepairTaskType.BentFrame => XP_BENT_FRAME,
            RepairTaskType.BrokenArm => XP_BROKEN_ARM,
            _ => XP_LOOSE_SCREW
        };

        public static int GetRequiredRepLevel(RepairTaskType taskType) =>
            taskType == RepairTaskType.BrokenArm ? 2 : 1;

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, isHoldingInput: false);
        }

        public void Tick(float deltaTime, bool isHoldingInput)
        {
            if (!IsActive || IsCompleted || deltaTime <= 0f)
                return;

            if (TaskType == RepairTaskType.LooseScrew)
            {
                if (isHoldingInput)
                {
                    TorqueProgress = Math.Min(1.0f, TorqueProgress + (deltaTime / LOOSE_SCREW_FILL_DURATION_SECONDS));
                }
            }
            else if (TaskType == RepairTaskType.BentFrame)
            {
                _oscillationPhase = (_oscillationPhase + (deltaTime / CurrentBentFramePeriodSeconds)) % 1.0;
                CurrentNeedleAngleDegrees = BENT_FRAME_MAX_ANGLE_DEGREES * (float)Math.Sin(2.0 * Math.PI * _oscillationPhase);
            }
        }

        public MinigameOutcome AttemptLooseScrew(float normalizedTorque)
        {
            if (!IsActive || IsCompleted)
                return MinigameOutcome.Failure("Repair session is already completed.", 0);
            if (TaskType != RepairTaskType.LooseScrew)
                return MinigameOutcome.Failure("Active repair task is not LooseScrew.", 0);

            bool hitGreen = normalizedTorque >= LooseScrewGreenMin - 0.0001f
                         && normalizedTorque <= LooseScrewGreenMax + 0.0001f;
            bool hitBullseye = normalizedTorque >= LooseScrewBullseyeMin - 0.0001f
                            && normalizedTorque <= LooseScrewBullseyeMax + 0.0001f;

            return ResolveSinglePhaseAttempt(hitGreen, hitBullseye);
        }

        public MinigameOutcome AttemptBentFrame(float needleAngleDegrees)
        {
            if (!IsActive || IsCompleted)
                return MinigameOutcome.Failure("Repair session is already completed.", 0);
            if (TaskType != RepairTaskType.BentFrame)
                return MinigameOutcome.Failure("Active repair task is not BentFrame.", 0);

            float absAngle = Math.Abs(needleAngleDegrees);
            bool hitGreen = absAngle <= BentFrameGreenHalfAngle + 0.0001f;
            bool hitBullseye = absAngle <= BentFrameBullseyeHalfAngle + 0.0001f;

            if (!hitGreen)
            {
                CurrentBentFramePass = 1;
                _pass1Bullseye = false;
                return RegisterStrike();
            }

            if (CurrentBentFramePass == 1)
            {
                _pass1Bullseye = hitBullseye;
                CurrentBentFramePass = 2;
                LastAttemptWasFirstStrikeSlip = false;
                return new MinigameOutcome(
                    isSuccess: true,
                    isPerfectFit: false,
                    isShattered: false,
                    feeEarned: 0m,
                    xpDelta: 0,
                    note: "Bent frame pass 1 aligned. Complete pass 2 (15% faster).");
            }

            bool bothBullseye = _pass1Bullseye && hitBullseye;
            CurrentBentFramePass = 1;
            return CompleteSuccessfulRepair(bothBullseye);
        }

        public MinigameOutcome AttemptBrokenArm(TempleArmSide selectedSide, TempleArmColor selectedColor)
        {
            if (!IsActive || IsCompleted)
                return MinigameOutcome.Failure("Repair session is already completed.", 0);
            if (TaskType != RepairTaskType.BrokenArm)
                return MinigameOutcome.Failure("Active repair task is not BrokenArm.", 0);

            bool exactMatch = selectedSide == RequiredArmSide && selectedColor == RequiredArmColor;
            return ResolveSinglePhaseAttempt(exactMatch, exactMatch);
        }

        /// <summary>
        /// Normalized input adapter supporting bridge/test callers:
        /// - LooseScrew: normalized torque [0..1]
        /// - BentFrame: normalized position [0..1] mapped to [-40..+40] degrees (0.5 => 0°)
        /// - BrokenArm: >= 0.85 selects required arm side and color; otherwise mismatches
        /// </summary>
        public MinigameOutcome AttemptTask(float normalizedInput)
        {
            if (!IsActive || IsCompleted)
                return MinigameOutcome.Failure("Repair session is already completed.", 0);

            switch (TaskType)
            {
                case RepairTaskType.LooseScrew:
                    return AttemptLooseScrew(normalizedInput);

                case RepairTaskType.BentFrame:
                    float angle = (normalizedInput - 0.5f) * (2.0f * BENT_FRAME_MAX_ANGLE_DEGREES);
                    return AttemptBentFrame(angle);

                case RepairTaskType.BrokenArm:
                    if (normalizedInput >= 0.85f)
                        return AttemptBrokenArm(RequiredArmSide, RequiredArmColor);

                    var wrongSide = RequiredArmSide == TempleArmSide.Left ? TempleArmSide.Right : TempleArmSide.Left;
                    return AttemptBrokenArm(wrongSide, RequiredArmColor);

                default:
                    return MinigameOutcome.Failure("Unknown repair task type.", 0);
            }
        }

        private MinigameOutcome ResolveSinglePhaseAttempt(bool hitGreen, bool hitBullseye)
        {
            if (!hitGreen)
                return RegisterStrike();

            return CompleteSuccessfulRepair(hitBullseye);
        }

        private MinigameOutcome RegisterStrike()
        {
            AttemptsUsed++;
            TorqueProgress = 0f;

            if (AttemptsUsed < MAX_ATTEMPTS)
            {
                LastAttemptWasFirstStrikeSlip = true;
                return MinigameOutcome.Failure("1st attempt slip. Second attempt available.", xpPenalty: 0);
            }

            LastAttemptWasFirstStrikeSlip = false;
            IsActive = false;
            IsCompleted = true;
            IsSuccess = false;
            IsFailed = true;
            IsPerfectRepair = false;
            BaseFeeEarned = 0m;
            PerfectTipEarned = 0m;
            UltrasonicSurchargeEarned = 0m;
            XpDelta = REPAIR_FAIL_XP;

            return MinigameOutcome.Failure("2nd attempt failed. Customer leaves unrepaired (ExitAngry).", REPAIR_FAIL_XP);
        }

        private MinigameOutcome CompleteSuccessfulRepair(bool hitBullseye)
        {
            bool isFirstAttempt = AttemptsUsed == 0;
            AttemptsUsed++;
            LastAttemptWasFirstStrikeSlip = false;

            IsActive = false;
            IsCompleted = true;
            IsSuccess = true;
            IsFailed = false;
            IsPerfectRepair = isFirstAttempt && hitBullseye;

            BaseFeeEarned = GetBaseFee(TaskType);
            PerfectTipEarned = IsPerfectRepair
                ? Math.Round(BaseFeeEarned * PERFECT_TIP_RATE, 2, MidpointRounding.AwayFromZero)
                : 0m;
            UltrasonicSurchargeEarned = HasUltrasonicDeepClean ? T2_ULTRASONIC_SURCHARGE : 0m;
            XpDelta = GetBaseSuccessXp(TaskType) + (IsPerfectRepair ? XP_PERFECT_BONUS : 0);

            string note = IsPerfectRepair
                ? "Perfect repair completed on 1st attempt (+25% tip, +5 Bonus XP)."
                : "Repair completed successfully.";

            return MinigameOutcome.Success(TotalCheckoutWithTip, XpDelta, IsPerfectRepair, note);
        }

        public CompletedRepairResult ToCompletedTicket()
        {
            if (!IsSuccess)
                return null;

            return new CompletedRepairResult(
                TaskType,
                IsPerfectRepair,
                HasRepairBenchT2,
                HasUltrasonicDeepClean,
                BaseFeeEarned,
                PerfectTipEarned,
                UltrasonicSurchargeEarned,
                TotalCheckoutSubtotal,
                TotalCheckoutWithTip,
                XpDelta);
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
