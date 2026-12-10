#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEngine;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Configures import settings for the GOKS-U Voxel Food & Icon Pack and automatically
    /// assigns matching 3D models and UI sprites onto all IngredientDefinition and RecipeDefinition assets.
    /// </summary>
    public static class FoodVisualAutoAssigner
    {
        private const string PackRoot = "Assets/Data/Asset/goks_u_food_3d_and_icons_pack";
        private const string AtlasPath = PackRoot + "/Food_Voxel_Atlas.png";
        private const string IconsRoot = PackRoot + "/Icons";
        private const string IngredientModelsDir = PackRoot + "/3D_Models/Ingredients";
        private const string RawDishModelsDir = PackRoot + "/3D_Models/RawDishes";
        private const string WokDishModelsDir = PackRoot + "/3D_Models/WokDishes";
        private const string CookedDishModelsDir = PackRoot + "/3D_Models/CookedDishes";
        private const string BurnedOnPlatePath = PackRoot + "/3D_Models/BurnedDishes/BurnedDish_OnPlate.obj";
        private const string BurnedWokPath = PackRoot + "/3D_Models/BurnedDishes/BurnedDish_Wok.obj";
        private const string IngredientIconsDir = IconsRoot + "/Ingredients";
        private const string MenuIconsDir = IconsRoot + "/Menus";
        private const string BurnedIconPath = IconsRoot + "/Burned/Icon_BurnedDish_OnPlate.png";

        private static readonly Dictionary<string, string> IngredientKeyAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "nasi", "NasiMatang" },
            { "nasiraw", "NasiMatang" },
            { "nasimatang", "NasiMatang" },
            { "sapi", "DagingSapi" },
            { "sapiraw", "DagingSapi" },
            { "dagingsapi", "DagingSapi" },
            { "ayam", "Ayam" },
            { "ayamraw", "Ayam" },
            { "bakso", "Bakso" },
            { "baksoraw", "Bakso" },
            { "beras", "Beras" },
            { "berasraw", "Beras" },
            { "kwetiau", "Kwetiau" },
            { "kwetiauraw", "Kwetiau" },
            { "mie", "Mie" },
            { "mieraw", "Mie" },
            { "sayur", "Sayur" },
            { "sayurraw", "Sayur" },
            { "telur", "Telur" },
            { "telurraw", "Telur" },
            { "udang", "Udang" },
            { "udangraw", "Udang" }
        };

        [MenuItem("Tools/Isometric Mobile/Auto-Assign 3D & Icons (Food Pack)")]
        public static void AutoAssignMenu()
        {
            string report = RunAutoAssign();
            Debug.Log("[FoodVisualAutoAssigner]\n" + report);
        }

        public static string RunAutoAssign()
        {
            int atlasConfigured = ConfigureAtlasImporter();
            int spritesConfigured = ConfigureIconSpriteImporters();

            Dictionary<string, GameObject> ingredientModels = IndexPrefabs(IngredientModelsDir, "Ing_");
            Dictionary<string, Sprite> ingredientIcons = IndexSprites(IngredientIconsDir, "Icon_Ing_");

            Dictionary<string, GameObject> rawModels = IndexPrefabs(RawDishModelsDir, "RawDish_");
            Dictionary<string, GameObject> wokModels = IndexPrefabs(WokDishModelsDir, "WokDish_");
            Dictionary<string, GameObject> cookedModels = IndexPrefabs(CookedDishModelsDir, "CookedDish_");
            Dictionary<string, Sprite> menuIcons = IndexSprites(MenuIconsDir, "Icon_Menu_");

            GameObject burnedPlateModel = AssetDatabase.LoadAssetAtPath<GameObject>(BurnedOnPlatePath);
            GameObject burnedWokModel = AssetDatabase.LoadAssetAtPath<GameObject>(BurnedWokPath);
            Sprite burnedIcon = AssetDatabase.LoadAssetAtPath<Sprite>(BurnedIconPath);

            int ingUpdated = 0;
            int ingMissing = 0;
            string[] ingGuids = AssetDatabase.FindAssets("t:IngredientDefinition", new[] { "Assets/Data" });
            for (int i = 0; i < ingGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(ingGuids[i]);
                IngredientDefinition ing = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(assetPath);
                if (ing == null) continue;

                string key = ResolveIngredientKey(ing);
                ingredientModels.TryGetValue(key, out GameObject model);
                ingredientIcons.TryGetValue(key, out Sprite icon);

                if (model == null && icon == null)
                {
                    ingMissing++;
                    Debug.LogWarning($"[FoodVisualAutoAssigner] Tidak ditemukan model/icon untuk Ingredient '{ing.name}' (key='{key}').");
                    continue;
                }

                Undo.RecordObject(ing, "Auto-Assign Ingredient Visuals");
                ing.SetVisuals(model != null ? model : ing.ItemPrefab, icon != null ? icon : ing.Icon);
                EditorUtility.SetDirty(ing);
                ingUpdated++;
            }

            int recUpdated = 0;
            int recMissing = 0;
            string[] recGuids = AssetDatabase.FindAssets("t:RecipeDefinition", new[] { "Assets/Data" });
            for (int i = 0; i < recGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(recGuids[i]);
                RecipeDefinition rec = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(assetPath);
                if (rec == null) continue;

                string key = ResolveRecipeKey(rec);
                rawModels.TryGetValue(key, out GameObject rawModel);
                wokModels.TryGetValue(key, out GameObject wokModel);
                cookedModels.TryGetValue(key, out GameObject cookedModel);
                menuIcons.TryGetValue(key, out Sprite menuIcon);

                if (rawModel == null && wokModel == null && cookedModel == null && menuIcon == null)
                {
                    recMissing++;
                    Debug.LogWarning($"[FoodVisualAutoAssigner] Tidak ditemukan model/icon untuk Recipe '{rec.name}' (key='{key}').");
                    continue;
                }

                Undo.RecordObject(rec, "Auto-Assign Recipe Visuals");
                rec.SetVisuals(
                    rawModel != null ? rawModel : rec.RawDishPrefab,
                    wokModel != null ? wokModel : rec.WokDishPrefab,
                    cookedModel != null ? cookedModel : rec.CookedDishPrefab,
                    burnedPlateModel != null ? burnedPlateModel : rec.BurnedDishPrefab,
                    burnedWokModel != null ? burnedWokModel : rec.BurnedWokDishPrefab,
                    menuIcon != null ? menuIcon : rec.Icon,
                    burnedIcon != null ? burnedIcon : rec.BurnedIcon);
                EditorUtility.SetDirty(rec);
                recUpdated++;
            }

            AssetDatabase.SaveAssets();

            return $"AtlasUpdated={atlasConfigured}, IconSpritesUpdated={spritesConfigured}, " +
                   $"IngredientsAssigned={ingUpdated}/{ingGuids.Length} (missing={ingMissing}), " +
                   $"RecipesAssigned={recUpdated}/{recGuids.Length} (missing={recMissing})";
        }

        private static int ConfigureAtlasImporter()
        {
            TextureImporter importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null) return 0;

            bool changed = false;
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                return 1;
            }

            return 0;
        }

        private static int ConfigureIconSpriteImporters()
        {
            if (!AssetDatabase.IsValidFolder(IconsRoot)) return 0;

            int updated = 0;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { IconsRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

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

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }

            return updated;
        }

        private static Dictionary<string, GameObject> IndexPrefabs(string folder, string prefix)
        {
            Dictionary<string, GameObject> map = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(folder)) return map;

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;

                string fileKey = Path.GetFileNameWithoutExtension(path);
                if (fileKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    fileKey = fileKey.Substring(prefix.Length);
                }

                string normalized = NormalizeKey(fileKey);
                if (!map.ContainsKey(normalized))
                {
                    map.Add(normalized, go);
                }
            }

            return map;
        }

        private static Dictionary<string, Sprite> IndexSprites(string folder, string prefix)
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(folder)) return map;

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;

                string fileKey = Path.GetFileNameWithoutExtension(path);
                if (fileKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    fileKey = fileKey.Substring(prefix.Length);
                }

                string normalized = NormalizeKey(fileKey);
                if (!map.ContainsKey(normalized))
                {
                    map.Add(normalized, sprite);
                }
            }

            return map;
        }

        private static string ResolveIngredientKey(IngredientDefinition ing)
        {
            string raw = ing.name;
            if (raw.StartsWith("Ing_", StringComparison.OrdinalIgnoreCase))
            {
                raw = raw.Substring("Ing_".Length);
            }

            string normalized = NormalizeKey(raw);
            if (IngredientKeyAliases.TryGetValue(normalized, out string mapped))
            {
                return NormalizeKey(mapped);
            }

            string idNorm = NormalizeKey(ing.IngredientId);
            if (IngredientKeyAliases.TryGetValue(idNorm, out string mappedById))
            {
                return NormalizeKey(mappedById);
            }

            return normalized;
        }

        private static string ResolveRecipeKey(RecipeDefinition rec)
        {
            string raw = rec.name;
            if (raw.StartsWith("Recipe_", StringComparison.OrdinalIgnoreCase))
            {
                raw = raw.Substring("Recipe_".Length);
            }

            string normalized = NormalizeKey(raw);
            return !string.IsNullOrEmpty(normalized) ? normalized : NormalizeKey(rec.RecipeId);
        }

        private static string NormalizeKey(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            char[] buf = new char[value.Length];
            int count = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    buf[count++] = char.ToLowerInvariant(c);
                }
            }

            return new string(buf, 0, count);
        }
    }
}
#endif
