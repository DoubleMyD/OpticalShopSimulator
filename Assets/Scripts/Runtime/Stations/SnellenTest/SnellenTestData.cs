using System;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    [Serializable]
    public struct EyeMeasurement
    {
        public float Sphere;   // -12.00 to +8.00 D
        public float Cylinder; // -4.00 to 0.00 D
        public float Axis;     // 0 to 180 deg

        public EyeMeasurement(float sphere, float cylinder = 0f, float axis = 0f)
        {
            Sphere = sphere;
            Cylinder = cylinder;
            Axis = axis;
        }

        public override string ToString() => $"SPH {Sphere:+0.00;-0.00;0.00} CYL {Cylinder:+0.00;-0.00;0.00} AXIS {Axis:0}°";
    }

    /// <summary>
    /// Payload for the Snellen Eye Test minigame. Carries phoropter data and customer prescription info.
    /// Supports multi-axis (Sphere, Cylinder, Axis) for both Right (OD) and Left (OS) eyes.
    /// </summary>
    public class SnellenTestData
    {
        public Transform PhoropterTransform;
        public Transform ChairTransform;

        // Legacy accessors mapped to OD Sphere
        public float TargetPrescriptionValue
        {
            get => TargetOD.Sphere;
            set => TargetOD.Sphere = value;
        }

        public EyeMeasurement TargetOD;
        public EyeMeasurement TargetOS;

        public EyeMeasurement MeasuredOD;
        public EyeMeasurement MeasuredOS;

        public bool RequiresAstigmatism;

        public bool IsPerfectFit => Mathf.Abs(MeasuredOD.Sphere - TargetOD.Sphere) <= 0.1f;

        public SnellenTestData(Transform phoropter, Transform chair, float targetValue)
        {
            PhoropterTransform = phoropter;
            ChairTransform = chair;
            TargetOD = new EyeMeasurement(targetValue);
            TargetOS = new EyeMeasurement(targetValue);
            MeasuredOD = new EyeMeasurement(0f);
            MeasuredOS = new EyeMeasurement(0f);
            RequiresAstigmatism = false;
        }

        public SnellenTestData(Transform phoropter, Transform chair, EyeMeasurement targetOD, EyeMeasurement targetOS, bool requiresAstigmatism = false)
        {
            PhoropterTransform = phoropter;
            ChairTransform = chair;
            TargetOD = targetOD;
            TargetOS = targetOS;
            MeasuredOD = new EyeMeasurement(0f);
            MeasuredOS = new EyeMeasurement(0f);
            RequiresAstigmatism = requiresAstigmatism;
        }

        public PrescriptionTicket GenerateTicket(bool perfectFit, bool success = true)
        {
            return new PrescriptionTicket
            {
                MyopiaValue = MeasuredOD.Sphere, // legacy field reads measured value
                MeasuredOD = MeasuredOD,
                MeasuredOS = MeasuredOS,
                TargetOD = TargetOD,
                TargetOS = TargetOS,
                PerfectFit = perfectFit,
                Success = success
            };
        }
    }

    [Serializable]
    public struct PrescriptionTicket
    {
        public float MyopiaValue; // Legacy single-value compatibility (OD Sphere)
        public EyeMeasurement MeasuredOD;
        public EyeMeasurement MeasuredOS;
        public EyeMeasurement TargetOD;
        public EyeMeasurement TargetOS;
        public bool PerfectFit;
        public bool Success;
    }
}
