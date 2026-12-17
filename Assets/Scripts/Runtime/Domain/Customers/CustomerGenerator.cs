using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Domain Service generating deterministic customer profiles, archetypes, stock-checked SKU orders,
    /// and Snellen prescriptions scaled to the snapshotted Shop Reputation Level per Master GDD §§6, 7.1, 7.3, 20.2.
    /// </summary>
    public static class CustomerGenerator
    {
        private static readonly float[] LowLevelSpheres =
        {
            -2.00f, -1.50f, -1.00f, -0.50f, 0.50f, 1.00f, 1.50f, 2.00f
        };

        private static readonly float[] HighLevelSpheres =
        {
            -3.00f, -2.50f, -2.00f, -1.50f, -1.00f, -0.50f,
            0.50f, 1.00f, 1.50f, 2.00f, 2.50f, 3.00f
        };

        private static readonly float[] CylinderSteps =
        {
            -0.50f, -0.75f, -1.00f, -1.25f, -1.50f, -1.75f, -2.00f
        };

        /// <summary>
        /// Generates a single customer using GDD §20.2 weights (80% optical / 20% repair).
        /// </summary>
        public static Customer GenerateCustomer(
            int currentRepLevel,
            IRandomProvider randomProvider,
            ICatalogProvider catalogProvider = null,
            Func<string, int> getOnHandStock = null)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(currentRepLevel);
            bool isRepair = randomProvider.Next(0, 100) < 20;

            return isRepair
                ? GenerateRepairCustomer(clampedLevel, randomProvider)
                : GenerateOpticalCustomer(clampedLevel, randomProvider, catalogProvider, getOnHandStock, deferOrderUntilFrontDesk: false);
        }

        public static Customer GenerateOpticalCustomer(
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            ICatalogProvider catalogProvider = null,
            Func<string, int> getOnHandStock = null,
            bool deferOrderUntilFrontDesk = false,
            CustomerArchetype forcedArchetype = null,
            bool forceFairPrice = false,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None,
            ImpulseOverrideMode impulseOverride = ImpulseOverrideMode.Normal,
            bool forceSphereOnlyExam = false,
            bool isScriptedTutorial = false,
            int scriptedSlotNumber = 0)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(snapshottedRepLevel);
            var archetype = forcedArchetype ?? RollArchetype(clampedLevel, randomProvider);

            string frameId = null;
            string lensId = null;
            Prescription prescription = null;

            if (!deferOrderUntilFrontDesk)
            {
                TryRollOpticalSkus(
                    archetype.Type,
                    clampedLevel,
                    randomProvider,
                    catalogProvider,
                    getOnHandStock,
                    out frameId,
                    out lensId);

                prescription = RollBaselinePrescription(clampedLevel, forceSphereOnlyExam, randomProvider);
            }

            var request = new CustomerOrderRequest(
                CustomerRequestType.PrescriptionGlasses,
                frameId,
                lensId,
                impulseAccessoryId: null,
                repairTaskIndex: 0,
                forceFairPrice: forceFairPrice,
                forcedPayment: forcedPayment,
                impulseOverride: impulseOverride,
                forceSphereOnlyExam: forceSphereOnlyExam,
                isScriptedTutorial: isScriptedTutorial,
                scriptedSlotNumber: scriptedSlotNumber);

            return new Customer(Guid.NewGuid(), archetype, request, prescription);
        }

        public static Customer GenerateRepairCustomer(
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            CustomerArchetype forcedArchetype = null,
            int? forcedRepairTaskIndex = null,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None,
            ImpulseOverrideMode impulseOverride = ImpulseOverrideMode.Normal,
            bool isScriptedTutorial = false,
            int scriptedSlotNumber = 0)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(snapshottedRepLevel);
            var archetype = forcedArchetype ?? RollArchetype(clampedLevel, randomProvider);
            int taskIndex = forcedRepairTaskIndex.HasValue
                ? Math.Max(0, Math.Min(clampedLevel >= 2 ? 2 : 1, forcedRepairTaskIndex.Value))
                : RollRepairTaskIndex(clampedLevel, randomProvider);

            var request = new CustomerOrderRequest(
                CustomerRequestType.GlassesRepair,
                frameItemId: null,
                lensItemId: null,
                impulseAccessoryId: null,
                repairTaskIndex: taskIndex,
                forceFairPrice: false,
                forcedPayment: forcedPayment,
                impulseOverride: impulseOverride,
                forceSphereOnlyExam: false,
                isScriptedTutorial: isScriptedTutorial,
                scriptedSlotNumber: scriptedSlotNumber);

            return new Customer(Guid.NewGuid(), archetype, request, baselinePrescription: null);
        }

        public static Customer GenerateFromRosterEntry(
            ScheduledCustomerEntry entry,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            ICatalogProvider catalogProvider = null,
            Func<string, int> getOnHandStock = null,
            bool deferOrderUntilFrontDesk = true)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            if (entry.RequestType == CustomerRequestType.GlassesRepair)
            {
                return GenerateRepairCustomer(
                    snapshottedRepLevel,
                    randomProvider,
                    forcedArchetype: entry.ForcedArchetype,
                    forcedRepairTaskIndex: entry.ForcedRepairTaskIndex,
                    forcedPayment: entry.ForcedPayment,
                    impulseOverride: entry.ImpulseOverride,
                    isScriptedTutorial: entry.IsScripted,
                    scriptedSlotNumber: entry.ScriptedSlotNumber);
            }

            return GenerateOpticalCustomer(
                snapshottedRepLevel,
                randomProvider,
                catalogProvider,
                getOnHandStock,
                deferOrderUntilFrontDesk: deferOrderUntilFrontDesk,
                forcedArchetype: entry.ForcedArchetype,
                forceFairPrice: entry.ForceFairPrice,
                forcedPayment: entry.ForcedPayment,
                impulseOverride: entry.ImpulseOverride,
                forceSphereOnlyExam: entry.ForceSphereOnlyExam,
                isScriptedTutorial: entry.IsScripted,
                scriptedSlotNumber: entry.ScriptedSlotNumber);
        }

        /// <summary>
        /// Draws an archetype using Master GDD §20.2 level-scaled weights:
        /// Lv1 50/50/0, Lv2 45/45/10, Lv3 40/45/15, Lv4 35/45/20, Lv5 30/45/25, Lv6 25/45/30.
        /// </summary>
        public static CustomerArchetype RollArchetype(int snapshottedRepLevel, IRandomProvider randomProvider)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clamped = ClampRepLevel(snapshottedRepLevel);
            (int budgetWeight, int standardWeight) = GetArchetypeWeights(clamped);

            int roll = randomProvider.Next(0, 100);
            if (roll < budgetWeight)
                return CustomerArchetype.Risparmiatore;
            if (roll < budgetWeight + standardWeight)
                return CustomerArchetype.Standard;
            return CustomerArchetype.Professionista;
        }

        public static (int BudgetWeight, int StandardWeight, int ProfessionalWeight) GetArchetypeWeightTuple(int snapshottedRepLevel)
        {
            int clamped = ClampRepLevel(snapshottedRepLevel);
            var (budget, standard) = GetArchetypeWeights(clamped);
            return (budget, standard, 100 - budget - standard);
        }

        private static (int BudgetWeight, int StandardWeight) GetArchetypeWeights(int clampedLevel)
        {
            switch (clampedLevel)
            {
                case 1: return (50, 50);
                case 2: return (45, 45);
                case 3: return (40, 45);
                case 4: return (35, 45);
                case 5: return (30, 45);
                default: return (25, 45);
            }
        }

        /// <summary>
        /// Draws independent Frame and Lens SKUs using Master GDD §20.2 tier-first weights,
        /// renormalized over unlocked tiers that have &gt;= 1 in-stock SKU.
        /// Returns false if either category has zero unlocked in-stock SKUs.
        /// </summary>
        public static bool TryRollOpticalSkus(
            CustomerArchetypeType archetypeType,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            ICatalogProvider catalogProvider,
            Func<string, int> getOnHandStock,
            out string frameItemId,
            out string lensItemId)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(snapshottedRepLevel);

            if (!TryRollSkuForCategory(
                    ItemCategory.Frame,
                    archetypeType,
                    clampedLevel,
                    randomProvider,
                    catalogProvider,
                    getOnHandStock,
                    out frameItemId))
            {
                frameItemId = null;
                lensItemId = null;
                return false;
            }

            if (!TryRollSkuForCategory(
                    ItemCategory.Lens,
                    archetypeType,
                    clampedLevel,
                    randomProvider,
                    catalogProvider,
                    getOnHandStock,
                    out lensItemId))
            {
                frameItemId = null;
                lensItemId = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Selects tier first per GDD §20.2 (preventing 2-variant-per-tier frame count bias),
        /// then chooses uniformly among in-stock SKUs within the selected tier.
        /// </summary>
        public static bool TryRollSkuForCategory(
            ItemCategory category,
            CustomerArchetypeType archetypeType,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            ICatalogProvider catalogProvider,
            Func<string, int> getOnHandStock,
            out string selectedItemId)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(snapshottedRepLevel);
            List<ProductItem> unlockedItems = GetUnlockedItemsSorted(category, clampedLevel, catalogProvider);

            if (unlockedItems.Count == 0)
            {
                selectedItemId = null;
                return false;
            }

            var unlockedTiers = new List<int>();
            var inStockByTier = new Dictionary<int, List<ProductItem>>();

            for (int i = 0; i < unlockedItems.Count; i++)
            {
                var item = unlockedItems[i];
                if (!unlockedTiers.Contains(item.Tier))
                {
                    unlockedTiers.Add(item.Tier);
                }

                bool hasStock = getOnHandStock == null || getOnHandStock(item.Id) >= 1;
                if (!hasStock)
                    continue;

                if (!inStockByTier.TryGetValue(item.Tier, out var bucket))
                {
                    bucket = new List<ProductItem>();
                    inStockByTier[item.Tier] = bucket;
                }
                bucket.Add(item);
            }

            if (inStockByTier.Count == 0)
            {
                selectedItemId = null;
                return false;
            }

            unlockedTiers.Sort();

            // Professional lens: always highest in-stock unlocked lens tier (GDD §§6, 20.2)
            if (category == ItemCategory.Lens && archetypeType == CustomerArchetypeType.Professionista)
            {
                int highestInStockTier = -1;
                for (int i = unlockedTiers.Count - 1; i >= 0; i--)
                {
                    int tier = unlockedTiers[i];
                    if (inStockByTier.ContainsKey(tier))
                    {
                        highestInStockTier = tier;
                        break;
                    }
                }

                if (highestInStockTier < 0)
                {
                    selectedItemId = null;
                    return false;
                }

                var topBucket = inStockByTier[highestInStockTier];
                selectedItemId = PickUniformSku(topBucket, randomProvider);
                return true;
            }

            int[] tierWeights = GetTierWeights(archetypeType, unlockedTiers.Count);
            int totalWeight = 0;
            var eligibleTiers = new List<(int Tier, int Weight)>();

            for (int i = 0; i < unlockedTiers.Count; i++)
            {
                int tier = unlockedTiers[i];
                if (!inStockByTier.ContainsKey(tier))
                    continue;

                int weight = i < tierWeights.Length ? tierWeights[i] : tierWeights[tierWeights.Length - 1];
                if (weight <= 0)
                    continue;

                eligibleTiers.Add((tier, weight));
                totalWeight += weight;
            }

            if (eligibleTiers.Count == 0 || totalWeight <= 0)
            {
                selectedItemId = null;
                return false;
            }

            int selectedTier = eligibleTiers[eligibleTiers.Count - 1].Tier;
            if (eligibleTiers.Count > 1)
            {
                int roll = randomProvider.Next(0, totalWeight);
                int cumulative = 0;
                for (int i = 0; i < eligibleTiers.Count; i++)
                {
                    cumulative += eligibleTiers[i].Weight;
                    if (roll < cumulative)
                    {
                        selectedTier = eligibleTiers[i].Tier;
                        break;
                    }
                }
            }

            selectedItemId = PickUniformSku(inStockByTier[selectedTier], randomProvider);
            return true;
        }

        private static string PickUniformSku(List<ProductItem> bucket, IRandomProvider randomProvider)
        {
            if (bucket.Count == 1)
                return bucket[0].Id;

            return bucket[randomProvider.Next(0, bucket.Count)].Id;
        }

        private static int[] GetTierWeights(CustomerArchetypeType archetypeType, int unlockedTierCount)
        {
            if (unlockedTierCount <= 1)
                return new[] { 100 };

            if (unlockedTierCount == 2)
            {
                switch (archetypeType)
                {
                    case CustomerArchetypeType.Risparmiatore: return new[] { 65, 35 };
                    case CustomerArchetypeType.Standard: return new[] { 40, 60 };
                    default: return new[] { 25, 75 };
                }
            }

            switch (archetypeType)
            {
                case CustomerArchetypeType.Risparmiatore: return new[] { 55, 30, 15 };
                case CustomerArchetypeType.Standard: return new[] { 30, 45, 25 };
                default: return new[] { 15, 40, 45 };
            }
        }

        private static List<ProductItem> GetUnlockedItemsSorted(
            ItemCategory category,
            int clampedLevel,
            ICatalogProvider catalogProvider)
        {
            var results = new List<ProductItem>();

            if (catalogProvider != null)
            {
                var items = catalogProvider.GetItemsByCategoryAndMaxLevel(category, clampedLevel);
                for (int i = 0; i < items.Count; i++)
                {
                    results.Add(items[i]);
                }
            }
            else
            {
                foreach (var item in CatalogRegistry.AllItems.Values)
                {
                    if (item.Category != category)
                        continue;

                    if (UnlockMatrix.IsStockUnlocked(item.Id, clampedLevel))
                    {
                        results.Add(item);
                    }
                }
            }

            results.Sort((a, b) =>
            {
                int tierCmp = a.Tier.CompareTo(b.Tier);
                return tierCmp != 0 ? tierCmp : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            return results;
        }

        public static int RollRepairTaskIndex(int snapshottedRepLevel, IRandomProvider randomProvider)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));
            int clamped = ClampRepLevel(snapshottedRepLevel);
            // Broken Arm unlocks at Rep Level 2+ per GDD §7.3
            return clamped <= 1 ? randomProvider.Next(0, 2) : randomProvider.Next(0, 3);
        }

        public static Prescription RollBaselinePrescription(
            int snapshottedRepLevel,
            bool forceSphereOnly,
            IRandomProvider randomProvider)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = ClampRepLevel(snapshottedRepLevel);
            float[] spherePool = clampedLevel <= 2 ? LowLevelSpheres : HighLevelSpheres;

            float sphereOD = spherePool[randomProvider.Next(0, spherePool.Length)];

            var validOS = new List<float>(spherePool.Length);
            for (int i = 0; i < spherePool.Length; i++)
            {
                if (Math.Abs(spherePool[i] - sphereOD) <= 1.5001f)
                {
                    validOS.Add(spherePool[i]);
                }
            }
            float sphereOS = validOS[randomProvider.Next(0, validOS.Count)];

            float cylOD = 0f;
            float cylOS = 0f;
            int axisOD = 0;
            int axisOS = 0;

            // Astigmatism unlocked at Rep Level 3+ (50% chance; disabled for Day 1 C2 Sphere-only)
            if (!forceSphereOnly && clampedLevel >= 3 && randomProvider.Next(0, 100) < 50)
            {
                cylOD = CylinderSteps[randomProvider.Next(0, CylinderSteps.Length)];
                cylOS = CylinderSteps[randomProvider.Next(0, CylinderSteps.Length)];
                axisOD = randomProvider.Next(1, 19) * 10; // 10°..180° in 10° steps
                axisOS = randomProvider.Next(1, 19) * 10;
            }

            return new Prescription(sphereOD, sphereOS, cylOD, cylOS, axisOD, axisOS, isMeasured: false, isPerfectFit: false);
        }

        private static int ClampRepLevel(int repLevel)
        {
            return Math.Max(1, Math.Min(ReputationEngine.MAX_LEVEL, repLevel));
        }
    }
}
