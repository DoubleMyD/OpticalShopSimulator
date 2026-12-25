using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Configuration asset defining Master GDD §§7.2, 10, 20.4, and 20.7 parameters
    /// and presentation tuning for the Lens Cutter Workbench.
    /// </summary>
    [CreateAssetMenu(fileName = "LensCutterConfig", menuName = "Stations/Lens Cutter Config")]
    public class LensCutterConfig : ScriptableObject
    {
        [Header("Core Cut Durations (Seconds — GDD §20.4)")]
        [Tooltip("Tier 1 core cut duration (no stress bar). GDD §20.4: 4.0s.")]
        public float tier1CoreCutSeconds = 4.0f;

        [Tooltip("Tier 2 nominal core cut duration. GDD §20.4: 6.0s.")]
        public float tier2CoreCutSeconds = 6.0f;

        [Tooltip("Tier 3 nominal core cut duration. GDD §20.4: 8.0s.")]
        public float tier3CoreCutSeconds = 8.0f;

        [Header("Stress & Brake Tuning (% per second — GDD §20.4)")]
        [Tooltip("Tier 2 stress accumulation rate while cutting unbraked. GDD §20.4: 15%/s.")]
        public float tier2StressRatePerSecond = 15.0f;

        [Tooltip("Tier 3 stress accumulation rate while cutting unbraked. GDD §20.4: 20%/s.")]
        public float tier3StressRatePerSecond = 20.0f;

        [Tooltip("Stress reduction rate while holding [Space] brake. GDD §20.4: 10%/s.")]
        public float brakeStressDecayPerSecond = 10.0f;

        [Tooltip("Cut progress speed multiplier while holding [Space] brake. GDD §20.4: 0.50x.")]
        public float brakeProgressMultiplier = 0.50f;

        [Tooltip("Cut progress speed multiplier when active TestinaHead is <20% durability. GDD §20.4: 0.60x.")]
        public float wornCriticalProgressMultiplier = 0.60f;

        [Header("Shatter Thresholds (GDD §§7.2, 20.4)")]
        [Tooltip("Peak stress above which a 75% completion shatter hazard triggers. GDD §20.4: 75%.")]
        public float hazardStressThreshold = 75.0f;

        [Tooltip("Stress level causing immediate shatter. GDD §20.4: 100%.")]
        public float immediateShatterStress = 100.0f;

        [Tooltip("Completion shatter chance (%) when any hazard occurred. GDD §20.4: 75%.")]
        public int hazardShatterChancePercent = 75;

        [Header("Load & Unload Clamping (GDD §§10, 20.7)")]
        [Tooltip("Combined load + unload clamp time without Auto-Feed Clamp. GDD §20.7: 5.0s.")]
        public float standardLoadUnloadSeconds = 5.0f;

        [Tooltip("Combined load + unload clamp time with Auto-Feed Clamp upgrade. GDD §20.7: 1.0s.")]
        public float autoFeedClampLoadUnloadSeconds = 1.0f;

        [Header("Presentation")]
        [Tooltip("Spindle rotation speed in degrees/second while actively cutting.")]
        public float spindleSpinDegreesPerSecond = 720.0f;

        [Tooltip("Maximum thermal smoke particle emission rate at 100% stress.")]
        public float maxThermalSmokeEmissionRate = 40.0f;

        /// <summary>
        /// Resolves MaterialTier = max(frameTier, lensTier) from ICatalogProvider / CatalogRegistry,
        /// falling back to SKU naming conventions when catalog metadata is absent.
        /// </summary>
        public int ResolveMaterialTier(string frameItemId, string lensItemId, ICatalogProvider catalogProvider = null)
        {
            int frameTier = ResolveItemTier(frameItemId, catalogProvider);
            int lensTier = ResolveItemTier(lensItemId, catalogProvider);
            return Math.Max(1, Math.Max(frameTier, lensTier));
        }

        private static int ResolveItemTier(string itemId, ICatalogProvider catalogProvider)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 1;

            var effectiveCatalog = catalogProvider ?? GameCompositionRoot.Instance?.CatalogProvider;
            bool found = effectiveCatalog != null
                ? effectiveCatalog.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);
            if (found && item != null)
                return Math.Max(1, item.Tier);

            string lower = itemId.ToLowerInvariant();
            if (lower.Contains("acetate") || lower.Contains("photochromic"))
                return 3;
            if (lower.Contains("metal") || lower.Contains("blue"))
                return 2;
            return 1;
        }
    }
}

