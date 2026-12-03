using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Customers
{
    public enum CustomerRequestType
    {
        PrescriptionGlasses, // Requires Snellen Exam + Lens Cutter
        FashionFrameOnly,    // Frame only, skips Snellen Exam
        GlassesRepair        // Walk-in repair bench job
    }

    /// <summary>
    /// Value Object representing a customer order or service request.
    /// </summary>
    public class CustomerOrderRequest : ValueObject
    {
        public CustomerRequestType RequestType { get; }
        public string FrameItemId { get; }
        public string LensItemId { get; }
        public string ImpulseAccessoryId { get; } // Optional impulse buy at checkout
        public int RepairTaskIndex { get; }        // 0: Loose Screw, 1: Bent Frame, 2: Broken Arm

        public bool RequiresEyeExam => RequestType == CustomerRequestType.PrescriptionGlasses;
        public bool RequiresLensCutting => RequestType == CustomerRequestType.PrescriptionGlasses || RequestType == CustomerRequestType.FashionFrameOnly;
        public bool IsRepair => RequestType == CustomerRequestType.GlassesRepair;

        public CustomerOrderRequest(
            CustomerRequestType requestType,
            string frameItemId,
            string lensItemId = null,
            string impulseAccessoryId = null,
            int repairTaskIndex = 0)
        {
            RequestType = requestType;
            FrameItemId = frameItemId;
            LensItemId = lensItemId;
            ImpulseAccessoryId = impulseAccessoryId;
            RepairTaskIndex = repairTaskIndex;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return RequestType;
            yield return FrameItemId ?? string.Empty;
            yield return LensItemId ?? string.Empty;
            yield return ImpulseAccessoryId ?? string.Empty;
            yield return RepairTaskIndex;
        }
    }

    /// <summary>
    /// Value Object representing optical prescription parameters per GDD Section 7.1.
    /// </summary>
    public class Prescription : ValueObject
    {
        public float SphereOD { get; }
        public float SphereOS { get; }
        public float CylinderOD { get; }
        public float CylinderOS { get; }
        public int AxisOD { get; }
        public int AxisOS { get; }
        public bool IsMeasured { get; }
        public bool IsPerfectFit { get; }
        public bool IsSloppyFit { get; }

        public Prescription(
            float sphereOD,
            float sphereOS,
            float cylinderOD = 0f,
            float cylinderOS = 0f,
            int axisOD = 0,
            int axisOS = 0,
            bool isMeasured = false,
            bool isPerfectFit = false,
            bool isSloppyFit = false)
        {
            SphereOD = sphereOD;
            SphereOS = sphereOS;
            CylinderOD = cylinderOD;
            CylinderOS = cylinderOS;
            AxisOD = axisOD;
            AxisOS = axisOS;
            IsMeasured = isMeasured;
            IsPerfectFit = isPerfectFit;
            IsSloppyFit = isSloppyFit;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return SphereOD;
            yield return SphereOS;
            yield return CylinderOD;
            yield return CylinderOS;
            yield return AxisOD;
            yield return AxisOS;
            yield return IsMeasured;
            yield return IsPerfectFit;
            yield return IsSloppyFit;
        }
    }
}

