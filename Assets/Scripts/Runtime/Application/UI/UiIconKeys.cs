using System;
using System.Collections.Generic;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Canonical UI iconography keys for UI-007 (pure C#, zero UnityEngine references).
    /// Retail SKUs, cutter heads, upgrades, and fixtures reuse their authoritative ItemId / UpgradeId 1:1;
    /// this registry defines dedicated keys for services, repairs, special items, and the guaranteed fallback.
    /// </summary>
    public static class UiIconKeys
    {
        // Services & Repair Jobs (4)
        public const string ServiceOpticalRx = "service_optical_rx";
        public const string ServiceRepairScrew = "service_repair_screw";
        public const string ServiceRepairBent = "service_repair_bent";
        public const string ServiceRepairArm = "service_repair_arm";

        // Cutter Heads & Flagship Special Item (aliases to authoritative domain IDs)
        public const string TestinaSteel = "testina_steel";
        public const string TestinaCarbide = "testina_carbide";
        public const string TestinaDiamond = "testina_diamond";
        public const string BuyoutDeed = ShopUpgradeCatalog.CommercialBuyoutDeedId;

        // Guaranteed Fallback (1)
        public const string Fallback = "item_fallback";

        public static readonly string[] ServiceKeys =
        {
            ServiceOpticalRx,
            ServiceRepairScrew,
            ServiceRepairBent,
            ServiceRepairArm
        };

        /// <summary>
        /// Normalizes an incoming icon lookup key (trims whitespace and collapses numbered extra-shelf
        /// progression slot IDs such as "furniture_extra_shelf_3" to the canonical "furniture_extra_shelf" key).
        /// </summary>
        public static string NormalizeKey(string rawKey)
        {
            if (string.IsNullOrWhiteSpace(rawKey))
                return string.Empty;

            string trimmed = rawKey.Trim();
            if (trimmed.StartsWith(ShopUpgradeCatalog.ExtraShelfSlotPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return ShopUpgradeCatalog.ExtraShelfId;
            }

            return trimmed;
        }

        /// <summary>
        /// Returns all 37 canonical non-fallback icon keys expected across the game catalog:
        /// 12 retail SKUs + 3 cutter heads + 1 buyout deed + 17 stations/upgrades/fixtures + 4 services.
        /// Combined with <see cref="Fallback"/>, this accounts for all 38 UI-007 sprites.
        /// </summary>
        public static IReadOnlyList<string> GetAllCanonicalIconKeys()
        {
            var keys = new List<string>(37);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var catalogItems = CatalogRegistry.CreateDefaultItems();
            for (int i = 0; i < catalogItems.Count; i++)
            {
                string id = catalogItems[i]?.Id;
                if (!string.IsNullOrWhiteSpace(id) && seen.Add(id))
                {
                    keys.Add(id);
                }
            }

            var upgrades = ShopUpgradeCatalog.AllDefinitions;
            for (int i = 0; i < upgrades.Count; i++)
            {
                string id = upgrades[i]?.Id;
                if (!string.IsNullOrWhiteSpace(id) && seen.Add(id))
                {
                    keys.Add(id);
                }
            }

            for (int i = 0; i < ServiceKeys.Length; i++)
            {
                string id = ServiceKeys[i];
                if (!string.IsNullOrWhiteSpace(id) && seen.Add(id))
                {
                    keys.Add(id);
                }
            }

            return keys;
        }
    }
}
