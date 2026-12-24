using System;
using System.Collections.Generic;
using Blocks.Gameplay.Economy.Data;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Pre-indexed O(1) UI item icon resolver for UI-007.
    /// Precedence order:
    /// 1. SItemCatalog (SGlassesItemDefinition.itemId -> uiSprite, if non-null)
    /// 2. SFurnitureItemDefinition[] (itemId -> uiSprite, if non-null)
    /// 3. UiItemIconCatalog.Entries (key -> sprite, if non-null)
    /// 4. UiItemIconCatalog.FallbackSprite
    /// </summary>
    public sealed class UiItemIconResolver
    {
        private readonly Dictionary<string, Sprite> _iconsByKey =
            new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        private readonly Sprite _fallbackSprite;

#if UNITY_EDITOR
        private readonly bool _logMissingWarningsInEditor;
        private readonly HashSet<string> _warnedMissingKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
#endif

        public Sprite FallbackSprite => _fallbackSprite;
        public int RegisteredCount => _iconsByKey.Count;

        public UiItemIconResolver(
            UiItemIconCatalog catalog,
            SItemCatalog fallbackItemCatalog = null,
            bool logMissingWarningsInEditor = true)
            : this(
                catalog != null && catalog.ItemCatalog != null ? catalog.ItemCatalog : fallbackItemCatalog,
                catalog != null ? catalog.FurnitureDefinitions : null,
                catalog != null ? catalog.Entries : null,
                catalog != null ? catalog.FallbackSprite : null,
                logMissingWarningsInEditor)
        {
        }

        public UiItemIconResolver(
            SItemCatalog itemCatalog,
            IEnumerable<SFurnitureItemDefinition> furnitureDefinitions,
            IEnumerable<UiItemIconCatalog.IconEntry> entries,
            Sprite fallbackSprite,
            bool logMissingWarningsInEditor = true)
        {
            _fallbackSprite = fallbackSprite;
#if UNITY_EDITOR
            _logMissingWarningsInEditor = logMissingWarningsInEditor;
#endif

            // 1. Highest precedence: SItemCatalog (SGlassesItemDefinition.uiSprite)
            if (itemCatalog != null && itemCatalog.items != null)
            {
                var items = itemCatalog.items;
                for (int i = 0; i < items.Length; i++)
                {
                    var def = items[i];
                    if (def == null) continue;
                    TryRegister(def.itemId, def.uiSprite);
                }
            }

            // 2. Second precedence: SFurnitureItemDefinition.uiSprite
            if (furnitureDefinitions != null)
            {
                foreach (var furniture in furnitureDefinitions)
                {
                    if (furniture == null) continue;
                    TryRegister(furniture.itemId, furniture.uiSprite);
                }
            }

            // 3. Third precedence: explicit UiItemIconCatalog.entries
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    TryRegister(entry.key, entry.sprite);
                }
            }
        }

        /// <summary>
        /// Resolves a sprite for the given key in O(1) time.
        /// Never throws: null, empty, whitespace, or unknown keys return <see cref="FallbackSprite"/>.
        /// </summary>
        public Sprite Resolve(string key)
        {
            string normalized = UiIconKeys.NormalizeKey(key);
            if (normalized.Length == 0)
            {
                return _fallbackSprite;
            }

            if (_iconsByKey.TryGetValue(normalized, out var sprite) && sprite != null)
            {
                return sprite;
            }

#if UNITY_EDITOR
            if (_logMissingWarningsInEditor && _warnedMissingKeys.Add(normalized))
            {
                Debug.LogWarning($"[UiItemIconResolver] Missing UI icon for key '{normalized}'. Returning fallback sprite.");
            }
#endif

            return _fallbackSprite;
        }

        /// <summary>
        /// Attempts to retrieve an explicitly registered non-null sprite without falling back or logging warnings.
        /// </summary>
        public bool TryResolveExplicit(string key, out Sprite sprite)
        {
            string normalized = UiIconKeys.NormalizeKey(key);
            if (normalized.Length > 0 && _iconsByKey.TryGetValue(normalized, out sprite) && sprite != null)
            {
                return true;
            }

            sprite = null;
            return false;
        }

        /// <summary>
        /// Returns true if the key maps to an explicitly registered non-null sprite.
        /// </summary>
        public bool HasExplicitIcon(string key)
        {
            return TryResolveExplicit(key, out _);
        }

        private void TryRegister(string rawKey, Sprite sprite)
        {
            if (sprite == null)
                return;

            string normalized = UiIconKeys.NormalizeKey(rawKey);
            if (normalized.Length == 0)
                return;

            if (!_iconsByKey.ContainsKey(normalized))
            {
                _iconsByKey.Add(normalized, sprite);
            }
        }
    }
}
