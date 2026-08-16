using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Payload for the Snellen Eye Test minigame. Carries phoropter data and customer prescription info.
    ///</summary>
    public class ExamChairData
    {
        public Transform PhoropterTransform;
        public Transform ChairTransform;
        public float TargetPrescriptionValue; // hidden target the player must match
        public bool IsPerfectFit => Mathf.Abs(currentValue - targetPrescription) <= 0.1f;

        private readonly float targetPrescription;
        private float currentValue;

        public ExamChairData(Transform phoropter, Transform chair, float targetValue)
        {
            PhoropterTransform = phoropter;
            ChairTransform = chair;
            TargetPrescriptionValue = targetValue;
            targetPrescription = targetValue;
            currentValue = targetValue; // start at target for convenience
        }

        public void UpdateLensValue(float value)
        {
            currentValue = value;
        }

        /// <summary>
        /// Called when player stops the lens dial. Returns true if within tolerance (standard success).
        /// </summary>
        public bool CompleteWithTolerance(float tolerance = 0.5f)
        {
            return Mathf.Abs(currentValue - targetPrescription) <= tolerance;
        }

        /// <summary>
        /// Called when player stops the lens dial at exact target (Perfect Fit bonus).
        /// </summary>
        public bool CompletePerfect()
        {
            return Mathf.Abs(currentValue - targetPrescription) <= 0.1f;
        }

        /// <summary>
        /// Generates a new prescription ticket from this exam session.
        /// </summary>
        public PrescriptionTicket GenerateTicket(bool perfectFit)
        {
            return new PrescriptionTicket
            {
                MyopiaValue = targetPrescription,
                PerfectFit = perfectFit
            };
        }
    }

    public struct PrescriptionTicket
    {
        public float MyopiaValue;
        public bool PerfectFit;
        public bool Success;
    }
}
