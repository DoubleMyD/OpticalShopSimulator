using UnityEngine;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Configuration asset defining gameplay parameters, reward values, tolerance windows,
    /// and tier multipliers for the Repair Workbench minigames (GDD Section 3 & 7).
    /// </summary>
    [CreateAssetMenu(fileName = "RepairWorkbenchConfig", menuName = "Blocks/Stations/RepairWorkbenchConfig")]
    public class RepairWorkbenchConfig : ScriptableObject
    {
        [Header("Economy & Reputation Rewards (GDD Section 3 & 7)")]
        [Tooltip("Standard fee charged to walk-in customer upon successful repair ($).")]
        [SerializeField] public float baseRepairFee = 25.00f;

        [Tooltip("Reputation XP awarded for a successful repair job (+5 XP per GDD Section 3).")]
        [SerializeField] public float successReputationXP = 5.0f;

        [Tooltip("Reputation XP penalty for failing a repair job (-5 XP per GDD Section 7).")]
        [SerializeField] public float failReputationXP = -5.0f;

        [Header("Task 1: Loose Screw Parameters")]
        [Tooltip("Rate at which circular meter fills while holding [E] (units/sec, 0 to 1).")]
        [SerializeField] public float screwFillRate = 0.55f;

        [Tooltip("Minimum normalized threshold of the green success zone (Tier 1).")]
        [SerializeField] public float looseScrewMinTargetT1 = 0.65f;

        [Tooltip("Maximum normalized threshold of the green success zone (Tier 1).")]
        [SerializeField] public float looseScrewMaxTargetT1 = 0.85f;

        [Tooltip("Minimum normalized threshold of the green success zone (Tier 2 Upgrade).")]
        [SerializeField] public float looseScrewMinTargetT2 = 0.50f;

        [Tooltip("Maximum normalized threshold of the green success zone (Tier 2 Upgrade).")]
        [SerializeField] public float looseScrewMaxTargetT2 = 0.90f;

        [Header("Task 2: Bent Frame Parameters")]
        [Tooltip("Oscillation speed of the needle across the dial (cycles/sec, Tier 1).")]
        [SerializeField] public float bentFrameOscillationSpeedT1 = 1.25f;

        [Tooltip("Oscillation speed of the needle across the dial (cycles/sec, Tier 2 Upgrade).")]
        [SerializeField] public float bentFrameOscillationSpeedT2 = 0.90f;

        [Tooltip("Target alignment tolerance half-width around center 0.0 (Tier 1, range [-1, 1]).")]
        [SerializeField] public float bentFrameToleranceT1 = 0.18f;

        [Tooltip("Target alignment tolerance half-width around center 0.0 (Tier 2 Upgrade).")]
        [SerializeField] public float bentFrameToleranceT2 = 0.28f;

        [Header("Task 3: Broken Arm Options")]
        [Tooltip("Available replacement arm styles for the matching task.")]
        [SerializeField] public string[] availableArmStyles = new string[]
        {
            "Classic Black Acetate",
            "Slim Wire Titanium",
            "Tortoiseshell Polymer",
            "Brushed Gold Rim",
            "Sport Matte Rubber"
        };

        [Tooltip("Number of replacement arm options presented to the player in tray.")]
        [SerializeField] public int brokenArmOptionCount = 3;

        /// <summary>
        /// Retrieves the normalized green target zone [min, max] for Loose Screw based on machine tier.
        /// </summary>
        public void GetLooseScrewTargetZone(int tier, out float min, out float max)
        {
            if (tier >= 2)
            {
                min = looseScrewMinTargetT2;
                max = looseScrewMaxTargetT2;
            }
            else
            {
                min = looseScrewMinTargetT1;
                max = looseScrewMaxTargetT1;
            }
        }

        /// <summary>
        /// Retrieves the oscillation speed for the Bent Frame needle based on machine tier.
        /// </summary>
        public float GetBentFrameOscillationSpeed(int tier)
        {
            return tier >= 2 ? bentFrameOscillationSpeedT2 : bentFrameOscillationSpeedT1;
        }

        /// <summary>
        /// Retrieves the target alignment tolerance half-width for Bent Frame based on machine tier.
        /// </summary>
        public float GetBentFrameTolerance(int tier)
        {
            return tier >= 2 ? bentFrameToleranceT2 : bentFrameToleranceT1;
        }
    }
}
