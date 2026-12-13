using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	[Serializable]
	public class StockItemData
	{
		public string ingredientId;
		public int quantity;

		public StockItemData() { }

		public StockItemData(string id, int qty)
		{
			ingredientId = id;
			quantity = qty;
		}
	}

	[Serializable]
	public class KopdesQuotaData
	{
		public string ingredientId;
		public int usedAmount;
		public int dayNumber;

		public KopdesQuotaData() { }

		public KopdesQuotaData(string id, int used, int day)
		{
			ingredientId = id;
			usedAmount = used;
			dayNumber = day;
		}
	}

	[Serializable]
	public class EquipmentLayoutData
	{
		public string equipmentId;
		public int gridOriginX;
		public int gridOriginY;
		public int rotationSteps;

		public EquipmentLayoutData() { }

		public EquipmentLayoutData(string id, int x, int y, int rot)
		{
			equipmentId = id;
			gridOriginX = x;
			gridOriginY = y;
			rotationSteps = rot;
		}
	}

	[Serializable]
	public class MenuPriceSaveData
	{
		public string recipeId;
		public int price;

		public MenuPriceSaveData() { }

		public MenuPriceSaveData(string id, int p)
		{
			recipeId = id;
			price = p;
		}
	}

	[Serializable]
	public class GameSaveData
	{
		public int version = 2;

		[Header("Core Progress")]
		public int money;
		public int dayNumber = 1;
		public float currentTimeMinutes = 360f; // 06:00
		public bool isStoreOpen;
		public float rating = 0.5f;

		[Header("Upgrades & Skill")]
		public int stoveLevel = 1;
		public int riceCookerLevel = 1;
		public int chillerLevel = 1;
		public int pantryLevel = 1;
		public int cookingSkillLevel = 1;
		public int cookingSkillExp = 0;

		[Header("Player Vitals")]
		public float playerEnergy = 100f;
		public float playerSatiety = 100f;

		[Header("Storage Stocks")]
		public List<StockItemData> chillerStock = new List<StockItemData>();
		public List<StockItemData> pantryStock = new List<StockItemData>();

		[Header("Kitchen Layout")]
		public List<EquipmentLayoutData> equipmentLayouts = new List<EquipmentLayoutData>();

		[Header("Menu & Prices")]
		public List<MenuPriceSaveData> menuPrices = new List<MenuPriceSaveData>();
		public List<string> disabledRecipeIds = new List<string>();

		[Header("Shopping & Kopdes")]
		public int shoppingBagCapacity = 10;
		public List<StockItemData> shoppingBag = new List<StockItemData>();
		public bool hasKopdesCard;
		public List<KopdesQuotaData> kopdesDailyUsed = new List<KopdesQuotaData>();
	}

	/// <summary>
	/// Menyimpan dan memuat GameSaveData ke format JSON di Application.persistentDataPath
	/// (aman untuk Editor maupun build Android).
	/// </summary>
	public static class SaveLoadManager
	{
		private const string SaveFileName = "warung_save.json";

		public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

		public static bool HasSaveFile()
		{
			return File.Exists(SaveFilePath);
		}

		public static bool Save(GameSaveData data)
		{
			if (data == null)
			{
				return false;
			}

			try
			{
				string json = JsonUtility.ToJson(data, true);
				File.WriteAllText(SaveFilePath, json);
				Debug.Log($"[SaveLoadManager] Tersimpan ke: {SaveFilePath}");
				return true;
			}
				catch (Exception ex)
				{
					Debug.LogError($"[SaveLoadManager] Gagal menyimpan save: {ex.Message}");
					return false;
				}
		}

		public static bool TryLoad(out GameSaveData data)
		{
			data = null;
			if (!HasSaveFile())
			{
				return false;
			}

			try
			{
				string json = File.ReadAllText(SaveFilePath);
				if (string.IsNullOrWhiteSpace(json))
				{
					return false;
				}

				data = JsonUtility.FromJson<GameSaveData>(json);
				if (data == null)
				{
					return false;
				}

				// Pastikan list & field baru aman jika memuat save lama (version 1)
				data.chillerStock ??= new List<StockItemData>();
				data.pantryStock ??= new List<StockItemData>();
				data.shoppingBag ??= new List<StockItemData>();
				data.kopdesDailyUsed ??= new List<KopdesQuotaData>();
				data.equipmentLayouts ??= new List<EquipmentLayoutData>();
				data.menuPrices ??= new List<MenuPriceSaveData>();
				data.disabledRecipeIds ??= new List<string>();
				data.stoveLevel = Mathf.Max(1, data.stoveLevel);
				data.riceCookerLevel = Mathf.Max(1, data.riceCookerLevel);
				data.chillerLevel = Mathf.Max(1, data.chillerLevel);
				data.pantryLevel = Mathf.Max(1, data.pantryLevel);
				data.cookingSkillLevel = Mathf.Clamp(data.cookingSkillLevel, 1, 10);
				data.cookingSkillExp = Mathf.Max(0, data.cookingSkillExp);
				return true;
			}
				catch (Exception ex)
				{
					Debug.LogError($"[SaveLoadManager] Gagal memuat save: {ex.Message}");
					return false;
				}
		}

		public static void DeleteSave()
		{
			try
			{
				if (File.Exists(SaveFilePath))
				{
					File.Delete(SaveFilePath);
					Debug.Log("[SaveLoadManager] File save dihapus.");
				}
			}
				catch (Exception ex)
				{
					Debug.LogError($"[SaveLoadManager] Gagal menghapus save: {ex.Message}");
				}
		}
	}
}