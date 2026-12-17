using UnityEngine;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Configuration asset defining Master GDD §§3, 7.3, 20.5 parameters, tiered fees,
    /// XP rewards, and tolerance windows for the Repair Workbench minigames.
    /// </summary>
    [CreateAssetMenu(fileName = "RepairWorkbenchConfig", menuName = "Blocks/Stations/RepairWorkbenchConfig")]
    public class RepairWorkbenchConfig : ScriptableObject
    {
        [Header("Economy & Reputation Rewards (GDD §§3, 7.3)")]
        [SerializeField] public float looseScrewFee = (float)DomainRepairSession.FEE_LOOSE_SCREW;
        [SerializeField] public float bentFrameFee = (float)DomainRepairSession.FEE_BENT_FRAME;
        [SerializeField] public float brokenArmFee = (float)DomainRepairSession.FEE_BROKEN_ARM;
        [SerializeField] public float ultrasonicDeepCleanSurcharge = (float)DomainRepairSession.T2_ULTRASONIC_SURCHARGE;
        [SerializeField] public float perfectTipRate = (float)DomainRepairSession.PERFECT_TIP_RATE;

        [SerializeField] public int looseScrewXp = DomainRepairSession.XP_LOOSE_SCREW;
        [SerializeField] public int bentFrameXp = DomainRepairSession.XP_BENT_FRAME;
        [SerializeField] public int brokenArmXp = DomainRepairSession.XP_BROKEN_ARM;
        [SerializeField] public int perfectBonusXp = DomainRepairSession.XP_PERFECT_BONUS;
        [SerializeField] public int failReputationXp = DomainRepairSession.REPAIR_FAIL_XP;

        [Header("Two-Strike Tolerance & T2 Upgrade (GDD §§7.3, 20.5)")]
        [SerializeField] public int maxAttempts = DomainRepairSession.MAX_ATTEMPTS;
        [SerializeField] public float t2ZoneExpansionMultiplier = DomainRepairSession.T2_ZONE_EXPANSION_MULTIPLIER;

        [Header("Task 1: Loose Screw Parameters (GDD §20.5)")]
        [SerializeField] public float looseScrewFillDurationSeconds = DomainRepairSession.LOOSE_SCREW_FILL_DURATION_SECONDS;
        [SerializeField] public float looseScrewGreenCenter = DomainRepairSession.LOOSE_SCREW_BASE_GREEN_CENTER;
        [SerializeField] public float looseScrewGreenWidth = DomainRepairSession.LOOSE_SCREW_BASE_GREEN_WIDTH;
        [SerializeField] public float looseScrewBullseyeCenter = DomainRepairSession.LOOSE_SCREW_BASE_BULLSEYE_CENTER;
        [SerializeField] public float looseScrewBullseyeWidth = DomainRepairSession.LOOSE_SCREW_BASE_BULLSEYE_WIDTH;

        [Header("Task 2: Bent Frame Parameters (GDD §20.5)")]
        [SerializeField] public float bentFrameMaxAngleDegrees = DomainRepairSession.BENT_FRAME_MAX_ANGLE_DEGREES;
        [SerializeField] public float bentFrameBasePeriodSeconds = DomainRepairSession.BENT_FRAME_BASE_PERIOD_SECONDS;
        [SerializeField] public float bentFrameSecondPassSpeedMultiplier = DomainRepairSession.BENT_FRAME_SECOND_PASS_SPEED_MULTIPLIER;
        [SerializeField] public float bentFrameBaseGreenHalfAngle = DomainRepairSession.BENT_FRAME_BASE_GREEN_HALF_ANGLE;
        [SerializeField] public float bentFrameBaseBullseyeHalfAngle = DomainRepairSession.BENT_FRAME_BASE_BULLSEYE_HALF_ANGLE;

        [Header("Task 3: Broken Arm Parameters (GDD §20.5)")]
        [SerializeField] public int brokenArmOptionCount = 6;

        public float GetBaseFee(DomainRepairTaskType taskType) => taskType switch
        {
            DomainRepairTaskType.LooseScrew => looseScrewFee,
            DomainRepairTaskType.BentFrame => bentFrameFee,
            DomainRepairTaskType.BrokenArm => brokenArmFee,
            _ => looseScrewFee
        };

        public int GetBaseSuccessXp(DomainRepairTaskType taskType) => taskType switch
        {
            DomainRepairTaskType.LooseScrew => looseScrewXp,
            DomainRepairTaskType.BentFrame => bentFrameXp,
            DomainRepairTaskType.BrokenArm => brokenArmXp,
            _ => looseScrewXp
        };

        public void GetLooseScrewGreenZone(int tier, out float min, out float max)
        {
            float width = looseScrewGreenWidth * (tier >= 2 ? t2ZoneExpansionMultiplier : 1f);
            min = looseScrewGreenCenter - (width * 0.5f);
            max = looseScrewGreenCenter + (width * 0.5f);
        }

        public void GetLooseScrewBullseyeZone(int tier, out float min, out float max)
        {
            float width = looseScrewBullseyeWidth * (tier >= 2 ? t2ZoneExpansionMultiplier : 1f);
            min = looseScrewBullseyeCenter - (width * 0.5f);
            max = looseScrewBullseyeCenter + (width * 0.5f);
        }

        public float GetBentFrameGreenHalfAngle(int tier)
        {
            return bentFrameBaseGreenHalfAngle * (tier >= 2 ? t2ZoneExpansionMultiplier : 1f);
        }

        public float GetBentFrameBullseyeHalfAngle(int tier)
        {
            return bentFrameBaseBullseyeHalfAngle * (tier >= 2 ? t2ZoneExpansionMultiplier : 1f);
        }
    }
}
