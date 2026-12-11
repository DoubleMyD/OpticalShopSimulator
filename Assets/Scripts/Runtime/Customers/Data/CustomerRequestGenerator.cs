using System;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Economy;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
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

        // 09: catalog source = GCR StationCatalog (SO assets); legacy ItemCategory ints map to the
        // legacy enum values so pick-order (plastic < metal < acetate, clear < bluecut < photochromic,
        // cloth < spray < case) is preserved exactly.
        private static readonly int FramePlasticCat = 0;
        private static readonly int FrameMetalCat = 1;
        private static readonly int FramePremiumAcetateCat = 2;
        private static readonly int LensClearCat = 3;
        private static readonly int LensBlueCutCat = 4;
        private static readonly int LensPhotochromicCat = 5;
        private static readonly int AccessoryMicrofiberClothCat = 6;
        private static readonly int AccessoryCleaningSprayCat = 7;
        private static readonly int AccessoryCaseCat = 8;

        private static StationCatalog Catalog => GameCompositionRoot.Instance?.StationCatalog as StationCatalog;

        private static string[] GetFrameIds() =>
            Catalog == null ? Array.Empty<string>() :
            Catalog.GetItemsByCategory((ItemCategory)FramePlasticCat)
                .Concat(Catalog.GetItemsByCategory((ItemCategory)FrameMetalCat))
                .Concat(Catalog.GetItemsByCategory((ItemCategory)FramePremiumAcetateCat))
                .Select(x => x.itemId).ToArray();

        private static string[] GetLensIds() =>
            Catalog == null ? Array.Empty<string>() :
            Catalog.GetItemsByCategory((ItemCategory)LensClearCat)
                .Concat(Catalog.GetItemsByCategory((ItemCategory)LensBlueCutCat))
                .Concat(Catalog.GetItemsByCategory((ItemCategory)LensPhotochromicCat))
                .Select(x => x.itemId).ToArray();

        private static string[] GetAccessoryIds() =>
            Catalog == null ? Array.Empty<string>() :
            Catalog.GetItemsByCategory((ItemCategory)AccessoryMicrofiberClothCat)
                .Concat(Catalog.GetItemsByCategory((ItemCategory)AccessoryCleaningSprayCat))
                .Concat(Catalog.GetItemsByCategory((ItemCategory)AccessoryCaseCat))
                .Select(x => x.itemId).ToArray();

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
                        case RequestType.SnellenTest:
                            return GenerateEyeExam(reputationLevel);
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
            return GenerateEyeExam(reputationLevel);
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
                        case RequestType.SnellenTest:
                            return GenerateEyeExam(reputationLevel);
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
                RequestType.SnellenTest => GenerateEyeExam(reputationLevel),
                RequestType.FrameSale => GenerateFrameSale(reputationLevel),
                RequestType.RepairJob => CustomerRequest.CreateRepairJob(),
                RequestType.AccessoryPurchase => GenerateAccessoryPurchase(),
                _ => GenerateEyeExam(reputationLevel)
            };
        }

        private static CustomerRequest GenerateEyeExam(int reputationLevel = 1)
        {
            var (od, os, hasAstig) = RollPrescription(reputationLevel);
            var request = CustomerRequest.CreateEyeExam(od, os, hasAstig);
            request.ExpectedRevenue = EstimateFrameSaleRevenue(reputationLevel);
            return request;
        }

        private static CustomerRequest GenerateFrameSale(int reputationLevel)
        {
            string frameId = PickFrameForRep(reputationLevel);
            string lensId = PickLensForRep(reputationLevel);
            if (string.IsNullOrEmpty(frameId) || string.IsNullOrEmpty(lensId))
            {
                Debug.LogWarning("[CustomerRequestGenerator] No frame or lens items found in catalog. Check SItemCatalog entries and their ItemCategory.");
                return GenerateEyeExam(reputationLevel);
            }
            // GDD Decision D22: Fashion frame customers skip Snellen exam
            bool isFashionFrame = reputationLevel >= 2 && UnityEngine.Random.value < 0.25f;
            if (isFashionFrame)
            {
                var fashionReq = CustomerRequest.CreateFashionFrameSale(frameId, lensId);
                fashionReq.ExpectedRevenue = EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
                return fashionReq;
            }

            var (od, os, hasAstig) = RollPrescription(reputationLevel);
            var request = CustomerRequest.CreateFrameSale(frameId, lensId, od, os, hasAstig);
            request.ExpectedRevenue = EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
            return request;
        }

        /// <summary>
        /// Rolls a full clinical prescription (OD + OS) appropriate for the given rep level.
        /// Rep 1-2: Sphere only. Rep 3+: Sphere + Cylinder + Axis astigmatism.
        /// Sphere values are quantised to 0.50 D steps; Cylinder to 0.25 D; Axis to 5 deg.
        /// </summary>
        private static (EyeMeasurement od, EyeMeasurement os, bool hasAstigmatism) RollPrescription(int reputationLevel)
        {
            // Quantised sphere in 0.50 D steps
            float odSphere = Mathf.Round(UnityEngine.Random.Range(-6.0f, 4.0f) * 2f) / 2f;
            if (Mathf.Approximately(odSphere, 0f)) odSphere = -1.50f;

            // OS sphere is slightly different (±0.50 D offset)
            float osDphere = Mathf.Round((odSphere + UnityEngine.Random.Range(-1.0f, 1.0f)) * 2f) / 2f;
            if (Mathf.Approximately(osDphere, 0f)) osDphere = odSphere + 0.50f;

            bool hasAstigmatism = reputationLevel >= 3;

            if (!hasAstigmatism)
            {
                return (new EyeMeasurement(odSphere), new EyeMeasurement(osDphere), false);
            }

            // Cylinder: negative, 0.25 D steps, range -0.50 to -2.50
            float odCyl = -Mathf.Round(UnityEngine.Random.Range(0.5f, 2.5f) * 4f) / 4f;
            float osCyl = -Mathf.Round(UnityEngine.Random.Range(0.5f, 2.5f) * 4f) / 4f;

            // Axis: 5 deg steps, range 10–170
            float odAxis = Mathf.Round(UnityEngine.Random.Range(10f, 170f) / 5f) * 5f;
            float osAxis = Mathf.Clamp(Mathf.Round((odAxis + UnityEngine.Random.Range(-20f, 20f)) / 5f) * 5f, 0f, 180f);

            return (
                new EyeMeasurement(odSphere, odCyl, odAxis),
                new EyeMeasurement(osDphere, osCyl, osAxis),
                true
            );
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
            request.ExpectedRevenue = EstimateSalePrice(ids[idx]);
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

        private static float EstimateSalePrice(string itemId)
        {
            // 10: suggested retail via clean PricingRepository (GCR) — same midpoint formula the
            // catalog populates into PricingMatrix, so both sources agree by construction.
            var pricing = GameCompositionRoot.Instance?.PricingRepository?.GetPricingMatrix();
            if (pricing == null) return 0f;
            return (float)pricing.GetPrice(itemId);
        }

        private static float EstimateFrameSaleRevenue(int rep) =>
            EstimateSalePrice(PickFrameForRep(rep)) + EstimateSalePrice(PickLensForRep(rep));
    }
}
