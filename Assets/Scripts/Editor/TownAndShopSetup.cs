#if UNITY_EDITOR
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
	public static class TownAndShopSetup
	{
		private const string ShopsFolder = "Assets/Data/Shops";
		private const string ScenesFolder = "Assets/Scenes";

		[MenuItem("Tools/Isometric Mobile/Setup Town & Shop Scenes (Generate Assets + Build Settings)")]
		public static void SetupAll()
		{
			EnsureFolders();
			EnsureShopCatalogAssets();
			EnsureScenesInBuildSettings();
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			EditorUtility.DisplayDialog(
				"Town & Shop Setup",
				"Shop catalog assets dibuat/diperbarui di Assets/Data/Shops.\n" +
				"Build Settings diperbarui (Kios + TownStreetScene + WarungKelontongScene + Sayur24JamScene + MinimarketScene + KopdesScene).\n\n" +
				"CATATAN: Scene .unity untuk Town/Shop belum di-auto-generate isi detailnya (agar aman). " +
				"Buat scene baru di Unity: TownStreetScene, WarungKelontongScene, Sayur24JamScene, MinimarketScene, KopdesScene, " +
				"lalu ikuti checklist di Console / instruksi user untuk menaruh Player, Canvas (ItemListPopupUI), SceneTransitionStation, ShopCounterStation, Spawn points.",
				"OK");
			Debug.Log("[TownAndShopSetup] Selesai. Cek Assets/Data/Shops dan Build Settings. Lanjutkan pembuatan isi scene secara manual di Editor (lihat dialog).");
		}

		private static void EnsureFolders()
		{
			if (!AssetDatabase.IsValidFolder("Assets/Data"))
			{
				AssetDatabase.CreateFolder("Assets", "Data");
			}
			if (!AssetDatabase.IsValidFolder(ShopsFolder))
			{
				AssetDatabase.CreateFolder("Assets/Data", "Shops");
			}
			if (!AssetDatabase.IsValidFolder(ScenesFolder))
			{
				AssetDatabase.CreateFolder("Assets", "Scenes");
			}
		}

		private static void EnsureShopCatalogAssets()
		{
			CreateOrUpdateCatalog(
				"Shop_WarungKelontong",
				"Warung Kelontong",
				is24Hours: false,
				openHour: 6,
				closeHour: 21,
				isKopdes: false,
				requireKopdesCard: false);

			CreateOrUpdateCatalog(
				"Shop_Sayur24Jam",
				"Sayur 24 Jam",
				is24Hours: true,
				openHour: 0,
				closeHour: 24,
				isKopdes: false,
				requireKopdesCard: false);

			CreateOrUpdateCatalog(
				"Shop_Minimarket",
				"Minimarket",
				is24Hours: false,
				openHour: 7,
				closeHour: 22,
				isKopdes: false,
				requireKopdesCard: false);

			// Kopdes: centang Is Kopdes, Open Hour = 8, Close Hour = 15, isi Daily Quota pada contoh item (beras/telur/minyak) — di sini kita set default contoh; user bisa edit di Inspector.
			ShopCatalogDefinition kopdes = CreateOrUpdateCatalog(
				"Shop_Kopdes",
				"Kopdes",
				is24Hours: false,
				openHour: 8,
				closeHour: 15,
				isKopdes: true,
				requireKopdesCard: true);

			// Best-effort: assign common ingredients if they exist in project (Ing_Beras, Ing_Telur). Minyak may not exist; leave empty for user to fill.
			TryAssignKopdesSampleItems(kopdes);
		}

		private static ShopCatalogDefinition CreateOrUpdateCatalog(
			string assetFileName,
			string shopName,
			bool is24Hours,
			int openHour,
			int closeHour,
			bool isKopdes,
			bool requireKopdesCard)
		{
			string path = $"{ShopsFolder}/{assetFileName}.asset";
			ShopCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(path);
			if (catalog == null)
			{
				catalog = ScriptableObject.CreateInstance<ShopCatalogDefinition>();
				AssetDatabase.CreateAsset(catalog, path);
			}

			SerializedObject so = new SerializedObject(catalog);
			so.FindProperty("shopName").stringValue = shopName;
			so.FindProperty("is24Hours").boolValue = is24Hours;
			so.FindProperty("openHour").intValue = Mathf.Clamp(openHour, 0, 23);
			so.FindProperty("closeHour").intValue = Mathf.Clamp(closeHour, 1, 24);
			so.FindProperty("isKopdes").boolValue = isKopdes;
			so.FindProperty("requireKopdesCard").boolValue = requireKopdesCard;
			so.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(catalog);
			return catalog;
		}

		private static void TryAssignKopdesSampleItems(ShopCatalogDefinition kopdes)
		{
			if (kopdes == null) return;
			// Try find ingredients by common names in Assets/Data/Prototype
			IngredientDefinition beras = AssetDatabase.LoadAssetAtPath<IngredientDefinition>("Assets/Data/Prototype/Ing_Beras.asset");
			IngredientDefinition telur = AssetDatabase.LoadAssetAtPath<IngredientDefinition>("Assets/Data/Prototype/Ing_Telur.asset");
			// Minyak not present by default; user adds manually if exists.

			var items = new System.Collections.Generic.List<ShopItemEntry>();
			if (beras != null)
			{
				items.Add(new ShopItemEntry { ingredient = beras, price = 12000, dailyQuota = 5 });
			}
			if (telur != null)
			{
				items.Add(new ShopItemEntry { ingredient = telur, price = 3000, dailyQuota = 5 });
			}
			// Placeholder note: add minyak manually in Inspector if asset exists.

			SerializedObject so = new SerializedObject(kopdes);
			SerializedProperty arr = so.FindProperty("items");
			arr.arraySize = items.Count;
			for (int i = 0; i < items.Count; i++)
			{
				SerializedProperty el = arr.GetArrayElementAtIndex(i);
				el.FindPropertyRelative("ingredient").objectReferenceValue = items[i].ingredient;
				el.FindPropertyRelative("price").intValue = items[i].price;
				el.FindPropertyRelative("dailyQuota").intValue = items[i].dailyQuota;
			}
			so.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(kopdes);
			if (beras == null || telur == null)
			{
				Debug.LogWarning("[TownAndShopSetup] Kopdes: beberapa ingredient contoh (Ing_Beras/Ing_Telur) tidak ditemukan otomatis. Silakan isi items Kopdes di Inspector (termasuk minyak jika ada) dan set Daily Quota.");
			}
		}

		private static void EnsureScenesInBuildSettings()
		{
			// Build order: Kios, TownStreetScene, WarungKelontongScene, Sayur24JamScene, MinimarketScene, KopdesScene (plus Kota optional kept)
			var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();

			// Keep existing Kios and Kota if present
			AddSceneIfExists(scenes, "Assets/Scenes/Kios.unity");
			AddSceneIfExists(scenes, "Assets/Scenes/Kota.unity");

			// Add required new scenes (even if files don't exist yet, Unity will warn; but better add paths)
			AddScenePath(scenes, "Assets/Scenes/TownStreetScene.unity");
			AddScenePath(scenes, "Assets/Scenes/WarungKelontongScene.unity");
			AddScenePath(scenes, "Assets/Scenes/Sayur24JamScene.unity");
			AddScenePath(scenes, "Assets/Scenes/MinimarketScene.unity");
			AddScenePath(scenes, "Assets/Scenes/KopdesScene.unity");

			EditorBuildSettings.scenes = scenes.ToArray();
			Debug.Log("[TownAndShopSetup] Build Settings scenes diperbarui.");
		}

		private static void AddSceneIfExists(System.Collections.Generic.List<EditorBuildSettingsScene> list, string path)
		{
			if (File.Exists(path))
			{
				list.Add(new EditorBuildSettingsScene(path, true));
			}
			else
			{
				// still add so user knows, but disabled? better add enabled false? Or skip. We'll add enabled.
				list.Add(new EditorBuildSettingsScene(path, true));
			}
		}

		private static void AddScenePath(System.Collections.Generic.List<EditorBuildSettingsScene> list, string path)
		{
			// avoid duplicates
			for (int i = 0; i < list.Count; i++)
			{
				if (string.Equals(list[i].path, path, System.StringComparison.OrdinalIgnoreCase))
				{
					return;
				}
			}
			list.Add(new EditorBuildSettingsScene(path, true));
		}
	}
}
#endif