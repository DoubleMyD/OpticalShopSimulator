using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Configuration asset defining physical parameters and mathematical balancing
    /// for the Lens Cutter Machine minigame (GDD Section 7).
    /// </summary>
    [CreateAssetMenu(fileName = "LensCutterConfig", menuName = "Stations/Lens Cutter Config")]
    public class LensCutterConfig : ScriptableObject
    {
        [Header("Cutting Rates (% per second)")]
        [Tooltip("Standard cutting rate R_cut when cutting at full speed without damping (GDD spec: 15%/sec).")]
        public float normalCuttingRate = 15f;

        [Tooltip("Damped cutting rate when the player holds [Space] to control thermal friction (GDD spec: 5%/sec).")]
        public float dampedCuttingRate = 5f;

        [Header("Machine Cooling Rates (% per second)")]
        [Tooltip("Cooling coefficient K_cooling for Tier 1 standard workbench cutter (GDD spec: 8%/sec).")]
        public float tier1CoolingRate = 8f;

        [Tooltip("Cooling coefficient K_cooling for Tier 2 upgraded industrial cutter (GDD spec: 14%/sec).")]
        public float tier2CoolingRate = 14f;

        [Header("Material Thermal Stress Multipliers (C_material)")]
        [Tooltip("Stress coefficient for Plastic frames / Clear lenses (GDD spec: 1.0).")]
        public float plasticStressMultiplier = 1.0f;

        [Tooltip("Stress coefficient for Metal frames / Blue-Cut lenses (GDD spec: 1.4).")]
        public float metalStressMultiplier = 1.4f;

        [Tooltip("Stress coefficient for Acetate frames / Photochromic lenses (GDD spec: 2.2).")]
        public float acetateStressMultiplier = 2.2f;

        [Header("Shatter Thresholds")]
        [Tooltip("Stress level S(t) above which the shatter risk activates (GDD spec: 75%).")]
        public float shatterStressThreshold = 75f;

        [Tooltip("Maximum allowed mechanical stress meter value (100%).")]
        public float maxStress = 100f;

        /// <summary>
        /// Retrieves the cooling rate K_cooling based on the machine's progression tier.
        /// </summary>
        /// <param name="tier">Machine upgrade tier (1 or 2).</param>
        public float GetCoolingRate(int tier)
        {
            return tier >= 2 ? tier2CoolingRate : tier1CoolingRate;
        }

        /// <summary>
        /// Determines the material stress multiplier C_material from an item category or itemId string.
        /// </summary>
        public float GetMaterialMultiplier(string frameItemId, string lensItemId)
        {
            string combined = (frameItemId + "_" + lensItemId).ToLowerInvariant();

            if (combined.Contains("acetate") || combined.Contains("photochromic"))
                return acetateStressMultiplier;

            if (combined.Contains("metal") || combined.Contains("blue"))
                return metalStressMultiplier;

            return plasticStressMultiplier;
        }

        /// <summary>
        /// Calculates the continuous shatter probability per second according to GDD Section 7:
        /// P_shatter = (S(t) - 75) / 100 when S(t) > 75%.
        /// </summary>
        public float CalculateShatterProbabilityPerSecond(float currentStress)
        {
            if (currentStress <= shatterStressThreshold) return 0f;
            return Mathf.Clamp01((currentStress - shatterStressThreshold) / 100f);
        }
    }
}
