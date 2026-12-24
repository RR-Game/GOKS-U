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
	public class OjolMenuSettingData
	{
		public string recipeId;
		public bool enabled = true;
		public int price;

		public OjolMenuSettingData() { }

		public OjolMenuSettingData(string id, bool isEnabled, int ojolPrice)
		{
			recipeId = id;
			enabled = isEnabled;
			price = ojolPrice;
		}
	}

	[Serializable]
	public class GameSaveData
	{
		public const int DefaultInitialDebt = 2000000;
		public const int DefaultStartingCash = 100000;
		public const int DefaultWeeklyRent = 750000;
		public const int DefaultOjolCounterCost = 150000;

		public int version = 6;

		[Header("Core Progress")]
		public int money;
		public int dayNumber = 1;
		public float currentTimeMinutes = 0f; // 00:00
		public bool isStoreOpen;
		public float rating = 0.5f;

		[Header("Daily Report Tracking")]
		public int dailyPortionsSold;
		public int dailyRevenue;
		public int dailyEstimatedHpp;
		public int dailyCustomersSatisfied;
		public int dailyCustomersLost;
		public float dailyRatingStart = 0.5f;
		public bool dailyStatsInitialized;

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

		[Header("Prolog & Keuangan Awal")]
		public int prologStep = 0; // Disinkronkan dengan activeStepIndex agar save lama tetap kompatibel
		public string activeChapterId = "Chapter0_Prolog";
		public int activeStepIndex = 0;
		public int activeStepProgress = 0;
		public List<string> completedChapterIds = new List<string>();
		public int debtRemaining = DefaultInitialDebt;
		public int debtTotal = DefaultInitialDebt;
		public int nextRentDueDay = 7;
		public int weeklyRentAmount = DefaultWeeklyRent;
		public bool prologInitialized;

		[Header("Merchant Ojol")]
		public bool isOjolUnlocked;
		public bool hasOjolCounter;
		public bool ojolIntroPlayed;
		public List<OjolMenuSettingData> ojolMenuSettings = new List<OjolMenuSettingData>();

		[Header("Last Scene & Player Transform")]
		public string lastSceneName = string.Empty;
		public bool hasSavedPlayerPosition;
		public Vector3 lastPlayerPosition;
		public float lastPlayerRotationY;
	}

	/// <summary>
	/// Menyimpan dan memuat GameSaveData ke format JSON di Application.persistentDataPath
	/// dengan atomic write (.tmp -> .bak -> target) agar aman dari korupsi saat crash.
	/// </summary>
	public static class SaveLoadManager
	{
		private const string SaveFileName = "warung_save.json";

		public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
		private static string TempFilePath => SaveFilePath + ".tmp";
		private static string BackupFilePath => SaveFilePath + ".bak";

		public static bool HasSaveFile()
		{
			return File.Exists(SaveFilePath) || File.Exists(BackupFilePath);
		}

		public static bool Save(GameSaveData data)
		{
			if (data == null)
			{
				return false;
			}

			try
			{
				string dir = Path.GetDirectoryName(SaveFilePath);
				if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir);
				}

				string json = JsonUtility.ToJson(data, true);
				File.WriteAllText(TempFilePath, json);

				if (File.Exists(SaveFilePath))
				{
					File.Copy(SaveFilePath, BackupFilePath, true);
					File.Delete(SaveFilePath);
				}

				File.Move(TempFilePath, SaveFilePath);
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
			if (TryLoadFromPath(SaveFilePath, out data))
			{
				return true;
			}

			if (File.Exists(BackupFilePath) && TryLoadFromPath(BackupFilePath, out data))
			{
				Debug.LogWarning("[SaveLoadManager] Memulihkan save dari file cadangan (.bak).");
				return true;
			}

			data = null;
			return false;
		}

		private static bool TryLoadFromPath(string path, out GameSaveData data)
		{
			data = null;
			if (!File.Exists(path))
			{
				return false;
			}

			try
			{
				string json = File.ReadAllText(path);
				if (string.IsNullOrWhiteSpace(json))
				{
					return false;
				}

				data = JsonUtility.FromJson<GameSaveData>(json);
				if (data == null)
				{
					return false;
				}

				// Pastikan list & field baru aman jika memuat save lama (version 1/2)
				data.chillerStock ??= new List<StockItemData>();
				data.pantryStock ??= new List<StockItemData>();
				data.shoppingBag ??= new List<StockItemData>();
				data.kopdesDailyUsed ??= new List<KopdesQuotaData>();
				data.equipmentLayouts ??= new List<EquipmentLayoutData>();
				data.menuPrices ??= new List<MenuPriceSaveData>();
				data.disabledRecipeIds ??= new List<string>();
				data.ojolMenuSettings ??= new List<OjolMenuSettingData>();
				data.completedChapterIds ??= new List<string>();
				bool wasPreV6 = data.version < 6;
				if (data.version < 6)
				{
					data.version = 6;
				}
				data.stoveLevel = Mathf.Max(1, data.stoveLevel);
				data.riceCookerLevel = Mathf.Max(1, data.riceCookerLevel);
				data.chillerLevel = Mathf.Max(1, data.chillerLevel);
				data.pantryLevel = Mathf.Max(1, data.pantryLevel);
				data.cookingSkillLevel = Mathf.Clamp(data.cookingSkillLevel, 1, 10);
				data.cookingSkillExp = Mathf.Max(0, data.cookingSkillExp);
				data.dailyPortionsSold = Mathf.Max(0, data.dailyPortionsSold);
				data.dailyRevenue = Mathf.Max(0, data.dailyRevenue);
				data.dailyEstimatedHpp = Mathf.Max(0, data.dailyEstimatedHpp);
				data.dailyCustomersSatisfied = Mathf.Max(0, data.dailyCustomersSatisfied);
				data.dailyCustomersLost = Mathf.Max(0, data.dailyCustomersLost);
				if (!data.dailyStatsInitialized)
				{
					data.dailyRatingStart = data.rating;
					data.dailyStatsInitialized = true;
				}

				// Migrasi aman save lama (version < 6) agar tidak memaksa ulang prolog
				if (!data.prologInitialized)
				{
					bool isExistingProgress = wasPreV6 &&
						(data.dayNumber > 1 || data.dailyPortionsSold > 0 || data.cookingSkillLevel > 1 || data.stoveLevel > 1);
					if (isExistingProgress)
					{
						data.prologStep = 7;
						data.activeStepIndex = 7;
						if (!data.completedChapterIds.Contains("Chapter0_Prolog"))
						{
							data.completedChapterIds.Add("Chapter0_Prolog");
						}
					}
					else
					{
						data.activeStepIndex = Mathf.Max(0, data.prologStep);
					}
					if (string.IsNullOrEmpty(data.activeChapterId)) data.activeChapterId = "Chapter0_Prolog";
					if (data.debtTotal <= 0) data.debtTotal = GameSaveData.DefaultInitialDebt;
					data.debtRemaining = Mathf.Clamp(data.debtRemaining, 0, data.debtTotal);
					if (data.weeklyRentAmount <= 0 || (wasPreV6 && data.weeklyRentAmount == 150000))
					{
						data.weeklyRentAmount = GameSaveData.DefaultWeeklyRent;
					}
					if (data.nextRentDueDay <= 0)
					{
						data.nextRentDueDay = ((Mathf.Max(1, data.dayNumber) - 1) / 7 + 1) * 7;
					}
					data.prologInitialized = true;
				}
				else
				{
					if (string.IsNullOrEmpty(data.activeChapterId)) data.activeChapterId = "Chapter0_Prolog";
					if (wasPreV6 && data.prologStep >= 6 && data.activeStepIndex == 0)
					{
						data.prologStep = 7;
						data.activeStepIndex = 7;
						if (!data.completedChapterIds.Contains("Chapter0_Prolog"))
						{
							data.completedChapterIds.Add("Chapter0_Prolog");
						}
					}
					else if (wasPreV6 && data.activeStepIndex == 0 && data.prologStep > 0)
					{
						data.activeStepIndex = data.prologStep;
					}
					data.prologStep = Mathf.Max(0, data.activeStepIndex);
					if (data.debtTotal <= 0) data.debtTotal = GameSaveData.DefaultInitialDebt;
					data.debtRemaining = Mathf.Clamp(data.debtRemaining, 0, data.debtTotal);
					if (data.weeklyRentAmount <= 0 || (wasPreV6 && data.weeklyRentAmount == 150000))
					{
						data.weeklyRentAmount = GameSaveData.DefaultWeeklyRent;
					}
					if (data.nextRentDueDay <= 0)
					{
						data.nextRentDueDay = ((Mathf.Max(1, data.dayNumber) - 1) / 7 + 1) * 7;
					}
				}
				return true;
			}
			catch (Exception ex)
			{
				Debug.LogError($"[SaveLoadManager] Gagal memuat save '{path}': {ex.Message}");
				return false;
			}
		}

		public static void DeleteSave()
		{
			try
			{
				if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
				if (File.Exists(BackupFilePath)) File.Delete(BackupFilePath);
				if (File.Exists(TempFilePath)) File.Delete(TempFilePath);
				Debug.Log("[SaveLoadManager] File save dihapus.");
			}
			catch (Exception ex)
			{
				Debug.LogError($"[SaveLoadManager] Gagal menghapus save: {ex.Message}");
			}
		}
	}
}
