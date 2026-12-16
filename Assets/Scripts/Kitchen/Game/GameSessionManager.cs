using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Persistent session manager (DontDestroyOnLoad) yang menjaga seluruh data pemain
	/// tetap utuh saat berpindah scene (Kios <-> Kota <-> Warung/Minimarket/Kopdes),
	/// sekaligus menangani auto-save dan tas belanja.
	/// </summary>
	public class GameSessionManager : MonoBehaviour
	{
		public static GameSessionManager Instance { get; private set; }

		[Header("Persistence")]
		[Header("Clock (Default 1 detik nyata = 1 menit game)")]
		[SerializeField, Min(0.01f)] private float realSecondsPerGameMinute = 1f;
		[SerializeField, Range(1, 30)] private int autoEndHour = 24;
		[Header("Player Persisten")]
		[Tooltip("Drag Prefab Player tunggal ke sini. Jika suatu scene tidak punya Player, otomatis di-spawn.")]
		[SerializeField] private GameObject playerPrefab;

		
		[SerializeField] private bool autoLoadSaveOnStart = true;
		[SerializeField] private bool autoSaveOnSceneTransition = true;
		[SerializeField] private bool autoSaveOnDayEnd = true;

		public GameSaveData CurrentData { get; private set; } = new GameSaveData();
		public bool HasActiveSession { get; private set; }
		public bool IsTransitioning { get; private set; }
		public string PendingSpawnPointId { get; private set; } = string.Empty;

		public event Action OnSessionDataChanged;
		public event Action<float> OnEnergyChanged;

		private GameDayManager _hookedDayManager;
		private readonly Dictionary<string, float> _cachedIngredientAvgStars =
			new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

		public int Money => CurrentData.money;
		public int DayNumber => CurrentData.dayNumber;
		public int ShoppingBagCapacity => Mathf.Max(1, CurrentData.shoppingBagCapacity);
		public float RealSecondsPerGameMinute => Mathf.Max(0.01f, realSecondsPerGameMinute);
		public float PlayerEnergy => Mathf.Clamp(CurrentData.playerEnergy, 0f, 100f);
		public float PlayerEnergy01 => PlayerEnergy / 100f;

		public void SetPlayerEnergy(float value)
		{
			float clamped = Mathf.Clamp(value, 0f, 100f);
			if (Mathf.Approximately(CurrentData.playerEnergy, clamped))
			{
				return;
			}
			CurrentData.playerEnergy = clamped;
			OnEnergyChanged?.Invoke(PlayerEnergy01);
		}

		public void ConsumePlayerEnergy(float amount)
		{
			if (amount <= 0f) return;
			SetPlayerEnergy(CurrentData.playerEnergy - amount);
		}

		public void AddPlayerEnergy(float amount)
		{
			if (amount <= 0f) return;
			SetPlayerEnergy(CurrentData.playerEnergy + amount);
		}

		public int TotalShoppingBagItems
		{
			get
			{
				int total = 0;
				for (int i = 0; i < CurrentData.shoppingBag.Count; i++)
				{
					total += Mathf.Max(0, CurrentData.shoppingBag[i].quantity);
				}

				return total;
			}
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			DontDestroyOnLoad(gameObject);

			if (autoLoadSaveOnStart && SaveLoadManager.TryLoad(out GameSaveData loaded))
			{
				CurrentData = loaded;
				HasActiveSession = true;
				Debug.Log($"[GameSessionManager] Save dimuat: Hari {CurrentData.dayNumber}, Uang Rp{CurrentData.money:N0}");
			}

			SceneManager.sceneLoaded += OnSceneLoaded;
		}
		private void Update()
		{
			if (!HasActiveSession)
			{
				return;
			}

			// Jika di Kios (ada GameDayManager aktif), jam dijalankan oleh GameDayManager
			if (_hookedDayManager != null)
			{
				if (_hookedDayManager.State == GameDayState.Running)
				{
					CurrentData.currentTimeMinutes = _hookedDayManager.CurrentTimeMinutes;
				}
				return;
			}

			// Di luar Kios (Kota/Toko): jalankan jam 24 jam penuh dengan kecepatan yang sama persis
			CurrentData.currentTimeMinutes += Time.deltaTime / RealSecondsPerGameMinute;
			if (CurrentData.currentTimeMinutes >= 1440f)
			{
				while (CurrentData.currentTimeMinutes >= 1440f)
				{
					CurrentData.currentTimeMinutes -= 1440f;
					CurrentData.dayNumber = Mathf.Max(1, CurrentData.dayNumber + 1);
				}

				SaveNow();
				Debug.Log($"[GameSessionManager] Hari {CurrentData.dayNumber} • Tersimpan");
				OnSessionDataChanged?.Invoke();
			}
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				SceneManager.sceneLoaded -= OnSceneLoaded;
				UnhookDayManager();
				Instance = null;
			}
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			// Penting untuk Android: simpan saat pemain minimize app
			if (pauseStatus && HasActiveSession)
			{
				SaveNow();
			}
		}

		private void OnApplicationQuit()
		{
			if (HasActiveSession)
			{
				SaveNow();
			}
		}

		public PlayerVitals GetCanonicalPlayerVitals()
		{
			if (PersistentPlayer.Instance != null)
			{
				PlayerVitals persistentVitals = PersistentPlayer.Instance.GetComponent<PlayerVitals>();
				if (persistentVitals != null)
				{
					return persistentVitals;
				}
			}

			return FindAnyObjectByType<PlayerVitals>();
		}

		private static void SetPlayerMovementLocked(bool locked)
		{
			IsometricCharacterController ctrl = PersistentPlayer.Instance != null
				? PersistentPlayer.Instance.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();
			if (ctrl != null)
			{
				ctrl.enabled = !locked;
			}
		}

		/// <summary>
		/// Pindah ke scene lain sambil mengamankan seluruh data, menampilkan animasi transisi halus,
		/// dan menentukan titik spawn tujuan.
		/// </summary>
		public void TransitionToScene(string targetSceneName, string spawnPointId = "")
		{
			if (IsTransitioning)
			{
				return;
			}

			if (string.IsNullOrWhiteSpace(targetSceneName))
			{
				Debug.LogWarning("[GameSessionManager] Nama scene tujuan kosong.");
				return;
			}

			IsTransitioning = true;
			PendingSpawnPointId = spawnPointId ?? string.Empty;
			SetPlayerMovementLocked(true);

			SceneTransitionOverlay.GetOrCreate().TransitionTo(
				targetSceneName,
				null,
				() =>
				{
					CaptureFromActiveScene();
					if (autoSaveOnSceneTransition)
					{
						SaveLoadManager.Save(CurrentData);
					}
				},
				() =>
				{
					IsTransitioning = false;
					SetPlayerMovementLocked(false);
				});
		}

		[ContextMenu("Simpan Sekarang")]
		public void SaveNow()
		{
			CaptureFromActiveScene();
			SaveLoadManager.Save(CurrentData);
		}

		[ContextMenu("Hapus Save Data")]
		public void ResetSaveAndStartFresh()
		{
			SaveLoadManager.DeleteSave();
			CurrentData = new GameSaveData();
			HasActiveSession = false;
			PendingSpawnPointId = string.Empty;
			OnEnergyChanged?.Invoke(PlayerEnergy01);
			OnSessionDataChanged?.Invoke();
		}

		/// <summary>
		/// Mengambil snapshot terbaru dari semua manager yang ada di scene aktif saat ini.
		/// Aman dipanggil dari scene Kota/Toko yang tidak memiliki CustomerQueueManager/StockManager.
		/// </summary>
		public void CaptureFromActiveScene()
		{
			CustomerQueueManager queueManager = FindAnyObjectByType<CustomerQueueManager>();
			if (queueManager != null)
			{
				CurrentData.money = queueManager.Money;
			}

			GameDayManager dayManager = FindAnyObjectByType<GameDayManager>();
			if (dayManager != null)
			{
				CurrentData.dayNumber = dayManager.DayNumber;
				CurrentData.currentTimeMinutes = dayManager.CurrentTimeMinutes;
				CurrentData.isStoreOpen = dayManager.IsStoreOpen;
			}

			StoreRatingManager ratingManager = FindAnyObjectByType<StoreRatingManager>();
			if (ratingManager != null)
			{
				CurrentData.rating = ratingManager.Rating;
			}

			MenuProgressionManager menuProgression = FindAnyObjectByType<MenuProgressionManager>();
			if (menuProgression != null)
			{
				CurrentData.stoveLevel = menuProgression.StoveLevel;
				CurrentData.disabledRecipeIds ??= new List<string>();
				CurrentData.disabledRecipeIds.Clear();
				if (menuProgression.AllRecipes != null)
				{
					for (int i = 0; i < menuProgression.AllRecipes.Length; i++)
					{
						RecipeDefinition r = menuProgression.AllRecipes[i];
						if (r != null && !string.IsNullOrEmpty(r.RecipeId) && !menuProgression.IsSellingEnabled(r))
						{
							CurrentData.disabledRecipeIds.Add(r.RecipeId);
						}
					}
				}
			}

			RiceCookerStation riceCooker = FindAnyObjectByType<RiceCookerStation>();
			if (riceCooker != null)
			{
				CurrentData.riceCookerLevel = riceCooker.CookerLevel;
			}

			CookingQualitySystem qualitySystem = CookingQualitySystem.Instance ?? FindAnyObjectByType<CookingQualitySystem>();
			if (qualitySystem != null)
			{
				CurrentData.cookingSkillLevel = qualitySystem.SkillLevel;
				CurrentData.cookingSkillExp = qualitySystem.CurrentExp;
				CurrentData.menuPrices ??= new List<MenuPriceSaveData>();
				Dictionary<string, int> qSnapshot = qualitySystem.GetCustomMenuPricesSnapshot();
				foreach (KeyValuePair<string, int> kv in qSnapshot)
				{
					UpsertMenuPrice(kv.Key, kv.Value);
				}
			}

			KitchenGridManager gridManager = FindAnyObjectByType<KitchenGridManager>();
			if (gridManager != null)
			{
				CurrentData.equipmentLayouts ??= new List<EquipmentLayoutData>();
				CurrentData.equipmentLayouts.Clear();
				PlaceableEquipment[] allEquipment = FindObjectsByType<PlaceableEquipment>(FindObjectsSortMode.None);
				for (int i = 0; i < allEquipment.Length; i++)
				{
					PlaceableEquipment eq = allEquipment[i];
					if (eq == null || !eq.isActiveAndEnabled) continue;
					CurrentData.equipmentLayouts.Add(new EquipmentLayoutData(
						eq.EquipmentSaveId, eq.GridOrigin.x, eq.GridOrigin.y, eq.RotationSteps));
				}
			}

			KitchenStockManager stockManager = FindAnyObjectByType<KitchenStockManager>();
			if (stockManager != null)
			{
				CurrentData.chillerLevel = stockManager.GetLevel("chiller");
				CurrentData.pantryLevel = stockManager.GetLevel("pantry");
				CopyStockMapToList(stockManager.GetRawStockMap("chiller"), CurrentData.chillerStock);
				CopyStockMapToList(stockManager.GetRawStockMap("pantry"), CurrentData.pantryStock);
				CacheStockAverageStars(stockManager);
			}

			if (!HasActiveSession)
			{
				PlayerVitals vitals = GetCanonicalPlayerVitals();
				if (vitals != null)
				{
					CurrentData.playerEnergy = Mathf.Clamp(vitals.Energy, 0f, 100f);
				}
			}

			HasActiveSession = true;
			OnEnergyChanged?.Invoke(PlayerEnergy01);
			OnSessionDataChanged?.Invoke();
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			StartCoroutine(ApplySessionAfterSceneStart());
		}

		private IEnumerator ApplySessionAfterSceneStart()
		{
			// Tunggu 1 frame agar Awake() dan Start() seluruh manager di scene selesai dulu
			yield return null;

			HookDayManager();

			if (!HasActiveSession)
			{
				// Boot pertama tanpa save file: ambil nilai awal dari scene
				CaptureFromActiveScene();
			}
			else
			{
				ApplyToActiveScene();
			}

			TeleportPlayerToPendingSpawn();
			OnSessionDataChanged?.Invoke();
		}

		private void ApplyToActiveScene()
		{
			CustomerQueueManager queueManager = FindAnyObjectByType<CustomerQueueManager>();
			if (queueManager != null)
			{
				queueManager.SetMoney(CurrentData.money);
			}

			StoreRatingManager ratingManager = FindAnyObjectByType<StoreRatingManager>();
			if (ratingManager != null)
			{
				ratingManager.SetRating(CurrentData.rating);
			}

			CookingQualitySystem qualitySystem = CookingQualitySystem.Instance ?? FindAnyObjectByType<CookingQualitySystem>();
			if (qualitySystem != null)
			{
				qualitySystem.SetSkillProgress(CurrentData.cookingSkillLevel, CurrentData.cookingSkillExp);
				if (CurrentData.menuPrices != null)
				{
					for (int i = 0; i < CurrentData.menuPrices.Count; i++)
					{
						MenuPriceSaveData p = CurrentData.menuPrices[i];
						if (p != null && !string.IsNullOrEmpty(p.recipeId) && p.price > 0)
						{
							qualitySystem.SyncMenuPriceFromSession(p.recipeId, p.price);
						}
					}
				}
			}

			MenuProgressionManager menuProgression = FindAnyObjectByType<MenuProgressionManager>();
			if (menuProgression != null)
			{
				menuProgression.SetStoveLevel(CurrentData.stoveLevel);
				if (menuProgression.AllRecipes != null)
				{
					HashSet<string> disabledSet = CurrentData.disabledRecipeIds != null
						? new HashSet<string>(CurrentData.disabledRecipeIds, StringComparer.OrdinalIgnoreCase)
						: new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					for (int i = 0; i < menuProgression.AllRecipes.Length; i++)
					{
						RecipeDefinition r = menuProgression.AllRecipes[i];
						if (r != null && !string.IsNullOrEmpty(r.RecipeId))
						{
							menuProgression.TrySetSellingEnabled(r, !disabledSet.Contains(r.RecipeId), out _);
						}
					}
				}
			}

			RiceCookerStation riceCooker = FindAnyObjectByType<RiceCookerStation>();
			if (riceCooker != null)
			{
				riceCooker.SetCookerLevel(CurrentData.riceCookerLevel);
			}

			KitchenStockManager stockManager = FindAnyObjectByType<KitchenStockManager>();
			if (stockManager != null)
			{
				stockManager.ApplySnapshot(
					ListToStockMap(CurrentData.chillerStock),
					ListToStockMap(CurrentData.pantryStock),
					CurrentData.chillerLevel,
					CurrentData.pantryLevel);
			}

			KitchenGridManager gridManager = FindAnyObjectByType<KitchenGridManager>();
			if (gridManager != null)
			{
				gridManager.RestoreEquipmentLayouts(CurrentData.equipmentLayouts);
			}

			GameDayManager dayManager = FindAnyObjectByType<GameDayManager>();
			if (dayManager != null)
			{
				// Jangan buka toko otomatis saat baru pulang dari kota
				dayManager.RestoreDayState(CurrentData.dayNumber, CurrentData.currentTimeMinutes, false);
			}

			PlayerVitals vitals = GetCanonicalPlayerVitals();
			if (vitals != null)
			{
				vitals.SyncMovementPenaltyFromSession();
			}
			OnEnergyChanged?.Invoke(PlayerEnergy01);

			PlayerVitalsUI vitalsUi = FindAnyObjectByType<PlayerVitalsUI>(FindObjectsInactive.Include);
			if (vitalsUi != null)
			{
				vitalsUi.RebindVitals(vitals);
			}

			TownHudBootstrap townHud = FindAnyObjectByType<TownHudBootstrap>(FindObjectsInactive.Include);
			if (townHud != null)
			{
				townHud.RebindVitals(vitals);
			}
		}

		private void TeleportPlayerToPendingSpawn()
		{
			if (PersistentPlayer.Instance == null && FindAnyObjectByType<IsometricCharacterController>() == null && playerPrefab != null)
			{
				Instantiate(playerPrefab);
			}

			Transform targetSpawn = FindSpawnTransform(PendingSpawnPointId);
			IsometricCharacterController player = PersistentPlayer.Instance != null
				? PersistentPlayer.Instance.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();

			if (targetSpawn != null && player != null)
			{
				CharacterController cc = player.GetComponent<CharacterController>();
				if (cc != null) cc.enabled = false;

				player.transform.position = targetSpawn.position;
				player.transform.rotation = targetSpawn.rotation;
				Physics.SyncTransforms(); // Wajib di Unity 6 agar CharacterController langsung ikut pindah

				if (cc != null) cc.enabled = true;

				IsometricCameraFollow camFollow = FindAnyObjectByType<IsometricCameraFollow>();
				if (camFollow != null)
				{
					camFollow.TryAutoSetTarget(player.transform);
				}

				Debug.Log($"[GameSessionManager] Player teleport ke '{targetSpawn.name}' {targetSpawn.position} (ID: '{PendingSpawnPointId}')");
			}
			else if (!string.IsNullOrEmpty(PendingSpawnPointId))
			{
				Debug.LogWarning($"[GameSessionManager] Titik spawn '{PendingSpawnPointId}' tidak ditemukan di scene '{SceneManager.GetActiveScene().name}'.");
			}

			PendingSpawnPointId = string.Empty;
		}

		private static Transform FindSpawnTransform(string spawnId)
		{
			string cleanId = string.IsNullOrWhiteSpace(spawnId) ? string.Empty : spawnId.Trim();

			// 1) Cari komponen SceneSpawnPoint yang SpawnId-nya cocok
			SceneSpawnPoint[] points = FindObjectsByType<SceneSpawnPoint>(FindObjectsSortMode.None);
			SceneSpawnPoint fallbackDefault = null;

			for (int i = 0; i < points.Length; i++)
			{
				if (points[i] == null) continue;
				if (!string.IsNullOrEmpty(cleanId) &&
					string.Equals(points[i].SpawnId?.Trim(), cleanId, StringComparison.OrdinalIgnoreCase))
				{
					return points[i].transform;
				}
				if (points[i].IsDefaultSpawn && fallbackDefault == null)
				{
					fallbackDefault = points[i];
				}
			}

			// 2) Cari berdasarkan nama GameObject (termasuk kompatibilitas nama lama "Spawn_Spawn_...")
			if (!string.IsNullOrEmpty(cleanId))
			{
				GameObject byName = GameObject.Find($"Spawn_{cleanId}")
					?? GameObject.Find(cleanId)
					?? GameObject.Find($"Spawn_Spawn_{cleanId}");
				if (byName != null) return byName.transform;
			}

			// 3) Fallback ke default spawn, atau jika di ruangan hanya ada 1 SceneSpawnPoint pakai titik itu
			if (fallbackDefault != null) return fallbackDefault.transform;
			if (points.Length == 1 && points[0] != null) return points[0].transform;

			return null;
		}
		private void HookDayManager()
		{
			UnhookDayManager();
			_hookedDayManager = FindAnyObjectByType<GameDayManager>();
			if (_hookedDayManager != null)
			{
				realSecondsPerGameMinute = _hookedDayManager.RealSecondsPerGameMinute;
				_hookedDayManager.OnStateChanged += HandleDayStateChanged;
			}
		}

		private void UnhookDayManager()
		{
			if (_hookedDayManager != null)
			{
				_hookedDayManager.OnStateChanged -= HandleDayStateChanged;
				_hookedDayManager = null;
			}
		}

		private void HandleDayStateChanged()
		{
			if (autoSaveOnDayEnd && _hookedDayManager != null && _hookedDayManager.State == GameDayState.Summary)
			{
				SaveNow();
			}
		}

		// =====================================================================
		// Helper Harga Menu & Rata-rata Grade Stok (Lintas Scene Kios <-> Kota)
		// =====================================================================

		public bool TryGetMenuPrice(string recipeId, out int price)
		{
			price = 0;
			if (string.IsNullOrEmpty(recipeId) || CurrentData?.menuPrices == null) return false;
			for (int i = 0; i < CurrentData.menuPrices.Count; i++)
			{
				MenuPriceSaveData p = CurrentData.menuPrices[i];
				if (p != null && string.Equals(p.recipeId, recipeId, StringComparison.OrdinalIgnoreCase) && p.price > 0)
				{
					price = p.price;
					return true;
				}
			}
			return false;
		}

		public int GetMenuPrice(string recipeId, int defaultPrice)
		{
			return TryGetMenuPrice(recipeId, out int custom) ? custom : defaultPrice;
		}

		public void SetMenuPrice(string recipeId, int newPrice, bool saveAndNotify = true)
		{
			if (string.IsNullOrEmpty(recipeId)) return;
			int clamped = Mathf.Max(500, newPrice);
			UpsertMenuPrice(recipeId, clamped);

			CookingQualitySystem qualitySystem = CookingQualitySystem.Instance ?? FindAnyObjectByType<CookingQualitySystem>();
			if (qualitySystem != null)
			{
				qualitySystem.SyncMenuPriceFromSession(recipeId, clamped);
			}

			if (saveAndNotify)
			{
				SaveNow();
				OnSessionDataChanged?.Invoke();
			}
		}

		public bool TryGetIngredientAverageStar(string ingredientId, out float avgStar)
		{
			if (!string.IsNullOrEmpty(ingredientId) && _cachedIngredientAvgStars.TryGetValue(ingredientId, out avgStar))
			{
				return true;
			}
			avgStar = 1f;
			return false;
		}

		public void AdvanceTimeMinutes(float deltaMinutes)
		{
			if (deltaMinutes <= 0f) return;
			if (_hookedDayManager != null)
			{
				_hookedDayManager.AdvanceTimeMinutes(deltaMinutes);
				return;
			}

			CurrentData.currentTimeMinutes += deltaMinutes;
			if (CurrentData.currentTimeMinutes >= 1440f)
			{
				while (CurrentData.currentTimeMinutes >= 1440f)
				{
					CurrentData.currentTimeMinutes -= 1440f;
					CurrentData.dayNumber = Mathf.Max(1, CurrentData.dayNumber + 1);
				}

				SaveNow();
				Debug.Log($"[GameSessionManager] Hari {CurrentData.dayNumber} • Tersimpan");
			}
			OnSessionDataChanged?.Invoke();
		}

		public void SetClockMinutes(float targetMinutes)
		{
			if (_hookedDayManager != null)
			{
				_hookedDayManager.SetClockMinutes(targetMinutes);
				return;
			}

			CurrentData.currentTimeMinutes = Mathf.Clamp(targetMinutes, 0f, 1439.9f);
			OnSessionDataChanged?.Invoke();
		}

		private void UpsertMenuPrice(string recipeId, int price)
		{
			if (string.IsNullOrEmpty(recipeId)) return;
			CurrentData.menuPrices ??= new List<MenuPriceSaveData>();
			int clamped = Mathf.Max(500, price);
			for (int i = 0; i < CurrentData.menuPrices.Count; i++)
			{
				MenuPriceSaveData p = CurrentData.menuPrices[i];
				if (p != null && string.Equals(p.recipeId, recipeId, StringComparison.OrdinalIgnoreCase))
				{
					p.price = clamped;
					return;
				}
			}
			CurrentData.menuPrices.Add(new MenuPriceSaveData(recipeId, clamped));
		}

		private void CacheStockAverageStars(KitchenStockManager stockManager)
		{
			_cachedIngredientAvgStars.Clear();
			if (stockManager == null) return;
			CacheContainerStars(stockManager, "chiller");
			CacheContainerStars(stockManager, "pantry");
		}

		private void CacheContainerStars(KitchenStockManager stockManager, string containerId)
		{
			var map = stockManager.GetRawStockMap(containerId);
			if (map == null) return;
			foreach (KeyValuePair<string, int> kv in map)
			{
				if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0) continue;
				stockManager.GetStarCounts(containerId, kv.Key, kv.Value, out int g1, out int g2, out int g3);
				int total = g1 + g2 + g3;
				if (total > 0)
				{
					_cachedIngredientAvgStars[kv.Key] = (g1 * 1f + g2 * 2f + g3 * 3f) / total;
				}
			}
		}

		// =====================================================================
		// Helper Ekonomi, Tas Belanja, & Kuota Kopdes (siap dipakai di Scene Kota/Toko)
		// =====================================================================

		public bool TrySpendMoney(int amount)
		{
			if (amount < 0) return false;

			CustomerQueueManager queueManager = FindAnyObjectByType<CustomerQueueManager>();
			if (queueManager != null)
			{
				if (!queueManager.TrySpendMoney(amount)) return false;
				CurrentData.money = queueManager.Money;
				OnSessionDataChanged?.Invoke();
				return true;
			}

			if (CurrentData.money < amount) return false;
			CurrentData.money -= amount;
			OnSessionDataChanged?.Invoke();
			return true;
		}

		public bool TryAddToShoppingBag(string ingredientId, int amount = 1)
		{
			if (string.IsNullOrEmpty(ingredientId) || amount <= 0) return false;
			if (TotalShoppingBagItems + amount > ShoppingBagCapacity) return false;

			for (int i = 0; i < CurrentData.shoppingBag.Count; i++)
			{
				if (CurrentData.shoppingBag[i].ingredientId == ingredientId)
				{
					CurrentData.shoppingBag[i].quantity += amount;
					OnSessionDataChanged?.Invoke();
					return true;
				}
			}

			CurrentData.shoppingBag.Add(new StockItemData(ingredientId, amount));
			OnSessionDataChanged?.Invoke();
			return true;
		}

		public bool TryTakeFromShoppingBag(string ingredientId, int amount = 1)
		{
			if (string.IsNullOrEmpty(ingredientId) || amount <= 0) return false;

			for (int i = 0; i < CurrentData.shoppingBag.Count; i++)
			{
				if (CurrentData.shoppingBag[i].ingredientId == ingredientId)
				{
					if (CurrentData.shoppingBag[i].quantity < amount) return false;
					CurrentData.shoppingBag[i].quantity -= amount;
					if (CurrentData.shoppingBag[i].quantity <= 0)
					{
						CurrentData.shoppingBag.RemoveAt(i);
					}
					OnSessionDataChanged?.Invoke();
					return true;
				}
			}

			return false;
		}

		public int GetKopdesUsedToday(string ingredientId)
		{
			for (int i = 0; i < CurrentData.kopdesDailyUsed.Count; i++)
			{
				KopdesQuotaData q = CurrentData.kopdesDailyUsed[i];
				if (q.ingredientId == ingredientId && q.dayNumber == CurrentData.dayNumber)
				{
					return q.usedAmount;
				}
			}

			return 0;
		}

		public void RecordKopdesPurchase(string ingredientId, int amount)
		{
			if (string.IsNullOrEmpty(ingredientId) || amount <= 0) return;

			for (int i = 0; i < CurrentData.kopdesDailyUsed.Count; i++)
			{
				KopdesQuotaData q = CurrentData.kopdesDailyUsed[i];
				if (q.ingredientId == ingredientId)
				{
					if (q.dayNumber != CurrentData.dayNumber)
					{
						q.dayNumber = CurrentData.dayNumber;
						q.usedAmount = amount;
					}
					else
					{
						q.usedAmount += amount;
					}

					OnSessionDataChanged?.Invoke();
					return;
				}
			}

			CurrentData.kopdesDailyUsed.Add(new KopdesQuotaData(ingredientId, amount, CurrentData.dayNumber));
			OnSessionDataChanged?.Invoke();
		}

		private static void CopyStockMapToList(IReadOnlyDictionary<string, int> map, List<StockItemData> target)
		{
			target.Clear();
			if (map == null) return;
			foreach (KeyValuePair<string, int> kv in map)
			{
				if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
				{
					target.Add(new StockItemData(kv.Key, kv.Value));
				}
			}
		}

		private static Dictionary<string, int> ListToStockMap(List<StockItemData> list)
		{
			Dictionary<string, int> map = new Dictionary<string, int>();
			if (list == null) return map;
			for (int i = 0; i < list.Count; i++)
			{
				StockItemData item = list[i];
				if (item != null && !string.IsNullOrEmpty(item.ingredientId) && item.quantity > 0)
				{
					map[item.ingredientId] = item.quantity;
				}
			}

			return map;
		}
	}
}