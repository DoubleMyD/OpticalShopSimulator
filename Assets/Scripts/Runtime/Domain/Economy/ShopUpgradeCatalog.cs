using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Domain.Economy
{
    public enum ShopUpgradeCategory
    {
        MachineTier,
        StationEfficiency,
        SeatingExpansion,
        ShelfExpansion,
        DecorativeFixture
    }

    public sealed class ShopUpgradeDefinition
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public decimal Cost { get; }
        public int RequiredRepLevel { get; }
        public string PrerequisiteUpgradeId { get; }
        public ShopUpgradeCategory Category { get; }
        public TransactionType TransactionType { get; }
        public int MaxPurchaseCount { get; }

        public ShopUpgradeDefinition(
            string id,
            string title,
            string description,
            decimal cost,
            int requiredRepLevel,
            ShopUpgradeCategory category,
            TransactionType transactionType,
            string prerequisiteUpgradeId = null,
            int maxPurchaseCount = 1)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Cost = cost;
            RequiredRepLevel = Math.Max(1, requiredRepLevel);
            Category = category;
            TransactionType = transactionType;
            PrerequisiteUpgradeId = prerequisiteUpgradeId;
            MaxPurchaseCount = Math.Max(1, maxPurchaseCount);
        }
    }

    /// <summary>
    /// Authoritative Master GDD §§7.2, 10, 13, 17 (D14), and 20.1 catalog of shop machine upgrades,
    /// station efficiency upgrades, seating expansions, extra display shelves, and decorative fixtures.
    /// Pure C# domain model.
    /// </summary>
    public static class ShopUpgradeCatalog
    {
        // Machine Tier Upgrades
        public const string CutterT2CarbideId = "upgrade_cutter_carbide";
        public const string CutterT3DiamondId = "upgrade_cutter_diamond";
        public const string RepairBenchT2Id = "upgrade_repair_bench_t2";

        // Station Efficiency Upgrades (GDD §10)
        public const string AutoPhoropterId = "upgrade_auto_phoropter";
        public const string SmartRegisterId = "upgrade_smart_register";
        public const string AutoFeedClampId = "upgrade_auto_feed_clamp";
        public const string DigitalRefractorId = "upgrade_digital_refractor";
        public const string OrderTabletId = "upgrade_order_tablet";

        // Seating Expansions (GDD §§6, 13, 20.1)
        public const string SeatingLoungeId = "upgrade_seating_lounge";
        public const string SeatingLuxurySofaId = "upgrade_seating_luxury_sofa";

        // Extra Shelving (GDD §20.1: start 2 units, extra $120, max 6 units => 4 extra purchases)
        public const string ExtraShelfId = "furniture_extra_shelf";
        public const string ExtraShelfSlotPrefix = "furniture_extra_shelf_";

        // Decorative Fixtures (GDD §20.1: cosmetic only)
        public const string FixtureMagazineRackId = "fixture_magazine_rack";
        public const string FixturePottedPlantId = "fixture_potted_plant";
        public const string FixtureFramedPosterId = "fixture_framed_poster";
        public const string FixtureRugId = "fixture_rug";
        public const string FixtureMannequinHeadId = "fixture_mannequin_head";
        public const string FixtureNeonSignId = "fixture_neon_sign";

        // Cross-tab Commercial Buyout reference
        public const string CommercialBuyoutDeedId = "buyout_deed";

        private static readonly IReadOnlyList<ShopUpgradeDefinition> _allDefinitions =
            new ReadOnlyCollection<ShopUpgradeDefinition>(new List<ShopUpgradeDefinition>
            {
                // Machine Tier Upgrades
                new ShopUpgradeDefinition(
                    CutterT2CarbideId,
                    "Lens Cutter T2 (Carbide)",
                    "Unlocks Carbide replacement cutter heads and includes 1 Carbide Cutter Head (12 cuts) per D14.",
                    450.00m,
                    2,
                    ShopUpgradeCategory.MachineTier,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    CutterT3DiamondId,
                    "Lens Cutter T3 (Diamond)",
                    "Unlocks Diamond replacement cutter heads and includes 1 Diamond Cutter Head (10 cuts) per D14.",
                    680.00m,
                    3,
                    ShopUpgradeCategory.MachineTier,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    RepairBenchT2Id,
                    "Repair Bench T2 (Ultrasonic)",
                    "Widens repair timing zones by +30% and adds a +$10.00 Ultrasonic Deep Clean surcharge.",
                    1000.00m,
                    4,
                    ShopUpgradeCategory.MachineTier,
                    TransactionType.MachineUpgrade),

                // Station Efficiency Upgrades
                new ShopUpgradeDefinition(
                    AutoPhoropterId,
                    "Auto-Phoropter",
                    "Pre-sets Snellen Cylinder and Axis wheels within 2 steps of target (45s -> 16s).",
                    400.00m,
                    3,
                    ShopUpgradeCategory.StationEfficiency,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    SmartRegisterId,
                    "Smart Register",
                    "One-click exact change dispenser at the Cash Register (15s -> 4s).",
                    300.00m,
                    3,
                    ShopUpgradeCategory.StationEfficiency,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    AutoFeedClampId,
                    "Auto-Feed Clamp",
                    "Automatically clamps and releases Lens Cutter frame and lens orders (5s -> 1s).",
                    500.00m,
                    4,
                    ShopUpgradeCategory.StationEfficiency,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    DigitalRefractorId,
                    "Digital Refractor",
                    "Also pre-sets Snellen Sphere within 1 step of target (16s -> 8s). Requires Auto-Phoropter.",
                    900.00m,
                    5,
                    ShopUpgradeCategory.StationEfficiency,
                    TransactionType.MachineUpgrade,
                    prerequisiteUpgradeId: AutoPhoropterId),
                new ShopUpgradeDefinition(
                    OrderTabletId,
                    "Order Tablet",
                    "Pre-fills customer order and price check at the Front Desk (6s -> 3s).",
                    600.00m,
                    5,
                    ShopUpgradeCategory.StationEfficiency,
                    TransactionType.MachineUpgrade),

                // Seating Expansions
                new ShopUpgradeDefinition(
                    SeatingLoungeId,
                    "Lounge Expansion (+2 Waiting Seats)",
                    "Expands shop capacity from 4 to 6 concurrent customers.",
                    600.00m,
                    3,
                    ShopUpgradeCategory.SeatingExpansion,
                    TransactionType.MachineUpgrade),
                new ShopUpgradeDefinition(
                    SeatingLuxurySofaId,
                    "Luxury Sofa Expansion (+2 Waiting Seats)",
                    "Expands shop capacity from 6 to 8 concurrent customers. Requires Lounge Expansion.",
                    1200.00m,
                    5,
                    ShopUpgradeCategory.SeatingExpansion,
                    TransactionType.MachineUpgrade,
                    prerequisiteUpgradeId: SeatingLoungeId),

                // Extra Shelf Unit
                new ShopUpgradeDefinition(
                    ExtraShelfId,
                    "Extra Display Shelf Unit (6 Slots)",
                    "Adds an extra 6-slot display shelf unit (start with 2 units, maximum 6 units).",
                    120.00m,
                    1,
                    ShopUpgradeCategory.ShelfExpansion,
                    TransactionType.FurniturePurchase,
                    maxPurchaseCount: ShopProgressionState.MAX_SHELF_UNITS - ShopProgressionState.BASE_SHELF_UNITS),

                // Decorative Fixtures (GDD §20.1)
                new ShopUpgradeDefinition(
                    FixtureMagazineRackId,
                    "Magazine Rack",
                    "Cozy decorative fixture for the waiting lounge.",
                    20.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase),
                new ShopUpgradeDefinition(
                    FixturePottedPlantId,
                    "Potted Plant",
                    "Warm decorative indoor plant for the showroom.",
                    30.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase),
                new ShopUpgradeDefinition(
                    FixtureFramedPosterId,
                    "Framed Poster",
                    "Stylized eyewear artwork for your boutique walls.",
                    45.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase),
                new ShopUpgradeDefinition(
                    FixtureRugId,
                    "Showroom Rug",
                    "Woven accent rug for the seating area.",
                    60.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase),
                new ShopUpgradeDefinition(
                    FixtureMannequinHeadId,
                    "Display Mannequin Head",
                    "Countertop boutique display bust.",
                    90.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase),
                new ShopUpgradeDefinition(
                    FixtureNeonSignId,
                    "Neon Sign",
                    "Signature glowing storefront accent sign.",
                    150.00m,
                    1,
                    ShopUpgradeCategory.DecorativeFixture,
                    TransactionType.FurniturePurchase)
            });

        private static readonly IReadOnlyDictionary<string, ShopUpgradeDefinition> _byId = BuildIndex();

        private static IReadOnlyDictionary<string, ShopUpgradeDefinition> BuildIndex()
        {
            var dict = new Dictionary<string, ShopUpgradeDefinition>(_allDefinitions.Count, StringComparer.Ordinal);
            foreach (var def in _allDefinitions)
            {
                dict[def.Id] = def;
            }
            return new ReadOnlyDictionary<string, ShopUpgradeDefinition>(dict);
        }

        public static IReadOnlyList<ShopUpgradeDefinition> AllDefinitions => _allDefinitions;

        public static bool TryGetDefinition(string upgradeId, out ShopUpgradeDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(upgradeId))
            {
                definition = null;
                return false;
            }

            return _byId.TryGetValue(upgradeId, out definition);
        }

        public static string GetExtraShelfSlotUpgradeId(int totalShelfNumber)
        {
            return $"{ExtraShelfSlotPrefix}{totalShelfNumber}";
        }

        public static bool TryGetGrantedCutterHeadType(string upgradeId, out TestinaType headType)
        {
            if (string.Equals(upgradeId, CutterT2CarbideId, StringComparison.Ordinal))
            {
                headType = TestinaType.Carbide;
                return true;
            }

            if (string.Equals(upgradeId, CutterT3DiamondId, StringComparison.Ordinal))
            {
                headType = TestinaType.Diamond;
                return true;
            }

            headType = TestinaType.Steel;
            return false;
        }
    }
}
