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

        private static readonly string[] frameIds = {
            "frame_plastic_square",
            "frame_plastic_round",
            "frame_metal_square",
            "frame_metal_aviator",
            "frame_acetate_square"
        };

        private static readonly string[] lensIds = {
            "lens_clear",
            "lens_bluecut",
            "lens_photochromic"
        };

        private static readonly string[] accessoryIds = {
            "acc_microfiber_cloth",
            "acc_cleaning_spray",
            "acc_case"
        };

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

            // Collect allowed weights and renormalize
            float sum = 0f;
            for (int i = 0; i < weights.GetLength(1); i++)
            {
                if (allowed.Contains((RequestType)i))
                    sum += weights[weightRow, i];
            }

            // All allowed types have zero weight — fall back to random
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

            // Fallback (shouldn't reach here due to renormalization)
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
            var request = CustomerRequest.CreateFrameSale(frameId, lensId);
            request.ExpectedRevenue = EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
            return request;
        }

        private static CustomerRequest GenerateAccessoryPurchase()
        {
            // Weighted toward higher-margin items
            float[] accessoryWeights = { 0.3f, 0.45f, 0.25f }; // cloth, spray, case
            float roll = UnityEngine.Random.value;
            int idx = 0;
            for (int i = 0; i < accessoryWeights.Length; i++)
            {
                roll -= accessoryWeights[i];
                if (roll <= 0f) { idx = i; break; }
            }
            var request = CustomerRequest.CreateAccessoryPurchase(accessoryIds[idx]);
            request.ExpectedRevenue = EconomyManager.Instance?.GetSalePrice(accessoryIds[idx]) ?? 0f;
            return request;
        }

        private static string PickFrameForRep(int rep)
        {
            if (rep >= 4)
                return frameIds[UnityEngine.Random.Range(0, frameIds.Length)];
            if (rep >= 2)
                return frameIds[UnityEngine.Random.Range(1, 4)];
            return frameIds[UnityEngine.Random.Range(0, 2)];
        }

        private static string PickLensForRep(int rep)
        {
            if (rep >= 5)
                return lensIds[UnityEngine.Random.Range(0, lensIds.Length)];
            if (rep >= 3)
                return lensIds[UnityEngine.Random.Range(0, 2)];
            return "lens_clear";
        }

        private static float EstimateSalePrice(string itemId)
        {
            return EconomyManager.Instance?.GetSalePrice(itemId) ?? 0f;
        }

        private static float EstimateFrameSaleRevenue(int rep)
        {
            string frameId = PickFrameForRep(rep);
            string lensId = PickLensForRep(rep);
            return EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
        }
    }
}
