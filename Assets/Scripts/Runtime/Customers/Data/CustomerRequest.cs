using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public enum RequestType
    {
        EyeExam,
        FrameSale,
        RepairJob,
        AccessoryPurchase
    }

    [System.Serializable]
    public struct CustomerRequest
    {
        public RequestType Type;

        // For FrameSale:
        public string FrameItemId;
        public string LensItemId;

        // For EyeExam:
        public float TargetPrescriptionValue;

        // For AccessoryPurchase:
        public string AccessoryItemId;

        // Derived fields (computed at generation):
        public float ExpectedRevenue;
        public bool HasAllStock;

        public static CustomerRequest CreateEyeExam(float targetPrescription)
        {
            return new CustomerRequest
            {
                Type = RequestType.EyeExam,
                TargetPrescriptionValue = targetPrescription,
                ExpectedRevenue = 0f,
                HasAllStock = true
            };
        }

        public static CustomerRequest CreateFrameSale(string frameId, string lensId, float targetPrescription)
        {
            return new CustomerRequest
            {
                Type = RequestType.FrameSale,
                FrameItemId = frameId,
                LensItemId = lensId,
                TargetPrescriptionValue = targetPrescription,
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
