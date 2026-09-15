using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public static class CustomerRequestGenerator
    {
        // Weight distributions by reputation level. Each row sums to 1.0f.
        private static readonly float[,] weights = {
            // EyeExam, FrameSale, RepairJob, AccessoryPurchase
            {   0.40f,  0.35f,   0.15f,     0.10f    }, // Rep 1
            {   0.30f,  0.35f,   0.20f,     0.15f    }, // Rep 2+
        };

        // ponytail: no local string arrays — item IDs come directly from the catalog already loaded by EconomyManager
        private static string[] GetFrameIds() =>
            EconomyManager.Instance?.GetItemsByCategory(ItemCategory.FramePlastic)
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.FrameMetal))
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.FramePremiumAcetate))
                .Select(x => x.itemId).ToArray()
            ?? Array.Empty<string>();

        private static string[] GetLensIds() =>
            EconomyManager.Instance?.GetItemsByCategory(ItemCategory.LensClear)
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.LensBlueCut))
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.LensPhotochromic))
                .Select(x => x.itemId).ToArray()
            ?? Array.Empty<string>();

        private static string[] GetAccessoryIds() =>
            EconomyManager.Instance?.GetItemsByCategory(ItemCategory.AccessoryMicrofiberCloth)
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.AccessoryCleaningSpray))
                .Concat(EconomyManager.Instance.GetItemsByCategory(ItemCategory.AccessoryCase))
                .Select(x => x.itemId).ToArray()
            ?? Array.Empty<string>();

        public static CustomerRequest Generate(int reputationLevel)
        {
            int weightRow = (reputationLevel >= 2) ? 1 : 0;
            float roll = UnityEngine.Random.value;

            for (int i = 0; i < weights.GetLength(1); i++)
            {
                roll -= weights[weightRow, i];
                if (roll <= 0f)
                {
                    switch ((RequestType)i)
                    {
                        case RequestType.EyeExam:
                            return GenerateEyeExam();
                        case RequestType.FrameSale:
                            return GenerateFrameSale(reputationLevel);
                        case RequestType.RepairJob:
                            return CustomerRequest.CreateRepairJob();
                        case RequestType.AccessoryPurchase:
                            return GenerateAccessoryPurchase();
                    }
                }
            }

            // Fallback
            return GenerateEyeExam();
        }

        public static CustomerRequest Generate(int reputationLevel, IEnumerable<RequestType> allowList)
        {
            if (allowList == null || !allowList.Any())
                return Generate(reputationLevel);

            HashSet<RequestType> allowed = new HashSet<RequestType>(allowList);
            int weightRow = (reputationLevel >= 2) ? 1 : 0;

            float sum = 0f;
            for (int i = 0; i < weights.GetLength(1); i++)
            {
                if (allowed.Contains((RequestType)i))
                    sum += weights[weightRow, i];
            }

            if (sum <= 0f)
                return Generate(reputationLevel);

            float roll = UnityEngine.Random.value * sum;

            for (int i = 0; i < weights.GetLength(1); i++)
            {
                if (!allowed.Contains((RequestType)i))
                    continue;

                roll -= weights[weightRow, i];
                if (roll <= 0f)
                {
                    switch ((RequestType)i)
                    {
                        case RequestType.EyeExam:
                            return GenerateEyeExam();
                        case RequestType.FrameSale:
                            return GenerateFrameSale(reputationLevel);
                        case RequestType.RepairJob:
                            return CustomerRequest.CreateRepairJob();
                        case RequestType.AccessoryPurchase:
                            return GenerateAccessoryPurchase();
                    }
                }
            }

            var fallback = allowed.First();
            return fallback switch
            {
                RequestType.EyeExam => GenerateEyeExam(),
                RequestType.FrameSale => GenerateFrameSale(reputationLevel),
                RequestType.RepairJob => CustomerRequest.CreateRepairJob(),
                RequestType.AccessoryPurchase => GenerateAccessoryPurchase(),
                _ => GenerateEyeExam()
            };
        }

        private static CustomerRequest GenerateEyeExam()
        {
            float target = UnityEngine.Random.Range(-5f, 5f);
            var request = CustomerRequest.CreateEyeExam(target);
            request.ExpectedRevenue = EstimateFrameSaleRevenue(1);
            return request;
        }

        private static CustomerRequest GenerateFrameSale(int reputationLevel)
        {
            string frameId = PickFrameForRep(reputationLevel);
            string lensId = PickLensForRep(reputationLevel);
            if (string.IsNullOrEmpty(frameId) || string.IsNullOrEmpty(lensId))
            {
                Debug.LogWarning("[CustomerRequestGenerator] No frame or lens items found in catalog. Check SItemCatalog entries and their ItemCategory.");
                return GenerateEyeExam();
            }
            float target = UnityEngine.Random.Range(-5f, 5f);
            var request = CustomerRequest.CreateFrameSale(frameId, lensId, target);
            request.ExpectedRevenue = EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
            return request;
        }

        private static CustomerRequest GenerateAccessoryPurchase()
        {
            string[] ids = GetAccessoryIds();
            if (ids.Length == 0)
            {
                Debug.LogWarning("[CustomerRequestGenerator] No accessory items found in catalog. Check SItemCatalog entries and their ItemCategory.");
                return GenerateEyeExam();
            }

            // Default to uniform weight; keep the original 3-slot weighting if exactly 3 accessories
            float[] accessoryWeights = ids.Length == 3
                ? new[] { 0.3f, 0.45f, 0.25f } // cloth, spray, case
                : Enumerable.Repeat(1f / ids.Length, ids.Length).ToArray();

            float roll = UnityEngine.Random.value;
            int idx = ids.Length - 1;
            for (int i = 0; i < accessoryWeights.Length; i++)
            {
                roll -= accessoryWeights[i];
                if (roll <= 0f) { idx = i; break; }
            }

            var request = CustomerRequest.CreateAccessoryPurchase(ids[idx]);
            request.ExpectedRevenue = EconomyManager.Instance?.GetSalePrice(ids[idx]) ?? 0f;
            return request;
        }

        private static string PickFrameForRep(int rep)
        {
            string[] ids = GetFrameIds();
            if (ids.Length == 0) return string.Empty;
            if (rep >= 4) return ids[UnityEngine.Random.Range(0, ids.Length)];
            if (rep >= 2) return ids[UnityEngine.Random.Range(0, Mathf.Min(3, ids.Length))];
            return ids[UnityEngine.Random.Range(0, Mathf.Min(2, ids.Length))];
        }

        private static string PickLensForRep(int rep)
        {
            string[] ids = GetLensIds();
            if (ids.Length == 0) return string.Empty;
            if (rep >= 5) return ids[UnityEngine.Random.Range(0, ids.Length)];
            if (rep >= 3) return ids[UnityEngine.Random.Range(0, Mathf.Min(2, ids.Length))];
            return ids[0]; // lowest-tier lens = first entry in catalog (LensClear)
        }

        private static float EstimateSalePrice(string itemId) =>
            EconomyManager.Instance?.GetSalePrice(itemId) ?? 0f;

        private static float EstimateFrameSaleRevenue(int rep) =>
            EstimateSalePrice(PickFrameForRep(rep)) + EstimateSalePrice(PickLensForRep(rep));
    }
}
