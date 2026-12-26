using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Kitchen
{
	[Serializable]
	public struct DailyReportSnapshot
	{
		public int DayNumber;
		public int PortionsSold;
		public int Revenue;
		public int EstimatedHpp;
		public int NetProfit;
		public int CustomersSatisfied;
		public int CustomersLost;
		public float RatingStart;
		public float RatingEnd;
		public float RatingDelta;
	}

	/// <summary>
	/// Persistent session manager (DontDestroyOnLoad) yang menjaga seluruh data pemain
	/// tetap utuh saat berpindah scene (Kios <-> Kota <-> Warung/Minimarket/Kopdes),
	/// sekaligus menangani auto-save dan stok Kios.
	/// </summary>
	public class GameSessionManager : MonoBehaviour
	{
		public static GameSessionManager Instance { get; private set; }
		public static bool IsLowEndDevice { get; private set; }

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
		[SerializeField] private bool restoreLastSceneOnBoot = true;

		public GameSaveData CurrentData { get; private set; } = new GameSaveData();
		public bool HasActiveSession { get; private set; }
		public bool IsTransitioning { get; private set; }
		public string PendingSpawnPointId { get; private set; } = string.Empty;

		public event Action OnSessionDataChanged;
		public event Action<float> OnEnergyChanged;
		public event Action<int> OnPrologStepChanged;

		public bool IsNewGameSession { get; private set; }

		private bool _initialBootRestoreChecked;
		private bool _pendingRestoreSavedPosition;
		private GameDayManager _hookedDayManager;
		private readonly Dictionary<string, float> _cachedIngredientAvgStars =
			new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

		public int Money => CurrentData.money;
		public int DayNumber => CurrentData.dayNumber;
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

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			DontDestroyOnLoad(gameObject);

			QualitySettings.vSyncCount = 0;
			IsLowEndDevice = DetectLowEndDevice();
			Application.targetFrameRate = (!Application.isEditor && IsLowEndDevice) ? 30 : 60;
			Debug.Log($"[GameSessionManager] DeviceTier={(IsLowEndDevice ? "LowEnd(30FPS)" : "Standard(60FPS)")} RAM={SystemInfo.systemMemorySize}MB GPU={SystemInfo.graphicsDeviceName}");

			if (autoLoadSaveOnStart && SaveLoadManager.TryLoad(out GameSaveData loaded))
			{
				CurrentData = loaded;
				HasActiveSession = true;
				IsNewGameSession = false;
				MigrateLegacyShoppingBagToKioskStock();
				Debug.Log($"[GameSessionManager] Save dimuat: Hari {CurrentData.dayNumber}, Uang Rp{CurrentData.money:N0}, Prolog={CurrentData.prologStep}");
			}
			else
			{
				InitializeFreshPrologSession();
			}

			SceneManager.sceneLoaded += OnSceneLoaded;
		}
		private static bool DetectLowEndDevice()
		{
			if (Application.isEditor)
			{
				return false;
			}

			int ramMb = SystemInfo.systemMemorySize;
			if (ramMb > 0 && ramMb <= 4500)
			{
				return true;
			}

			string gpu = SystemInfo.graphicsDeviceName ?? string.Empty;
			return gpu.IndexOf("PowerVR", StringComparison.OrdinalIgnoreCase) >= 0
				|| gpu.IndexOf("Mali-G52", StringComparison.OrdinalIgnoreCase) >= 0
				|| gpu.IndexOf("Mali-T", StringComparison.OrdinalIgnoreCase) >= 0
				|| gpu.IndexOf("Adreno 5", StringComparison.OrdinalIgnoreCase) >= 0;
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
					CurrentData.lastSceneName = targetSceneName;
					CurrentData.hasSavedPlayerPosition = false;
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
			PendingSpawnPointId = string.Empty;
			InitializeFreshPrologSession();
			OnEnergyChanged?.Invoke(PlayerEnergy01);
			OnSessionDataChanged?.Invoke();
			OnPrologStepChanged?.Invoke(CurrentData.prologStep);
		}

		private void InitializeFreshPrologSession()
		{
			CurrentData = new GameSaveData
			{
				version = 6,
				money = GameSaveData.DefaultStartingCash,
				dayNumber = 1,
				currentTimeMinutes = 6f * 60f,
				isStoreOpen = false,
				rating = 0.5f,
				dailyRatingStart = 0.5f,
				dailyStatsInitialized = true,
				playerEnergy = 100f,
				playerSatiety = 100f,
				prologStep = 0,
				activeChapterId = "Chapter0_Prolog",
				activeStepIndex = 0,
				activeStepProgress = 0,
				completedChapterIds = new List<string>(),
				debtRemaining = GameSaveData.DefaultInitialDebt,
				debtTotal = GameSaveData.DefaultInitialDebt,
				nextRentDueDay = 7,
				weeklyRentAmount = GameSaveData.DefaultWeeklyRent,
				prologInitialized = true,
				lastSceneName = "KosanPlayer",
				hasSavedPlayerPosition = false,
				lastPlayerPosition = Vector3.zero,
				lastPlayerRotationY = 0f
			};
			HasActiveSession = true;
			IsNewGameSession = true;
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

			if (!CurrentData.dailyStatsInitialized)
			{
				CurrentData.dailyRatingStart = CurrentData.rating;
				CurrentData.dailyStatsInitialized = true;
			}

			CurrentData.lastSceneName = SceneManager.GetActiveScene().name;
			Transform playerTr = PersistentPlayer.Instance != null
				? PersistentPlayer.Instance.transform
				: FindAnyObjectByType<IsometricCharacterController>()?.transform;
			if (playerTr != null)
			{
				CurrentData.lastPlayerPosition = playerTr.position;
				CurrentData.lastPlayerRotationY = playerTr.eulerAngles.y;
				CurrentData.hasSavedPlayerPosition = true;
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

			if (!_initialBootRestoreChecked)
			{
				_initialBootRestoreChecked = true;
				if (restoreLastSceneOnBoot &&
					!IsNewGameSession &&
					HasActiveSession &&
					!string.IsNullOrWhiteSpace(CurrentData.lastSceneName) &&
					Application.CanStreamedLevelBeLoaded(CurrentData.lastSceneName))
				{
					string activeSceneName = SceneManager.GetActiveScene().name;
					if (!string.Equals(activeSceneName, CurrentData.lastSceneName, StringComparison.OrdinalIgnoreCase))
					{
						_pendingRestoreSavedPosition = CurrentData.hasSavedPlayerPosition;
						PendingSpawnPointId = string.Empty;
						SceneManager.LoadScene(CurrentData.lastSceneName);
						yield break;
					}

					_pendingRestoreSavedPosition = CurrentData.hasSavedPlayerPosition;
				}
			}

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

			if (_pendingRestoreSavedPosition &&
				CurrentData != null &&
				CurrentData.hasSavedPlayerPosition &&
				string.IsNullOrEmpty(PendingSpawnPointId) &&
				player != null)
			{
				CharacterController cc = player.GetComponent<CharacterController>();
				if (cc != null) cc.enabled = false;

				player.transform.position = CurrentData.lastPlayerPosition;
				player.transform.rotation = Quaternion.Euler(0f, CurrentData.lastPlayerRotationY, 0f);
				Physics.SyncTransforms();

				if (cc != null) cc.enabled = true;

				IsometricCameraFollow camFollow = FindAnyObjectByType<IsometricCameraFollow>();
				if (camFollow != null)
				{
					camFollow.TryAutoSetTarget(player.transform);
				}

				_pendingRestoreSavedPosition = false;
				PendingSpawnPointId = string.Empty;
				Debug.Log($"[GameSessionManager] Player dipulihkan ke posisi tersimpan {CurrentData.lastPlayerPosition} (rotY={CurrentData.lastPlayerRotationY:F1})");
				return;
			}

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
		// Helper Ekonomi, Stok Kios Langsung, & Kuota Kopdes (siap dipakai di Scene Kota/Toko)
		// =====================================================================

		public bool TryPayDebt(int requestedAmount, out int paidAmount)
		{
			paidAmount = 0;
			if (CurrentData.debtRemaining <= 0 || requestedAmount <= 0)
			{
				return false;
			}

			int toPay = Mathf.Min(requestedAmount, CurrentData.debtRemaining);
			if (!TrySpendMoney(toPay))
			{
				return false;
			}

			paidAmount = toPay;
			CurrentData.debtRemaining = Mathf.Max(0, CurrentData.debtRemaining - toPay);
			SaveLoadManager.Save(CurrentData);
			OnSessionDataChanged?.Invoke();
			return true;
		}

		public bool TryPayWeeklyRent(out int paidAmount)
		{
			paidAmount = 0;
			int rent = Mathf.Max(0, CurrentData.weeklyRentAmount);
			if (rent <= 0) return false;

			if (!TrySpendMoney(rent))
			{
				return false;
			}

			paidAmount = rent;
			if (CurrentData.nextRentDueDay <= 0)
			{
				CurrentData.nextRentDueDay = Mathf.Max(1, CurrentData.dayNumber) + 7;
			}
			else
			{
				CurrentData.nextRentDueDay += 7;
			}
			SaveLoadManager.Save(CurrentData);
			OnSessionDataChanged?.Invoke();
			return true;
		}

		public void AdvancePrologStep(int expectedCurrentStep)
		{
			if (CurrentData.prologStep != expectedCurrentStep)
			{
				return;
			}

			int nextStep = Mathf.Clamp(expectedCurrentStep + 1, 0, 7);
			CurrentData.prologStep = nextStep;
			CurrentData.activeStepIndex = nextStep;
			CurrentData.activeStepProgress = 0;
			CurrentData.prologInitialized = true;
			SaveLoadManager.Save(CurrentData);
			OnPrologStepChanged?.Invoke(CurrentData.prologStep);
			OnSessionDataChanged?.Invoke();
		}

		public void SetQuestProgress(string chapterId, int stepIndex, int stepProgress, string completedChapterId = null)
		{
			if (CurrentData == null) return;
			CurrentData.activeChapterId = string.IsNullOrEmpty(chapterId) ? "Chapter0_Prolog" : chapterId;
			CurrentData.activeStepIndex = Mathf.Max(0, stepIndex);
			CurrentData.activeStepProgress = Mathf.Max(0, stepProgress);
			CurrentData.prologInitialized = true;

			if (!string.IsNullOrEmpty(completedChapterId))
			{
				CurrentData.completedChapterIds ??= new List<string>();
				bool exists = false;
				for (int i = 0; i < CurrentData.completedChapterIds.Count; i++)
				{
					if (string.Equals(CurrentData.completedChapterIds[i], completedChapterId, StringComparison.OrdinalIgnoreCase))
					{
						exists = true;
						break;
					}
				}
				if (!exists)
				{
					CurrentData.completedChapterIds.Add(completedChapterId);
				}
			}

			bool chapter0Done = false;
			if (CurrentData.completedChapterIds != null)
			{
				for (int i = 0; i < CurrentData.completedChapterIds.Count; i++)
				{
					if (string.Equals(CurrentData.completedChapterIds[i], "Chapter0_Prolog", StringComparison.OrdinalIgnoreCase))
					{
						chapter0Done = true;
						break;
					}
				}
			}

			if (!chapter0Done && string.Equals(CurrentData.activeChapterId, "Chapter0_Prolog", StringComparison.OrdinalIgnoreCase))
			{
				CurrentData.prologStep = CurrentData.activeStepIndex;
			}
			else
			{
				CurrentData.prologStep = Mathf.Max(7, CurrentData.prologStep);
			}

			SaveLoadManager.Save(CurrentData);
			OnPrologStepChanged?.Invoke(CurrentData.prologStep);
			OnSessionDataChanged?.Invoke();
		}

		// =====================================================================
		// Helper Merchant Ojol (Unlock, Counter Pickup, Harga & Toggle Menu)
		// =====================================================================

		public bool IsOjolUnlocked => CurrentData != null && CurrentData.isOjolUnlocked;
		public bool HasOjolCounter => CurrentData != null && CurrentData.hasOjolCounter;

		public int GetOjolMenuPrice(string recipeId, int defaultDineInPrice)
		{
			int suggested = Mathf.Max(5000, Mathf.RoundToInt((defaultDineInPrice * 1.25f) / 1000f) * 1000);
			if (string.IsNullOrEmpty(recipeId) || CurrentData == null || CurrentData.ojolMenuSettings == null)
			{
				return suggested;
			}

			for (int i = 0; i < CurrentData.ojolMenuSettings.Count; i++)
			{
				OjolMenuSettingData s = CurrentData.ojolMenuSettings[i];
				if (s != null && string.Equals(s.recipeId, recipeId, StringComparison.OrdinalIgnoreCase))
				{
					return s.price > 0 ? s.price : suggested;
				}
			}
			return suggested;
		}

		public void SetOjolMenuPrice(string recipeId, int newPrice)
		{
			if (string.IsNullOrEmpty(recipeId) || CurrentData == null) return;
			CurrentData.ojolMenuSettings ??= new List<OjolMenuSettingData>();
			int clamped = Mathf.Clamp(newPrice, 5000, 150000);

			for (int i = 0; i < CurrentData.ojolMenuSettings.Count; i++)
			{
				OjolMenuSettingData s = CurrentData.ojolMenuSettings[i];
				if (s != null && string.Equals(s.recipeId, recipeId, StringComparison.OrdinalIgnoreCase))
				{
					s.price = clamped;
					OnSessionDataChanged?.Invoke();
					return;
				}
			}

			CurrentData.ojolMenuSettings.Add(new OjolMenuSettingData(recipeId, true, clamped));
			OnSessionDataChanged?.Invoke();
		}

		public bool IsOjolMenuEnabled(string recipeId)
		{
			if (string.IsNullOrEmpty(recipeId) || CurrentData == null || CurrentData.ojolMenuSettings == null)
			{
				return true;
			}

			for (int i = 0; i < CurrentData.ojolMenuSettings.Count; i++)
			{
				OjolMenuSettingData s = CurrentData.ojolMenuSettings[i];
				if (s != null && string.Equals(s.recipeId, recipeId, StringComparison.OrdinalIgnoreCase))
				{
					return s.enabled;
				}
			}
			return true;
		}

		public void SetOjolMenuEnabled(string recipeId, bool enabled, int defaultDineInPrice)
		{
			if (string.IsNullOrEmpty(recipeId) || CurrentData == null) return;
			CurrentData.ojolMenuSettings ??= new List<OjolMenuSettingData>();

			for (int i = 0; i < CurrentData.ojolMenuSettings.Count; i++)
			{
				OjolMenuSettingData s = CurrentData.ojolMenuSettings[i];
				if (s != null && string.Equals(s.recipeId, recipeId, StringComparison.OrdinalIgnoreCase))
				{
					s.enabled = enabled;
					if (s.price <= 0)
					{
						s.price = Mathf.Max(5000, Mathf.RoundToInt((defaultDineInPrice * 1.25f) / 1000f) * 1000);
					}
					OnSessionDataChanged?.Invoke();
					return;
				}
			}

			int suggested = Mathf.Max(5000, Mathf.RoundToInt((defaultDineInPrice * 1.25f) / 1000f) * 1000);
			CurrentData.ojolMenuSettings.Add(new OjolMenuSettingData(recipeId, enabled, suggested));
			OnSessionDataChanged?.Invoke();
		}

		public bool TryPurchaseOjolCounter(int cost = GameSaveData.DefaultOjolCounterCost)
		{
			if (CurrentData == null || CurrentData.hasOjolCounter) return false;
			if (!TrySpendMoney(Mathf.Max(0, cost))) return false;

			CurrentData.hasOjolCounter = true;
			CurrentData.isOjolUnlocked = true;
			SaveLoadManager.Save(CurrentData);
			OnSessionDataChanged?.Invoke();

			OjolPickupCounterStation counter = FindAnyObjectByType<OjolPickupCounterStation>(FindObjectsInactive.Include);
			counter?.SyncVisibilityFromSession();
			return true;
		}

		public void SetOjolUnlocked(bool unlocked, bool markIntroPlayed = false)
		{
			if (CurrentData == null) return;
			CurrentData.isOjolUnlocked = unlocked;
			if (markIntroPlayed) CurrentData.ojolIntroPlayed = true;
			SaveLoadManager.Save(CurrentData);
			OnSessionDataChanged?.Invoke();
		}

		public void DebugUnlockOjol(bool includeCounter = true)
		{
			if (CurrentData == null) return;
			CurrentData.isOjolUnlocked = true;
			CurrentData.ojolIntroPlayed = true;
			if (includeCounter) CurrentData.hasOjolCounter = true;
			SaveLoadManager.Save(CurrentData);

			OjolPickupCounterStation counter = FindAnyObjectByType<OjolPickupCounterStation>(FindObjectsInactive.Include);
			counter?.SyncVisibilityFromSession();
			OnSessionDataChanged?.Invoke();
		}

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

		public void AddMoney(int amount)
		{
			if (amount <= 0 || CurrentData == null) return;

			CustomerQueueManager queueManager = FindAnyObjectByType<CustomerQueueManager>();
			if (queueManager != null)
			{
				int next = Mathf.Max(0, queueManager.Money + amount);
				queueManager.SetMoney(next);
				CurrentData.money = queueManager.Money;
			}
			else
			{
				CurrentData.money = Mathf.Max(0, CurrentData.money + amount);
			}
			OnSessionDataChanged?.Invoke();
		}

		public bool AddPurchasedIngredientToKioskStock(IngredientDefinition ingredient, int amount, IngredientStar star = IngredientStar.Biasa)
		{
			if (ingredient == null || string.IsNullOrEmpty(ingredient.IngredientId) || amount <= 0) return false;
			string targetContainer = string.Equals(ingredient.PreferredContainerId, "pantry", StringComparison.OrdinalIgnoreCase)
				? "pantry"
				: "chiller";
			return AddPurchasedIngredientToKioskStock(ingredient.IngredientId, targetContainer, amount, star);
		}

		public bool AddPurchasedIngredientToKioskStock(string ingredientId, string containerId, int amount, IngredientStar star = IngredientStar.Biasa)
		{
			if (CurrentData == null || string.IsNullOrEmpty(ingredientId) || amount <= 0) return false;

			bool isPantry = string.Equals(containerId, "pantry", StringComparison.OrdinalIgnoreCase);
			List<StockItemData> targetList = isPantry
				? (CurrentData.pantryStock ??= new List<StockItemData>())
				: (CurrentData.chillerStock ??= new List<StockItemData>());

			bool updated = false;
			for (int i = 0; i < targetList.Count; i++)
			{
				if (targetList[i] != null && string.Equals(targetList[i].ingredientId, ingredientId, StringComparison.OrdinalIgnoreCase))
				{
					targetList[i].quantity += amount;
					updated = true;
					break;
				}
			}
			if (!updated)
			{
				targetList.Add(new StockItemData(ingredientId, amount));
			}

			for (int q = 0; q < amount; q++)
			{
				CookingQualitySystem.RecordBagStar(ingredientId, star);
			}

			KitchenStockManager stockMgr = FindAnyObjectByType<KitchenStockManager>();
			if (stockMgr != null)
			{
				stockMgr.ApplySnapshot(
					ListToStockMap(CurrentData.chillerStock),
					ListToStockMap(CurrentData.pantryStock),
					CurrentData.chillerLevel,
					CurrentData.pantryLevel);
			}

			SaveLoadManager.Save(CurrentData);
			OnSessionDataChanged?.Invoke();
			return true;
		}

		private void MigrateLegacyShoppingBagToKioskStock()
		{
			if (CurrentData?.shoppingBag == null || CurrentData.shoppingBag.Count == 0) return;

			IngredientDefinition[] allDefs = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
			var lookup = new Dictionary<string, IngredientDefinition>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < allDefs.Length; i++)
			{
				if (allDefs[i] != null && !string.IsNullOrEmpty(allDefs[i].IngredientId))
				{
					lookup[allDefs[i].IngredientId] = allDefs[i];
				}
			}

			bool migratedAny = false;
			for (int i = 0; i < CurrentData.shoppingBag.Count; i++)
			{
				StockItemData item = CurrentData.shoppingBag[i];
				if (item == null || string.IsNullOrEmpty(item.ingredientId) || item.quantity <= 0) continue;

				string containerId = lookup.TryGetValue(item.ingredientId, out IngredientDefinition def)
					? def.PreferredContainerId
					: "chiller";
				bool isPantry = string.Equals(containerId, "pantry", StringComparison.OrdinalIgnoreCase);
				List<StockItemData> targetList = isPantry
					? (CurrentData.pantryStock ??= new List<StockItemData>())
					: (CurrentData.chillerStock ??= new List<StockItemData>());

				bool merged = false;
				for (int j = 0; j < targetList.Count; j++)
				{
					if (targetList[j] != null && string.Equals(targetList[j].ingredientId, item.ingredientId, StringComparison.OrdinalIgnoreCase))
					{
						targetList[j].quantity += item.quantity;
						merged = true;
						break;
					}
				}
				if (!merged) targetList.Add(new StockItemData(item.ingredientId, item.quantity));
				migratedAny = true;
			}

			CurrentData.shoppingBag.Clear();
			if (migratedAny)
			{
				SaveLoadManager.Save(CurrentData);
			}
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

		public void RecordDishSold(int revenue, int estimatedHpp)
		{
			if (!CurrentData.dailyStatsInitialized)
			{
				CurrentData.dailyRatingStart = CurrentData.rating;
				CurrentData.dailyStatsInitialized = true;
			}

			CurrentData.dailyPortionsSold = Mathf.Max(0, CurrentData.dailyPortionsSold + 1);
			CurrentData.dailyRevenue += Mathf.Max(0, revenue);
			CurrentData.dailyEstimatedHpp += Mathf.Max(0, estimatedHpp);
		}

		public void RecordCustomerSatisfied()
		{
			if (!CurrentData.dailyStatsInitialized)
			{
				CurrentData.dailyRatingStart = CurrentData.rating;
				CurrentData.dailyStatsInitialized = true;
			}

			CurrentData.dailyCustomersSatisfied = Mathf.Max(0, CurrentData.dailyCustomersSatisfied + 1);
		}

		public void RecordCustomerLost()
		{
			if (!CurrentData.dailyStatsInitialized)
			{
				CurrentData.dailyRatingStart = CurrentData.rating;
				CurrentData.dailyStatsInitialized = true;
			}

			CurrentData.dailyCustomersLost = Mathf.Max(0, CurrentData.dailyCustomersLost + 1);
		}

		public void ResetDailyReportCounters()
		{
			CurrentData.dailyPortionsSold = 0;
			CurrentData.dailyRevenue = 0;
			CurrentData.dailyEstimatedHpp = 0;
			CurrentData.dailyCustomersSatisfied = 0;
			CurrentData.dailyCustomersLost = 0;
			CurrentData.dailyRatingStart = CurrentData.rating;
			CurrentData.dailyStatsInitialized = true;
		}

		public int EstimateRecipeHpp(RecipeDefinition recipe, int dishGrade = 1)
		{
			if (recipe == null)
			{
				return 0;
			}

			float fallbackRatio = dishGrade >= 3 ? 0.62f : (dishGrade == 2 ? 0.52f : 0.45f);
			return Mathf.Max(0, Mathf.RoundToInt(recipe.SellPrice * fallbackRatio));
		}

		public DailyReportSnapshot BuildCurrentDayReport()
		{
			float ratingStart = CurrentData.dailyStatsInitialized ? CurrentData.dailyRatingStart : CurrentData.rating;
			float ratingEnd = CurrentData.rating;
			return new DailyReportSnapshot
			{
				DayNumber = Mathf.Max(1, CurrentData.dayNumber),
				PortionsSold = Mathf.Max(0, CurrentData.dailyPortionsSold),
				Revenue = Mathf.Max(0, CurrentData.dailyRevenue),
				EstimatedHpp = Mathf.Max(0, CurrentData.dailyEstimatedHpp),
				NetProfit = CurrentData.dailyRevenue - CurrentData.dailyEstimatedHpp,
				CustomersSatisfied = Mathf.Max(0, CurrentData.dailyCustomersSatisfied),
				CustomersLost = Mathf.Max(0, CurrentData.dailyCustomersLost),
				RatingStart = ratingStart,
				RatingEnd = ratingEnd,
				RatingDelta = ratingEnd - ratingStart
			};
		}

		/// <summary>
		/// Sleep transition used by KosanBedStation: captures current stats, builds the daily report,
		/// resets daily counters for the new day, advances day + sets clock to wakeHour:00, restores 100% energy, and auto-saves.
		/// </summary>
		public DailyReportSnapshot SleepToNextMorning(int wakeHour = 6)
		{
			CaptureFromActiveScene();
			DailyReportSnapshot report = BuildCurrentDayReport();

			CurrentData.dayNumber = Mathf.Max(1, CurrentData.dayNumber + 1);
			CurrentData.currentTimeMinutes = Mathf.Clamp(wakeHour, 0, 23) * 60f;
			CurrentData.isStoreOpen = false;
			CurrentData.playerEnergy = 100f;
			ResetDailyReportCounters();

			SaveLoadManager.Save(CurrentData);
			OnEnergyChanged?.Invoke(PlayerEnergy01);
			OnSessionDataChanged?.Invoke();
			Debug.Log($"[GameSessionManager] Tidur selesai -> Hari {CurrentData.dayNumber} jam {wakeHour:00}:00 • Energi 100% • Tersimpan.");
			return report;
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