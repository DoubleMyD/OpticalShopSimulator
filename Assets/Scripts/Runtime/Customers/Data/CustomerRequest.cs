using Blocks.Gameplay.Stations;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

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
        public bool IsFashionFrame; // GDD D22: skips Snellen eye test, goes directly to desk crafting/checkout

        /// <summary>Returns true if this request requires an eye exam (Snellen test) before fulfillment.</summary>
        public bool RequiresExam => Type == RequestType.SnellenTest || (Type == RequestType.FrameSale && !IsFashionFrame);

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
        public bool ExamCompleted;
        public bool IsPerfectFit;
        public bool IsSloppyFit;
        public SnellenExamQuality ExamQuality;

        // Repair Bench ticket data (populated when RepairWorkbenchStation completes):
        public DomainRepairTaskType RepairTaskType;
        public bool HasRepairTaskAssigned;
        public bool RepairCompleted;
        public bool IsFirstAttemptPerfectRepair;
        public bool HasUltrasonicDeepClean;
        public float RepairBaseFee;
        public float RepairPerfectTip;
        public float RepairUltrasonicSurcharge;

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

        public static CustomerRequest CreateFashionFrameSale(string frameId, string lensId)
        {
            return new CustomerRequest
            {
                Type = RequestType.FrameSale,
                FrameItemId = frameId,
                LensItemId = lensId,
                IsFashionFrame = true,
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

        public static CustomerRequest CreateRepairJob(DomainRepairTaskType? taskType = null)
        {
            DomainRepairTaskType resolvedTask = taskType ?? DomainRepairTaskType.LooseScrew;
            float baseFee = (float)RepairBenchSession.GetBaseFee(resolvedTask);
            return new CustomerRequest
            {
                Type = RequestType.RepairJob,
                RepairTaskType = resolvedTask,
                HasRepairTaskAssigned = taskType.HasValue,
                ExpectedRevenue = baseFee,
                RepairBaseFee = baseFee,
                HasAllStock = true
            };
        }
    }
}
