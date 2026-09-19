using System;
using UnityEngine;
using UnityEngine.Assertions.Comparers;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Data structure representing a fully cut and assembled pair of optical glasses (GDD Section 4 & 7).
    /// 
    /// ROLE IN THE SIMULATION:
    /// In Optical Shop Simulator, customers do not purchase raw un-cut lenses and raw frames separately.
    /// Instead, the player operates the Lens Cutter Machine to shape the lenses to fit the frame outline,
    /// creating an assembled finished product: Glasses. This struct encapsulates all properties of the finished pair.
    /// </summary>
    [Serializable]
    public struct GlassesItemData
    {
        [Tooltip("The catalog ItemId of the frame used (e.g., 'frame_plastic_round', 'frame_metal_aviator').")]
        public string FrameItemId;

        [Tooltip("The catalog ItemId of the cut lenses installed (e.g., 'lens_clear', 'lens_bluecut', 'lens_photochromic').")]
        public string LensItemId;

        [Tooltip("Optical prescription focal value in diopters.")]
        public float PrescriptionValue;

        [Tooltip("Whether the lenses were cut with Perfect Fit calibration (|F_current - F_target| <= 0.02), granting 1.5x price multiplier.")]
        public bool IsPerfectFit;

        [Tooltip("The calculated base retail price of the assembled glasses (Frame Retail + Lens Retail * PerfectFit Multiplier).")]
        public float CalculatedRetailPrice;

        public GlassesItemData(string frameId, string lensId, float prescriptionValue = 0f, bool isPerfectFit = false, float calculatedRetailPrice = 0f)
        {
            FrameItemId = frameId;
            LensItemId = lensId;
            PrescriptionValue = prescriptionValue;
            IsPerfectFit = isPerfectFit;
            CalculatedRetailPrice = calculatedRetailPrice;
        }

        /// <summary>
        /// Generates a standardized composite identifier for this pair of glasses.
        /// </summary>
        public string CompositeId => $"glasses_{FrameItemId}_{LensItemId}";

        /// <summary>
        /// Formats a user-friendly display name for UI tooltips and interaction prompts.
        /// </summary>
        public string GetDisplayName()
        {
            string frameName = !string.IsNullOrEmpty(FrameItemId) ? FrameItemId.Replace("frame_", "").Replace("_", " ") : "Frame";
            string lensName = !string.IsNullOrEmpty(LensItemId) ? LensItemId.Replace("lens_", "").Replace("_", " ") : "Lens";
            string prescriptionStr = $"{PrescriptionValue:+0.00;-0.00;0.00} D";
            string fitTag = IsPerfectFit ? " (Perfect Fit)" : "(Normal Fit)";
            return $"Glasses [{frameName} + {lensName}] {prescriptionStr} : {fitTag}";
        }
    }
}
