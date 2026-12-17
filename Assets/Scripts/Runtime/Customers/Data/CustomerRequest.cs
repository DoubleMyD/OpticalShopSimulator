using System;
using Blocks.Gameplay.Stations;
using OpticalShop.Domain.Stations.Repair;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Customers
{
    public enum RequestType
    {
        None = 0,
        [Obsolete("Retired per GDD §6 / WF-004: every optical customer takes the Snellen exam under FrameSale.")]
        SnellenTest = 1,
        FrameSale = 2,
        RepairJob = 3,
        [Obsolete("Retired per GDD §§6 & 7.4 / WF-004: accessories are countertop checkout impulse add-ons only.")]
        AccessoryPurchase = 4
    }

    [Serializable]
    public struct CustomerRequest
    {
        public RequestType Type;

        // For FrameSale (every optical customer takes Snellen Exam + Lens Cutter + Checkout):
        public string FrameItemId;
        public string LensItemId;
        [Obsolete("Retired per GDD §6 / WF-004: fashion frames skipping the eye exam are retired.")]
        public bool IsFashionFrame;

        /// <summary>Returns true if this request requires an eye exam (Snellen test) before fulfillment.</summary>
        public bool RequiresExam => Type == RequestType.FrameSale;

        /// <summary>True when an optical customer has arrived at the shop before entering FrontDeskOrderState to roll SKUs.</summary>
        public bool IsPendingFrontDeskOrder =>
            Type == RequestType.FrameSale
            && (string.IsNullOrEmpty(FrameItemId) || string.IsNullOrEmpty(LensItemId));

        // For FrameSale — full clinical prescription:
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

        // Legacy field kept for serialization layout compatibility (impulse accessories are resolved at Checkout)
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

        public static CustomerRequest CreatePendingOpticalOrder()
        {
            return new CustomerRequest
            {
                Type = RequestType.FrameSale,
                FrameItemId = string.Empty,
                LensItemId = string.Empty,
                ExpectedRevenue = 0f,
                HasAllStock = false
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
