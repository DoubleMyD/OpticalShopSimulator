using Blocks.Gameplay.Stations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public enum RequestType
    {
        None = 0,
        SnellenTest = 1,
        FrameSale = 2,
        RepairJob = 3,
        AccessoryPurchase = 4
    }

    [System.Serializable]
    public struct CustomerRequest
    {
        public RequestType Type;

        // For FrameSale:
        public string FrameItemId;
        public string LensItemId;

        // For EyeExam / FrameSale — full clinical prescription:
        public EyeMeasurement TargetOD;
        public EyeMeasurement TargetOS;
        public bool RequiresAstigmatism;

        /// <summary>Legacy accessor — OD Sphere only, kept for callers that haven't migrated.</summary>
        public float TargetPrescriptionValue
        {
            get => TargetOD.Sphere;
            set => TargetOD.Sphere = value;
        }

        public bool HasMeasuredPrescription =>
            MeasuredOD.Sphere != 0f || MeasuredOD.Cylinder != 0f ||
            MeasuredOS.Sphere != 0f || MeasuredOS.Cylinder != 0f;

        public float ExpectedPrescriptionValue =>
            HasMeasuredPrescription ? MeasuredOD.Sphere : TargetPrescriptionValue;

        // For AccessoryPurchase:
        public string AccessoryItemId;

        // Measured results after exam (populated during the Snellen eye test):
        public EyeMeasurement MeasuredOD;
        public EyeMeasurement MeasuredOS;

        // Derived fields (computed at generation):
        public float ExpectedRevenue;
        public bool HasAllStock;
        public bool IsEmpty => Type == RequestType.None;

        public static CustomerRequest CreateEyeExam(
            EyeMeasurement targetOD,
            EyeMeasurement targetOS,
            bool requiresAstigmatism = false)
        {
            return new CustomerRequest
            {
                Type = RequestType.SnellenTest,
                TargetOD = targetOD,
                TargetOS = targetOS,
                RequiresAstigmatism = requiresAstigmatism,
                ExpectedRevenue = 0f,
                HasAllStock = true
            };
        }

        public static CustomerRequest CreateFrameSale(
            string frameId,
            string lensId,
            EyeMeasurement targetOD,
            EyeMeasurement targetOS,
            bool requiresAstigmatism = false)
        {
            return new CustomerRequest
            {
                Type = RequestType.FrameSale,
                FrameItemId = frameId,
                LensItemId = lensId,
                TargetOD = targetOD,
                TargetOS = targetOS,
                RequiresAstigmatism = requiresAstigmatism,
                ExpectedRevenue = 0f,
                HasAllStock = true
            };
        }

        public static CustomerRequest CreateAccessoryPurchase(string accessoryId)
        {
            return new CustomerRequest
            {
                Type = RequestType.AccessoryPurchase,
                AccessoryItemId = accessoryId,
                ExpectedRevenue = 0f,
                HasAllStock = true
            };
        }

        public static CustomerRequest CreateRepairJob()
        {
            return new CustomerRequest
            {
                Type = RequestType.RepairJob,
                ExpectedRevenue = 25f,
                HasAllStock = true
            };
        }
    }
}
