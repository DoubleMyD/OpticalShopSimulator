using System;
using System.Collections.Generic;
using Blocks.Gameplay.Economy.Data;
using UnityEngine;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Single Source of Truth catalog asset for UI-007 visual item previews.
    /// Reuses existing SGlassesItemDefinition.uiSprite (via SItemCatalog) and
    /// SFurnitureItemDefinition.uiSprite without duplication, supplementing them with
    /// explicit entries for non-retail items, upgrades, fixtures, and services plus a guaranteed fallback.
    /// </summary>
    [CreateAssetMenu(fileName = "UiItemIconCatalog", menuName = "OpticalShop/UI/Item Icon Catalog")]
    public class UiItemIconCatalog : ScriptableObject
    {
        [Serializable]
        public struct IconEntry
        {
            public string key;
            public Sprite sprite;

            public IconEntry(string key, Sprite sprite)
            {
                this.key = key;
                this.sprite = sprite;
            }
        }

        [Header("Primary SSoT Sources")]
        [Tooltip("Retail SKU catalog whose SGlassesItemDefinition.uiSprite fields take highest precedence.")]
        [SerializeField] private SItemCatalog _itemCatalog;

        [Tooltip("Furniture definitions whose SFurnitureItemDefinition.uiSprite fields take second precedence.")]
        [SerializeField] private SFurnitureItemDefinition[] _furnitureDefinitions;

        [Header("Supplementary Entries (Testine, Upgrades, Fixtures, Services, Buyout)")]
        [SerializeField] private IconEntry[] _entries;

        [Header("Guaranteed Fallback")]
        [Tooltip("Returned whenever a key is null, empty, unknown, or missing an assigned sprite.")]
        [SerializeField] private Sprite _fallbackSprite;

        public SItemCatalog ItemCatalog => _itemCatalog;
        public IReadOnlyList<SFurnitureItemDefinition> FurnitureDefinitions => _furnitureDefinitions;
        public IReadOnlyList<IconEntry> Entries => _entries;
        public Sprite FallbackSprite => _fallbackSprite;

        /// <summary>
        /// Programmatically assigns catalog references (primarily for EditMode/PlayMode test harnesses).
        /// </summary>
        public void Configure(
            SItemCatalog itemCatalog,
            SFurnitureItemDefinition[] furnitureDefinitions,
            IconEntry[] entries,
            Sprite fallbackSprite)
        {
            _itemCatalog = itemCatalog;
            _furnitureDefinitions = furnitureDefinitions;
            _entries = entries;
            _fallbackSprite = fallbackSprite;
        }
    }
}
