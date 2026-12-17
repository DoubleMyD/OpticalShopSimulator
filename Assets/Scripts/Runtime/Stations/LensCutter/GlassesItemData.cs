using System;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Data structure representing a fully cut and assembled pair of optical glasses (GDD §§4 &amp; 7).
    /// Checkout applies Perfect Fit tips (+50%) and Sloppy Fit discounts (D16); no multiplier is baked in at the cutter.
    /// </summary>
    [Serializable]
    public struct GlassesItemData
    {
        [Tooltip("The catalog ItemId of the frame used (e.g., 'frame_plastic_square', 'frame_metal_aviator').")]
        public string FrameItemId;

        [Tooltip("The catalog ItemId of the cut lenses installed (e.g., 'lens_clear', 'lens_bluecut', 'lens_photochromic').")]
        public string LensItemId;

        [Tooltip("Optical prescription focal value in diopters.")]
        public float PrescriptionValue;

        [Tooltip("Whether the Snellen eye exam achieved Perfect Fit (eligible for +50% tip & +15 XP at Checkout).")]
        public bool IsPerfectFit;

        [Tooltip("Whether the Snellen eye exam resulted in Sloppy Fit (D16 discount applied at Checkout).")]
        public bool IsSloppyFit;

        [Tooltip("Configured base retail price of the assembled glasses (Frame Retail + Lens Retail, before Checkout modifiers).")]
        public float CalculatedRetailPrice;

        [Tooltip("Optional reserved order ID associated with these assembled glasses.")]
        public string OrderId;

        [Tooltip("Optional customer ID associated with these assembled glasses.")]
        public string CustomerId;

        public GlassesItemData(
            string frameId,
            string lensId,
            float prescriptionValue = 0f,
            bool isPerfectFit = false,
            float calculatedRetailPrice = 0f,
            bool isSloppyFit = false,
            string orderId = null,
            string customerId = null)
        {
            FrameItemId = frameId;
            LensItemId = lensId;
            PrescriptionValue = prescriptionValue;
            IsPerfectFit = isPerfectFit;
            IsSloppyFit = isSloppyFit;
            CalculatedRetailPrice = calculatedRetailPrice;
            OrderId = orderId;
            CustomerId = customerId;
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
            string fitTag = IsPerfectFit
                ? "(Perfect Fit)"
                : (IsSloppyFit ? "(Sloppy Fit)" : "(Standard Fit)");
            return $"Glasses [{frameName} + {lensName}] {prescriptionStr} : {fitTag}";
        }
    }
}

