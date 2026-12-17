using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Domain.Customers
{
    public enum CustomerRequestType
    {
        PrescriptionGlasses, // Mandatory Snellen Exam + Lens Cutter + Checkout (GDD §6)
        GlassesRepair        // Walk-in repair bench job + Checkout (GDD §7.3)
    }

    public enum ForcedPaymentMethod
    {
        None,
        Cash,
        CardPos
    }

    public enum ImpulseOverrideMode
    {
        Normal,
        Disabled,
        GuaranteedIfInStock
    }

    /// <summary>
    /// Value Object representing a customer order or service request.
    /// </summary>
    public class CustomerOrderRequest : ValueObject
    {
        public CustomerRequestType RequestType { get; }
        public string FrameItemId { get; }
        public string LensItemId { get; }
        public string ImpulseAccessoryId { get; } // Optional impulse buy resolved at checkout
        public int RepairTaskIndex { get; }        // 0: Loose Screw, 1: Bent Frame, 2: Broken Arm
        public bool ForceFairPrice { get; }
        public ForcedPaymentMethod ForcedPayment { get; }
        public ImpulseOverrideMode ImpulseOverride { get; }
        public bool ForceSphereOnlyExam { get; }
        public bool IsScriptedTutorial { get; }
        public int ScriptedSlotNumber { get; }

        public bool RequiresEyeExam => RequestType == CustomerRequestType.PrescriptionGlasses;
        public bool RequiresLensCutting => RequestType == CustomerRequestType.PrescriptionGlasses;
        public bool IsRepair => RequestType == CustomerRequestType.GlassesRepair;
        public bool HasGeneratedOpticalOrder =>
            RequestType == CustomerRequestType.PrescriptionGlasses
            && !string.IsNullOrEmpty(FrameItemId)
            && !string.IsNullOrEmpty(LensItemId);

        public RepairTaskType RepairTask =>
            (RepairTaskType)Math.Max(0, Math.Min(2, RepairTaskIndex));

        public CustomerOrderRequest(
            CustomerRequestType requestType,
            string frameItemId,
            string lensItemId = null,
            string impulseAccessoryId = null,
            int repairTaskIndex = 0,
            bool forceFairPrice = false,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None,
            ImpulseOverrideMode impulseOverride = ImpulseOverrideMode.Normal,
            bool forceSphereOnlyExam = false,
            bool isScriptedTutorial = false,
            int scriptedSlotNumber = 0)
        {
            RequestType = requestType;
            FrameItemId = frameItemId;
            LensItemId = lensItemId;
            ImpulseAccessoryId = impulseAccessoryId;
            RepairTaskIndex = repairTaskIndex;
            ForceFairPrice = forceFairPrice;
            ForcedPayment = forcedPayment;
            ImpulseOverride = impulseOverride;
            ForceSphereOnlyExam = forceSphereOnlyExam;
            IsScriptedTutorial = isScriptedTutorial;
            ScriptedSlotNumber = scriptedSlotNumber;
        }

        public CustomerOrderRequest WithOpticalSkus(string frameItemId, string lensItemId)
        {
            return new CustomerOrderRequest(
                RequestType,
                frameItemId,
                lensItemId,
                ImpulseAccessoryId,
                RepairTaskIndex,
                ForceFairPrice,
                ForcedPayment,
                ImpulseOverride,
                ForceSphereOnlyExam,
                IsScriptedTutorial,
                ScriptedSlotNumber);
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return RequestType;
            yield return FrameItemId ?? string.Empty;
            yield return LensItemId ?? string.Empty;
            yield return ImpulseAccessoryId ?? string.Empty;
            yield return RepairTaskIndex;
            yield return ForceFairPrice;
            yield return ForcedPayment;
            yield return ImpulseOverride;
            yield return ForceSphereOnlyExam;
            yield return IsScriptedTutorial;
            yield return ScriptedSlotNumber;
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

