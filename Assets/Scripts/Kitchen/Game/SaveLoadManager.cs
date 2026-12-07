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
	public class GameSaveData
	{
		public int version = 1;

		[Header("Core Progress")]
		public int money;
		public int dayNumber = 1;
		public float currentTimeMinutes = 360f; // 06:00
		public bool isStoreOpen;
		public float rating = 0.5f;

		[Header("Upgrades")]
		public int stoveLevel = 1;
		public int chillerLevel = 1;
		public int pantryLevel = 1;

		[Header("Player Vitals")]
		public float playerEnergy = 100f;
		public float playerSatiety = 100f;

		[Header("Storage Stocks")]
		public List<StockItemData> chillerStock = new List<StockItemData>();
		public List<StockItemData> pantryStock = new List<StockItemData>();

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

				// Pastikan list tidak null jika save lama
				data.chillerStock ??= new List<StockItemData>();
				data.pantryStock ??= new List<StockItemData>();
				data.shoppingBag ??= new List<StockItemData>();
				data.kopdesDailyUsed ??= new List<KopdesQuotaData>();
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