using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Blocks.Gameplay.Economy.Data;
using NUnit.Framework;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpticalShop.Adapters.Tests
{
    [TestFixture]
    public class UiItemIconResolverTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        private Sprite CreateTestSprite(string name)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = name + "_Tex" };
            var sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            _createdObjects.Add(tex);
            _createdObjects.Add(sprite);
            return sprite;
        }

        private SGlassesItemDefinition CreateGlassesDef(string itemId, Sprite sprite)
        {
            var def = ScriptableObject.CreateInstance<SGlassesItemDefinition>();
            def.itemId = itemId;
            def.uiSprite = sprite;
            _createdObjects.Add(def);
            return def;
        }

        private SFurnitureItemDefinition CreateFurnitureDef(string itemId, Sprite sprite)
        {
            var def = ScriptableObject.CreateInstance<SFurnitureItemDefinition>();
            def.itemId = itemId;
            def.uiSprite = sprite;
            _createdObjects.Add(def);
            return def;
        }

        private SItemCatalog CreateItemCatalog(params SGlassesItemDefinition[] defs)
        {
            var catalog = ScriptableObject.CreateInstance<SItemCatalog>();
            catalog.items = defs;
            _createdObjects.Add(catalog);
            return catalog;
        }

        private UiItemIconCatalog CreateIconCatalog(
            SItemCatalog itemCatalog,
            SFurnitureItemDefinition[] furnitureDefs,
            UiItemIconCatalog.IconEntry[] entries,
            Sprite fallback)
        {
            var iconCatalog = ScriptableObject.CreateInstance<UiItemIconCatalog>();
            iconCatalog.Configure(itemCatalog, furnitureDefs, entries, fallback);
            _createdObjects.Add(iconCatalog);
            return iconCatalog;
        }

        [Test]
        public void Given_AllThreeSourcesDefineKeys_When_Resolved_Then_FollowsPrecedenceItemCatalogThenFurnitureThenEntriesThenFallback()
        {
            Sprite skuSprite = CreateTestSprite("sku_sprite");
            Sprite furnSpriteShared = CreateTestSprite("furn_shared");
            Sprite furnSpriteWinner = CreateTestSprite("furn_winner");
            Sprite entrySpriteShared = CreateTestSprite("entry_shared");
            Sprite entrySpriteFurnOverlap = CreateTestSprite("entry_furn_overlap");
            Sprite entrySpriteWinner = CreateTestSprite("entry_winner");
            Sprite fallbackSprite = CreateTestSprite("fallback_sprite");

            var itemCatalog = CreateItemCatalog(
                CreateGlassesDef("shared_all", skuSprite),
                CreateGlassesDef("null_sku_falls_to_furn", null));

            var furnitureDefs = new[]
            {
                CreateFurnitureDef("shared_all", furnSpriteShared),
                CreateFurnitureDef("null_sku_falls_to_furn", furnSpriteWinner),
                CreateFurnitureDef("null_furn_falls_to_entry", null)
            };

            var entries = new[]
            {
                new UiItemIconCatalog.IconEntry("shared_all", entrySpriteShared),
                new UiItemIconCatalog.IconEntry("null_sku_falls_to_furn", entrySpriteFurnOverlap),
                new UiItemIconCatalog.IconEntry("null_furn_falls_to_entry", entrySpriteWinner),
                new UiItemIconCatalog.IconEntry("null_entry_falls_to_fallback", null)
            };

            var iconCatalog = CreateIconCatalog(itemCatalog, furnitureDefs, entries, fallbackSprite);
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            Assert.AreSame(skuSprite, resolver.Resolve("shared_all"));
            Assert.AreSame(furnSpriteWinner, resolver.Resolve("null_sku_falls_to_furn"));
            Assert.AreSame(entrySpriteWinner, resolver.Resolve("null_furn_falls_to_entry"));
            Assert.AreSame(fallbackSprite, resolver.Resolve("null_entry_falls_to_fallback"));
            Assert.AreSame(fallbackSprite, resolver.Resolve("completely_unknown_key"));
            Assert.IsTrue(resolver.HasExplicitIcon("shared_all"));
            Assert.IsFalse(resolver.HasExplicitIcon("completely_unknown_key"));
        }

        [Test]
        public void Given_NullEmptyOrWhitespaceKey_When_Resolved_Then_ReturnsFallbackWithoutException()
        {
            Sprite fallbackSprite = CreateTestSprite("fallback");
            var iconCatalog = CreateIconCatalog(null, null, null, fallbackSprite);
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: true);

            Assert.AreSame(fallbackSprite, resolver.Resolve(null));
            Assert.AreSame(fallbackSprite, resolver.Resolve(string.Empty));
            Assert.AreSame(fallbackSprite, resolver.Resolve("   \t  "));
            Assert.IsFalse(resolver.TryResolveExplicit("   ", out var explicitSprite));
            Assert.IsNull(explicitSprite);
        }

        [Test]
        public void Given_UnknownKey_When_ResolvedMultipleTimes_Then_ReturnsFallbackAndDeduplicatesEditorWarning()
        {
            Sprite fallbackSprite = CreateTestSprite("fallback");
            var iconCatalog = CreateIconCatalog(null, null, null, fallbackSprite);
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: true);

            LogAssert.Expect(LogType.Warning, new Regex("missing_icon_key_dedup"));

            Sprite first = resolver.Resolve("missing_icon_key_dedup");
            Sprite second = resolver.Resolve("MISSING_ICON_KEY_DEDUP");
            Sprite third = resolver.Resolve("  missing_icon_key_dedup  ");

            Assert.AreSame(fallbackSprite, first);
            Assert.AreSame(fallbackSprite, second);
            Assert.AreSame(fallbackSprite, third);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Given_CaseInsensitiveAndWhitespacePaddedKey_When_Resolved_Then_MatchesCanonicalEntry()
        {
            Sprite frameSprite = CreateTestSprite("frame_plastic_square");
            Sprite fallbackSprite = CreateTestSprite("fallback");

            var itemCatalog = CreateItemCatalog(CreateGlassesDef("frame_plastic_square", frameSprite));
            var iconCatalog = CreateIconCatalog(itemCatalog, null, null, fallbackSprite);
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            Assert.AreSame(frameSprite, resolver.Resolve("frame_plastic_square"));
            Assert.AreSame(frameSprite, resolver.Resolve("  FRAME_PLASTIC_SQUARE  "));
            Assert.IsTrue(resolver.TryResolveExplicit("Frame_Plastic_Square", out var resolved));
            Assert.AreSame(frameSprite, resolved);
        }

        [Test]
        public void Given_ExtraShelfSlotKey_When_Resolved_Then_NormalizesToCanonicalExtraShelfIcon()
        {
            Sprite shelfSprite = CreateTestSprite("furniture_extra_shelf");
            Sprite fallbackSprite = CreateTestSprite("fallback");

            var entries = new[]
            {
                new UiItemIconCatalog.IconEntry(ShopUpgradeCatalog.ExtraShelfId, shelfSprite)
            };
            var iconCatalog = CreateIconCatalog(null, null, entries, fallbackSprite);
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            string slotKey = ShopUpgradeCatalog.GetExtraShelfSlotUpgradeId(3);
            Assert.AreEqual(ShopUpgradeCatalog.ExtraShelfId, UiIconKeys.NormalizeKey(slotKey));
            Assert.AreSame(shelfSprite, resolver.Resolve(slotKey));
        }

        [Test]
        public void Given_NullIconCatalogWithFallbackItemCatalog_When_Constructed_Then_ResolvesRetailItemsSafely()
        {
            Sprite lensSprite = CreateTestSprite("lens_clear");
            var itemCatalog = CreateItemCatalog(CreateGlassesDef("lens_clear", lensSprite));

            var resolver = new UiItemIconResolver(null, itemCatalog, logMissingWarningsInEditor: false);

            Assert.AreSame(lensSprite, resolver.Resolve("lens_clear"));
            Assert.IsNull(resolver.FallbackSprite);
            Assert.IsNull(resolver.Resolve("unmapped_headless_key"));
        }

        [Test]
        public void Given_UiIconKeys_When_EnumeratingAllCanonicalKeys_Then_Contains37UniqueKeysExcludingFallback()
        {
            var keys = UiIconKeys.GetAllCanonicalIconKeys();
            var unique = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);

            Assert.AreEqual(37, keys.Count, "Expected 12 retail SKUs + 3 testine + 1 buyout deed + 17 upgrades/fixtures + 4 services = 37 canonical keys.");
            Assert.AreEqual(keys.Count, unique.Count, "Canonical icon keys must be unique (case-insensitive).");
            Assert.IsFalse(unique.Contains(UiIconKeys.Fallback), "Fallback key is the 38th sprite and must not be counted among canonical item keys.");
            Assert.IsTrue(unique.Contains(UiIconKeys.ServiceOpticalRx));
            Assert.IsTrue(unique.Contains(UiIconKeys.ServiceRepairScrew));
            Assert.IsTrue(unique.Contains(UiIconKeys.ServiceRepairBent));
            Assert.IsTrue(unique.Contains(UiIconKeys.ServiceRepairArm));
            Assert.IsTrue(unique.Contains(UiIconKeys.BuyoutDeed));
        }

        [Test]
        public void Given_RealProjectCatalogAssets_When_Validated_Then_All37CanonicalKeysResolveDistinctFromFallbackAndLegacyPlaceholder()
        {
            const string itemCatalogPath = "Assets/Data/Economy/Catalog/SItemCatalog.asset";
            const string iconCatalogPath = "Assets/Data/UI/UiItemIconCatalog.asset";
            const string legacyPlaceholderGuid = "b74c31d447d2f5d41a61081bdf5e7126";

            var itemCatalog = AssetDatabase.LoadAssetAtPath<SItemCatalog>(itemCatalogPath);
            var iconCatalog = AssetDatabase.LoadAssetAtPath<UiItemIconCatalog>(iconCatalogPath);

            Assert.IsNotNull(itemCatalog, $"Expected SItemCatalog at '{itemCatalogPath}'.");
            Assert.IsNotNull(iconCatalog, $"Expected UiItemIconCatalog at '{iconCatalogPath}'. Run Tools/OpticalShop/Setup/Import & Wire UI-007 Item Icons (SSoT).");
            Assert.AreSame(itemCatalog, iconCatalog.ItemCatalog, "UiItemIconCatalog must reference SItemCatalog as primary SSoT.");
            Assert.IsNotNull(iconCatalog.FallbackSprite, "UiItemIconCatalog.FallbackSprite must be assigned.");

            string fallbackGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(iconCatalog.FallbackSprite));
            Assert.AreNotEqual(legacyPlaceholderGuid, fallbackGuid, "FallbackSprite must not point to the legacy placeholder sprite.");

            Assert.IsNotNull(itemCatalog.items);
            Assert.AreEqual(12, itemCatalog.items.Length, "SItemCatalog must contain all 12 retail SKUs.");
            foreach (var sku in itemCatalog.items)
            {
                Assert.IsNotNull(sku, "SItemCatalog contains a null definition.");
                Assert.IsNotNull(sku.uiSprite, $"Retail SKU '{sku.itemId}' is missing its uiSprite.");
                Assert.AreNotSame(iconCatalog.FallbackSprite, sku.uiSprite, $"Retail SKU '{sku.itemId}' must not use fallbackSprite.");

                string spriteGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sku.uiSprite));
                Assert.AreNotEqual(legacyPlaceholderGuid, spriteGuid, $"Retail SKU '{sku.itemId}' still points to legacy placeholder sprite.");
            }

            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);
            var canonicalKeys = UiIconKeys.GetAllCanonicalIconKeys();
            var distinctSprites = new HashSet<Sprite>();

            for (int i = 0; i < canonicalKeys.Count; i++)
            {
                string key = canonicalKeys[i];
                Assert.IsTrue(resolver.HasExplicitIcon(key), $"Canonical key '{key}' is missing an explicit Sprite mapping.");

                Sprite resolved = resolver.Resolve(key);
                Assert.IsNotNull(resolved, $"Canonical key '{key}' resolved to null.");
                Assert.AreNotSame(iconCatalog.FallbackSprite, resolved, $"Canonical key '{key}' unexpectedly fell back to fallbackSprite.");
                Assert.IsTrue(distinctSprites.Add(resolved), $"Canonical key '{key}' shares Sprite '{resolved.name}' with another canonical key.");
            }

            Assert.AreEqual(37, distinctSprites.Count, "All 37 canonical keys must resolve to 37 distinct sprites.");
            Assert.AreSame(iconCatalog.FallbackSprite, resolver.Resolve("non_existent_ui007_key"));
        }

        [Test]
        public void Given_38IconPngAssets_When_ImportSettingsChecked_Then_AllAreSingle256SpritesWithoutMipMaps()
        {
            const string iconsFolder = "Assets/UI/Icons/Items";
            var allKeys = new List<string>(UiIconKeys.GetAllCanonicalIconKeys()) { UiIconKeys.Fallback };
            Assert.AreEqual(38, allKeys.Count);

            for (int i = 0; i < allKeys.Count; i++)
            {
                string key = allKeys[i];
                string path = $"{iconsFolder}/{key}.png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing PNG texture at '{path}'.");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, $"'{path}' must be imported as Sprite.");
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, $"'{path}' must use SpriteImportMode.Single.");
                Assert.IsFalse(importer.mipmapEnabled, $"'{path}' must have mipmapEnabled = false.");
                Assert.IsTrue(importer.alphaIsTransparency, $"'{path}' must have alphaIsTransparency = true.");

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, $"Failed to load Sprite at '{path}'.");
                Assert.AreEqual(256, sprite.texture.width, $"'{path}' width must be 256px.");
                Assert.AreEqual(256, sprite.texture.height, $"'{path}' height must be 256px.");
            }
        }
    }
}
