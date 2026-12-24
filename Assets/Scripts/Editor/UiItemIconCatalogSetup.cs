using System;
using System.Collections.Generic;
using Blocks.Gameplay.Economy.Data;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpticalShop.Editor
{
    /// <summary>
    /// Editor-only SSoT asset importer and wiring utility for UI-007 (Visual Item Previews & Iconography).
    /// Configures 256x256 Sprite import settings on Assets/UI/Icons/Items/*.png, wires SGlassesItemDefinition.uiSprite,
    /// creates/updates Assets/Data/UI/UiItemIconCatalog.asset, and binds it on GameCompositionRoot in OpticalShop.unity
    /// strictly via Unity Editor APIs (zero raw YAML edits).
    /// </summary>
    public static class UiItemIconCatalogSetup
    {
        public const string IconsFolder = "Assets/UI/Icons/Items";
        public const string ItemCatalogAssetPath = "Assets/Data/Economy/Catalog/SItemCatalog.asset";
        public const string FurnituresFolder = "Assets/Data/Economy/Furnitures";
        public const string IconCatalogFolder = "Assets/Data/UI";
        public const string IconCatalogAssetPath = "Assets/Data/UI/UiItemIconCatalog.asset";
        private const string MenuPath = "Tools/OpticalShop/Setup/Import & Wire UI-007 Item Icons (SSoT)";

        [MenuItem(MenuPath, false, 110)]
        public static void ImportAndWireAllIcons()
        {
            EnsureFolderPath(IconsFolder);
            EnsureFolderPath(IconCatalogFolder);

            var allKeys = new List<string>(UiIconKeys.GetAllCanonicalIconKeys());
            allKeys.Add(UiIconKeys.Fallback);

            // 1. Validate presence & configure Sprite import settings for all 38 PNGs
            var missingFiles = new List<string>();
            int reimportedCount = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < allKeys.Count; i++)
                {
                    string key = allKeys[i];
                    string pngPath = $"{IconsFolder}/{key}.png";
                    var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
                    if (importer == null)
                    {
                        missingFiles.Add(pngPath);
                        continue;
                    }

                    bool changed = false;
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        changed = true;
                    }
                    if (importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.spriteImportMode = SpriteImportMode.Single;
                        changed = true;
                    }
                    if (importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        changed = true;
                    }
                    if (importer.filterMode != FilterMode.Bilinear)
                    {
                        importer.filterMode = FilterMode.Bilinear;
                        changed = true;
                    }
                    if (!importer.alphaIsTransparency)
                    {
                        importer.alphaIsTransparency = true;
                        changed = true;
                    }
                    if (!importer.sRGBTexture)
                    {
                        importer.sRGBTexture = true;
                        changed = true;
                    }
                    if (importer.maxTextureSize != 256)
                    {
                        importer.maxTextureSize = 256;
                        changed = true;
                    }
                    if (importer.textureCompression != TextureImporterCompression.Compressed)
                    {
                        importer.textureCompression = TextureImporterCompression.Compressed;
                        changed = true;
                    }

                    if (changed)
                    {
                        importer.SaveAndReimport();
                        reimportedCount++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            if (missingFiles.Count > 0)
            {
                Debug.LogError(
                    $"[UiItemIconCatalogSetup] Missing {missingFiles.Count} PNG file(s) in '{IconsFolder}'. Export all 38 PNGs first:\n- "
                    + string.Join("\n- ", missingFiles));
                return;
            }

            // Load all 38 sprites
            var spritesByKey = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allKeys.Count; i++)
            {
                string key = allKeys[i];
                string pngPath = $"{IconsFolder}/{key}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                if (sprite == null)
                {
                    Debug.LogError($"[UiItemIconCatalogSetup] Failed to load Sprite sub-asset at '{pngPath}'.");
                    return;
                }
                spritesByKey[key] = sprite;
            }

            // 2. Wire SItemCatalog (12 SGlassesItemDefinition.uiSprite) — Primary SSoT
            var itemCatalog = AssetDatabase.LoadAssetAtPath<SItemCatalog>(ItemCatalogAssetPath);
            if (itemCatalog == null)
            {
                Debug.LogError($"[UiItemIconCatalogSetup] Could not load SItemCatalog at '{ItemCatalogAssetPath}'.");
                return;
            }

            var coveredByPrimarySsot = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int skuWiredCount = 0;
            if (itemCatalog.items != null)
            {
                for (int i = 0; i < itemCatalog.items.Length; i++)
                {
                    var def = itemCatalog.items[i];
                    if (def == null || string.IsNullOrWhiteSpace(def.itemId))
                        continue;

                    if (spritesByKey.TryGetValue(def.itemId, out var sprite))
                    {
                        var defSo = new SerializedObject(def);
                        var spriteProp = defSo.FindProperty("uiSprite");
                        if (spriteProp != null)
                        {
                            spriteProp.objectReferenceValue = sprite;
                            defSo.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(def);
                            coveredByPrimarySsot.Add(def.itemId);
                            skuWiredCount++;
                        }
                    }
                }
            }

            // 3. Discover SFurnitureItemDefinition assets & wire uiSprite where canonical key matches
            var furnitureDefs = new List<SFurnitureItemDefinition>();
            if (AssetDatabase.IsValidFolder(FurnituresFolder))
            {
                string[] guids = AssetDatabase.FindAssets("t:SFurnitureItemDefinition", new[] { FurnituresFolder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var furn = AssetDatabase.LoadAssetAtPath<SFurnitureItemDefinition>(assetPath);
                    if (furn == null) continue;
                    furnitureDefs.Add(furn);

                    if (!string.IsNullOrWhiteSpace(furn.itemId) && spritesByKey.TryGetValue(furn.itemId, out var furnSprite))
                    {
                        var furnSo = new SerializedObject(furn);
                        var spriteProp = furnSo.FindProperty("uiSprite");
                        if (spriteProp != null)
                        {
                            spriteProp.objectReferenceValue = furnSprite;
                            furnSo.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(furn);
                            coveredByPrimarySsot.Add(furn.itemId);
                        }
                    }
                }
            }

            // 4. Create or update Assets/Data/UI/UiItemIconCatalog.asset (zero duplication with SSoT)
            var iconCatalog = AssetDatabase.LoadAssetAtPath<UiItemIconCatalog>(IconCatalogAssetPath);
            if (iconCatalog == null)
            {
                iconCatalog = ScriptableObject.CreateInstance<UiItemIconCatalog>();
                AssetDatabase.CreateAsset(iconCatalog, IconCatalogAssetPath);
            }

            var supplementaryEntries = new List<UiItemIconCatalog.IconEntry>();
            var canonicalKeys = UiIconKeys.GetAllCanonicalIconKeys();
            for (int i = 0; i < canonicalKeys.Count; i++)
            {
                string key = canonicalKeys[i];
                if (coveredByPrimarySsot.Contains(key))
                    continue;

                supplementaryEntries.Add(new UiItemIconCatalog.IconEntry(key, spritesByKey[key]));
            }

            var catalogSo = new SerializedObject(iconCatalog);
            catalogSo.FindProperty("_itemCatalog").objectReferenceValue = itemCatalog;

            var furnArrayProp = catalogSo.FindProperty("_furnitureDefinitions");
            furnArrayProp.arraySize = furnitureDefs.Count;
            for (int i = 0; i < furnitureDefs.Count; i++)
            {
                furnArrayProp.GetArrayElementAtIndex(i).objectReferenceValue = furnitureDefs[i];
            }

            var entriesProp = catalogSo.FindProperty("_entries");
            entriesProp.arraySize = supplementaryEntries.Count;
            for (int i = 0; i < supplementaryEntries.Count; i++)
            {
                var elem = entriesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("key").stringValue = supplementaryEntries[i].key;
                elem.FindPropertyRelative("sprite").objectReferenceValue = supplementaryEntries[i].sprite;
            }

            catalogSo.FindProperty("_fallbackSprite").objectReferenceValue = spritesByKey[UiIconKeys.Fallback];
            catalogSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(iconCatalog);

            AssetDatabase.SaveAssets();

            // 5. Wire _uiItemIconCatalog onto GameCompositionRoot in the active scene (OpticalShop.unity)
            var activeScene = SceneManager.GetActiveScene();
            var gcr = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>(FindObjectsInactive.Include);
            string sceneReport;
            if (gcr != null)
            {
                Undo.RecordObject(gcr, "Wire UiItemIconCatalog on GameCompositionRoot");
                var gcrSo = new SerializedObject(gcr);
                gcrSo.FindProperty("_uiItemIconCatalog").objectReferenceValue = iconCatalog;
                gcrSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gcr);
                if (activeScene.IsValid() && activeScene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(activeScene);
                }
                sceneReport = $"GameCompositionRoot wired in '{activeScene.name}' (press Ctrl+S to save scene).";
            }
            else
            {
                sceneReport = "WARNING: GameCompositionRoot not found in active scene. Open Assets/Scenes/OpticalShop.unity and re-run this menu item.";
            }

            Debug.Log(
                $"[UiItemIconCatalogSetup] UI-007 SSoT wiring complete: {spritesByKey.Count}/38 sprites verified "
                + $"({reimportedCount} reimported), {skuWiredCount}/12 SGlassesItemDefinition wired, "
                + $"{furnitureDefs.Count} SFurnitureItemDefinition linked, {supplementaryEntries.Count} supplementary entries + fallback wired into '{IconCatalogAssetPath}'. "
                + sceneReport);
        }

        private static void EnsureFolderPath(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
