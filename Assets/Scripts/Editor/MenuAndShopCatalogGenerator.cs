#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEngine;

namespace IsometricMobile.Editor
{
	public static class MenuAndShopCatalogGenerator
	{
		private const string IngredientsFolder = "Assets/Data/Ingredients";
		private const string RecipesFolder = "Assets/Data/Recipes";
		private const string ShopsFolder = "Assets/Data/Shops";

		[MenuItem("Tools/Isometric Mobile/Generate Menus + Shop Catalog Items (from spec)")]
		public static void GenerateAll()
		{
			EnsureFolders();

			// 1) Ingredients
			Dictionary<string, IngredientDefinition> ing = EnsureIngredients();

			// 2) Recipes (menus)
			EnsureRecipes(ing);

			// 3) Shop catalogs
			PopulateWarungKelontong(ing);
			PopulateSayur24Jam(ing);
			PopulateMinimarket(ing);
			PopulateKopdes(ing);

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();

			EditorUtility.DisplayDialog(
				"Generate Menus + Shops",
				"Selesai.\n" +
				"- Ingredients: Assets/Data/Ingredients\n" +
				"- Recipes: Assets/Data/Recipes\n" +
				"- Shop catalogs di-update: Assets/Data/Shops/*\n\n" +
				"Cek Inspector untuk fine-tune (prefab 3D, warna, dll).",
				"OK");
			Debug.Log("[MenuAndShopCatalogGenerator] Selesai generate ingredients, recipes, dan shop catalogs.");
		}

		private static void EnsureFolders()
		{
			EnsureFolder("Assets", "Data");
			EnsureFolder("Assets/Data", "Ingredients");
			EnsureFolder("Assets/Data", "Recipes");
			EnsureFolder("Assets/Data", "Shops");
		}

		private static void EnsureFolder(string parent, string folder)
		{
			string path = $"{parent}/{folder}";
			if (!AssetDatabase.IsValidFolder(path))
			{
				AssetDatabase.CreateFolder(parent, folder);
			}
		}

		private static IngredientDefinition FindOrCreateIngredient(
			Dictionary<string, IngredientDefinition> cache,
			string key,
			string assetName,
			string ingredientId,
			string displayName,
			Color color,
			float decayPerSec = 0.25f)
		{
			if (cache.TryGetValue(key, out IngredientDefinition existing) && existing != null)
			{
				return existing;
			}

			// try load existing
			string path = $"{IngredientsFolder}/{assetName}.asset";
			IngredientDefinition def = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(path);
			if (def == null)
			{
				def = ScriptableObject.CreateInstance<IngredientDefinition>();
				AssetDatabase.CreateAsset(def, path);
			}

			var so = new SerializedObject(def);
			so.FindProperty("ingredientId").stringValue = ingredientId;
			so.FindProperty("displayName").stringValue = displayName;
			so.FindProperty("visualColor").colorValue = color;
			so.FindProperty("maxFreshness").floatValue = 100f;
			so.FindProperty("baseDecayPerSecond").floatValue = decayPerSec;
			so.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(def);

			cache[key] = def;
			return def;
		}

		private static Dictionary<string, IngredientDefinition> EnsureIngredients()
		{
			var dict = new Dictionary<string, IngredientDefinition>();

			// Berdasarkan tabel bahan
			FindOrCreateIngredient(dict, "beras_raw", "Ing_Beras", "beras_raw", "Beras 1 kg", new Color(0.95f, 0.93f, 0.78f), 0.15f);
			FindOrCreateIngredient(dict, "mie_raw", "Ing_Mie", "mie_raw", "Mie", new Color(0.92f, 0.82f, 0.55f), 0.18f);
			FindOrCreateIngredient(dict, "kwetiau_raw", "Ing_Kwetiau", "kwetiau_raw", "Kwetiau", new Color(0.98f, 0.98f, 0.93f), 0.35f);
			FindOrCreateIngredient(dict, "telur_raw", "Ing_Telur", "telur_raw", "Telur", new Color(0.97f, 0.84f, 0.35f), 0.22f);
			FindOrCreateIngredient(dict, "sayur_raw", "Ing_Sayur", "sayur_raw", "Sayur", new Color(0.40f, 0.78f, 0.35f), 0.6f);
			FindOrCreateIngredient(dict, "ayam_raw", "Ing_Ayam", "ayam_raw", "Ayam", new Color(0.95f, 0.78f, 0.62f), 0.8f);
			FindOrCreateIngredient(dict, "bakso_raw", "Ing_Bakso", "bakso_raw", "Bakso", new Color(0.82f, 0.55f, 0.50f), 0.7f);
			FindOrCreateIngredient(dict, "udang_raw", "Ing_Udang", "udang_raw", "Udang", new Color(0.95f, 0.60f, 0.55f), 1.0f);
			FindOrCreateIngredient(dict, "sapi_raw", "Ing_Sapi", "sapi_raw", "Daging Sapi", new Color(0.72f, 0.30f, 0.28f), 0.9f);

			return dict;
		}

		private static void EnsureRecipe(
			Dictionary<string, IngredientDefinition> ing,
			string assetName,
			string recipeId,
			string displayName,
			string ingKeyA,
			string ingKeyB,
			float cookDuration,
			float burnGraceDuration,
			int sellPrice,
			bool unlockedAtStart,
			int requiredStoveLevel,
			int requiredSkillLevel)
		{
			string path = $"{RecipesFolder}/{assetName}.asset";
			RecipeDefinition def = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(path);
			if (def == null)
			{
				def = ScriptableObject.CreateInstance<RecipeDefinition>();
				AssetDatabase.CreateAsset(def, path);
			}

			var reqA = new IngredientRequirement(ing[ingKeyA], 1);
			var reqB = new IngredientRequirement(ing[ingKeyB], 1);
			var reqs = new[] { reqA, reqB };

			// Use reflection-like via SerializedObject for private fields
			var so = new SerializedObject(def);
			so.FindProperty("recipeId").stringValue = recipeId;
			so.FindProperty("displayName").stringValue = displayName;

			// requiredIngredients array
			var arr = so.FindProperty("requiredIngredients");
			arr.arraySize = 2;
			var el0 = arr.GetArrayElementAtIndex(0);
			el0.FindPropertyRelative("ingredient").objectReferenceValue = ing[ingKeyA];
			el0.FindPropertyRelative("amount").intValue = 1;
			var el1 = arr.GetArrayElementAtIndex(1);
			el1.FindPropertyRelative("ingredient").objectReferenceValue = ing[ingKeyB];
			el1.FindPropertyRelative("amount").intValue = 1;

			so.FindProperty("requiredIngredient").objectReferenceValue = ing[ingKeyA]; // legacy first
			so.FindProperty("cookDuration").floatValue = cookDuration;
			so.FindProperty("burnGraceDuration").floatValue = burnGraceDuration;
			so.FindProperty("sellPrice").intValue = sellPrice;
			so.FindProperty("unlockedAtStart").boolValue = unlockedAtStart;
			so.FindProperty("requiredStoveLevel").intValue = Mathf.Max(1, requiredStoveLevel);
			so.FindProperty("requiredSkillLevel").intValue = Mathf.Clamp(requiredSkillLevel, 1, 10);

			so.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(def);
		}

		private static void EnsureRecipes(Dictionary<string, IngredientDefinition> ing)
		{
			// Tabel: (cook / burn). Contoh "3,5 dtk / 4,5 dtk"
			EnsureRecipe(ing, "Recipe_NasiGoreng", "nasi_goreng", "Nasi Goreng", "beras_raw", "telur_raw",
				cookDuration: 3.5f, burnGraceDuration: 4.5f, sellPrice: 18000, unlockedAtStart: true, requiredStoveLevel: 1, requiredSkillLevel: 1);

			EnsureRecipe(ing, "Recipe_MieGoreng", "mie_goreng", "Mie Goreng", "mie_raw", "telur_raw",
				cookDuration: 3.0f, burnGraceDuration: 4.5f, sellPrice: 15000, unlockedAtStart: false, requiredStoveLevel: 2, requiredSkillLevel: 2);

			EnsureRecipe(ing, "Recipe_TumisSayurTelur", "tumis_sayur", "Tumis Sayur Telur", "sayur_raw", "telur_raw",
				cookDuration: 3.0f, burnGraceDuration: 4.5f, sellPrice: 16000, unlockedAtStart: false, requiredStoveLevel: 2, requiredSkillLevel: 2);

			EnsureRecipe(ing, "Recipe_NasiAyam", "nasi_ayam", "Nasi Ayam", "beras_raw", "ayam_raw",
				cookDuration: 4.5f, burnGraceDuration: 4.5f, sellPrice: 24000, unlockedAtStart: false, requiredStoveLevel: 2, requiredSkillLevel: 3);

			EnsureRecipe(ing, "Recipe_MieBakso", "mie_bakso", "Mie Bakso", "mie_raw", "bakso_raw",
				cookDuration: 3.5f, burnGraceDuration: 4.5f, sellPrice: 20000, unlockedAtStart: false, requiredStoveLevel: 3, requiredSkillLevel: 4);

			EnsureRecipe(ing, "Recipe_MieAyam", "mie_ayam", "Mie Ayam", "mie_raw", "ayam_raw",
				cookDuration: 4.0f, burnGraceDuration: 4.5f, sellPrice: 21000, unlockedAtStart: false, requiredStoveLevel: 3, requiredSkillLevel: 4);

			EnsureRecipe(ing, "Recipe_NasiGorengBakso", "nasi_goreng_bakso", "Nasi Goreng Bakso", "beras_raw", "bakso_raw",
				cookDuration: 4.0f, burnGraceDuration: 4.5f, sellPrice: 23000, unlockedAtStart: false, requiredStoveLevel: 3, requiredSkillLevel: 5);

			EnsureRecipe(ing, "Recipe_CapcayAyam", "capcay_ayam", "Capcay Ayam", "sayur_raw", "ayam_raw",
				cookDuration: 4.5f, burnGraceDuration: 4.5f, sellPrice: 25000, unlockedAtStart: false, requiredStoveLevel: 3, requiredSkillLevel: 5);

			EnsureRecipe(ing, "Recipe_KwetiauGoreng", "kwetiau_goreng", "Kwetiau Goreng", "kwetiau_raw", "telur_raw",
				cookDuration: 4.0f, burnGraceDuration: 4.5f, sellPrice: 24000, unlockedAtStart: false, requiredStoveLevel: 4, requiredSkillLevel: 6);

			EnsureRecipe(ing, "Recipe_KwetiauAyam", "kwetiau_ayam", "Kwetiau Ayam", "kwetiau_raw", "ayam_raw",
				cookDuration: 4.5f, burnGraceDuration: 4.5f, sellPrice: 28000, unlockedAtStart: false, requiredStoveLevel: 4, requiredSkillLevel: 6);

			EnsureRecipe(ing, "Recipe_MieSeafood", "mie_seafood", "Mie Seafood", "mie_raw", "udang_raw",
				cookDuration: 4.5f, burnGraceDuration: 4.0f, sellPrice: 32000, unlockedAtStart: false, requiredStoveLevel: 4, requiredSkillLevel: 7);

			EnsureRecipe(ing, "Recipe_NasiGorengSeafood", "nasi_goreng_seafood", "Nasi Goreng Seafood", "beras_raw", "udang_raw",
				cookDuration: 5.0f, burnGraceDuration: 4.0f, sellPrice: 34000, unlockedAtStart: false, requiredStoveLevel: 4, requiredSkillLevel: 7);

			EnsureRecipe(ing, "Recipe_KwetiauSeafood", "kwetiau_seafood", "Kwetiau Seafood", "kwetiau_raw", "udang_raw",
				cookDuration: 5.0f, burnGraceDuration: 4.0f, sellPrice: 38000, unlockedAtStart: false, requiredStoveLevel: 5, requiredSkillLevel: 8);

			EnsureRecipe(ing, "Recipe_NasiSapiLadaHitam", "nasi_sapi_lada_hitam", "Nasi Sapi Lada Hitam", "beras_raw", "sapi_raw",
				cookDuration: 5.5f, burnGraceDuration: 4.0f, sellPrice: 42000, unlockedAtStart: false, requiredStoveLevel: 5, requiredSkillLevel: 9);
		}

		private static void SetCatalogItems(ShopCatalogDefinition catalog, List<ShopItemEntry> items)
		{
			if (catalog == null) return;
			var so = new SerializedObject(catalog);
			var arr = so.FindProperty("items");
			arr.arraySize = items.Count;
			for (int i = 0; i < items.Count; i++)
			{
				var el = arr.GetArrayElementAtIndex(i);
				el.FindPropertyRelative("ingredient").objectReferenceValue = items[i].ingredient;
				el.FindPropertyRelative("price").intValue = items[i].price;
				el.FindPropertyRelative("quality").enumValueIndex = (int)items[i].quality;
				el.FindPropertyRelative("dailyQuota").intValue = items[i].dailyQuota;
			}
			so.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(catalog);
		}

		private static ShopCatalogDefinition LoadCatalog(string assetFileName)
		{
			string path = $"{ShopsFolder}/{assetFileName}.asset";
			return AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(path);
		}

		private static void PopulateKopdes(Dictionary<string, IngredientDefinition> ing)
		{
			var cat = LoadCatalog("Shop_Kopdes");
			if (cat == null)
			{
				Debug.LogWarning("[MenuAndShopCatalogGenerator] Shop_Kopdes.asset tidak ditemukan.");
				return;
			}

			// Kopdes (★1 / Kuota): Beras Rp12.500 (3/hari), Mie Rp2.500 (5/hari), Telur Rp2.500 (6/hari), Ayam Rp5.000 (4/hari). Lainnya “-” di tabel.
			var list = new List<ShopItemEntry>
			{
				new ShopItemEntry { ingredient = ing["beras_raw"], price = 12500, quality = IngredientStar.Biasa, dailyQuota = 3 },
				new ShopItemEntry { ingredient = ing["mie_raw"], price = 2500, quality = IngredientStar.Biasa, dailyQuota = 5 },
				new ShopItemEntry { ingredient = ing["telur_raw"], price = 2500, quality = IngredientStar.Biasa, dailyQuota = 6 },
				new ShopItemEntry { ingredient = ing["ayam_raw"], price = 5000, quality = IngredientStar.Biasa, dailyQuota = 4 },
			};
			SetCatalogItems(cat, list);
		}

		private static void PopulateWarungKelontong(Dictionary<string, IngredientDefinition> ing)
		{
			var cat = LoadCatalog("Shop_WarungKelontong");
			if (cat == null)
			{
				Debug.LogWarning("[MenuAndShopCatalogGenerator] Shop_WarungKelontong.asset tidak ditemukan.");
				return;
			}

			// Warung (★1 Biasa): Beras Rp15.000 (Rp3000/porsi) — interpretasi harga beli item: Rp15.000 sesuai tabel kolom; kuota tidak disebut -> 0
			var list = new List<ShopItemEntry>
			{
				new ShopItemEntry { ingredient = ing["beras_raw"], price = 15000, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["mie_raw"], price = 3000, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["kwetiau_raw"], price = 4000, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["telur_raw"], price = 3000, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["sayur_raw"], price = 2500, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["ayam_raw"], price = 6000, quality = IngredientStar.Biasa, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["bakso_raw"], price = 5000, quality = IngredientStar.Biasa, dailyQuota = 0 },
			};
			SetCatalogItems(cat, list);
		}

		private static void PopulateSayur24Jam(Dictionary<string, IngredientDefinition> ing)
		{
			var cat = LoadCatalog("Shop_Sayur24Jam");
			if (cat == null)
			{
				Debug.LogWarning("[MenuAndShopCatalogGenerator] Shop_Sayur24Jam.asset tidak ditemukan.");
				return;
			}

			// Toko Sayur 24J (★★ Segar): Beras Rp17.500, Kwetiau Rp5.500, Telur Rp4.000, Sayur Rp3.500, Ayam Rp7.500, Bakso Rp6.500, Udang Rp9.000 (★1) / Rp11.000 (★★), Sapi Rp13.500 (★1) / Rp15.000 (★★). Mie “-”.
			var list = new List<ShopItemEntry>
			{
				new ShopItemEntry { ingredient = ing["beras_raw"], price = 17500, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["kwetiau_raw"], price = 5500, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["telur_raw"], price = 4000, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["sayur_raw"], price = 3500, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["ayam_raw"], price = 7500, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["bakso_raw"], price = 6500, quality = IngredientStar.Segar, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["udang_raw"], price = 9000, quality = IngredientStar.Biasa, dailyQuota = 0 }, // ★1
				new ShopItemEntry { ingredient = ing["udang_raw"], price = 11000, quality = IngredientStar.Segar, dailyQuota = 0 }, // ★★
				new ShopItemEntry { ingredient = ing["sapi_raw"], price = 13500, quality = IngredientStar.Biasa, dailyQuota = 0 }, // ★1
				new ShopItemEntry { ingredient = ing["sapi_raw"], price = 15000, quality = IngredientStar.Segar, dailyQuota = 0 }, // ★★
			};
			SetCatalogItems(cat, list);
		}

		private static void PopulateMinimarket(Dictionary<string, IngredientDefinition> ing)
		{
			var cat = LoadCatalog("Shop_Minimarket");
			if (cat == null)
			{
				Debug.LogWarning("[MenuAndShopCatalogGenerator] Shop_Minimarket.asset tidak ditemukan.");
				return;
			}

			// Minimarket (★★★ Premium): Beras Rp20.000, Mie Rp4.000(★★)/Rp5.500(★★★), Kwetiau Rp7.000, Telur Rp5.500, Sayur Rp5.000, Ayam Rp9.500, Bakso Rp8.500, Udang Rp14.000, Sapi Rp18.500
			var list = new List<ShopItemEntry>
			{
				new ShopItemEntry { ingredient = ing["beras_raw"], price = 20000, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["mie_raw"], price = 4000, quality = IngredientStar.Segar, dailyQuota = 0 }, // ★★
				new ShopItemEntry { ingredient = ing["mie_raw"], price = 5500, quality = IngredientStar.Premium, dailyQuota = 0 }, // ★★★
				new ShopItemEntry { ingredient = ing["kwetiau_raw"], price = 7000, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["telur_raw"], price = 5500, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["sayur_raw"], price = 5000, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["ayam_raw"], price = 9500, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["bakso_raw"], price = 8500, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["udang_raw"], price = 14000, quality = IngredientStar.Premium, dailyQuota = 0 },
				new ShopItemEntry { ingredient = ing["sapi_raw"], price = 18500, quality = IngredientStar.Premium, dailyQuota = 0 },
			};
			SetCatalogItems(cat, list);
		}
	}
}
#endif