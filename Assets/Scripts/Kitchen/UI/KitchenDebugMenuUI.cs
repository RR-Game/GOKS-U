using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Panel Debug lengkap untuk testing (kontrol waktu 24 jam, ekonomi/progres,
	/// stok, kartu Kopdes, dan save/reset) di Kios maupun scene Kota/Toko.
	/// Hanya aktif di Unity Editor dan Android Development Build.
	/// </summary>
	public class KitchenDebugMenuUI : MonoBehaviour
	{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void AutoHookSceneLoaded()
		{
			EnsureInActiveScene();
			SceneManager.sceneLoaded -= OnAnySceneLoaded;
			SceneManager.sceneLoaded += OnAnySceneLoaded;
		}

		private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
		{
			EnsureInActiveScene();
		}

		private static void EnsureInActiveScene()
		{
			if (FindAnyObjectByType<KitchenDebugMenuUI>(FindObjectsInactive.Include) != null)
			{
				return;
			}

			Canvas targetCanvas = null;
			KitchenHudUI kitchenHud = FindAnyObjectByType<KitchenHudUI>();
			if (kitchenHud != null) targetCanvas = kitchenHud.GetComponentInParent<Canvas>();
			if (targetCanvas == null)
			{
				TownHudBootstrap townHud = FindAnyObjectByType<TownHudBootstrap>();
				if (townHud != null) targetCanvas = townHud.GetComponentInParent<Canvas>();
			}
			if (targetCanvas == null) targetCanvas = FindAnyObjectByType<Canvas>();
			if (targetCanvas != null)
			{
				Create(targetCanvas.transform);
			}
		}
#endif
		private CustomerQueueManager _queue;
		private GameDayManager _day;
		private StoreRatingManager _rating;
		private MenuProgressionManager _menu;
		private RiceCookerStation _cooker;
		private KitchenStockManager _stock;
		private PlayerVitals _vitals;

		private GameObject _panelRoot;
		private RectTransform _gridContent;
		private UnityEngine.UI.Text _statusText;
		private UnityEngine.UI.Text _clockSummaryText;
		private UnityEngine.UI.Text _speedBtnLabel;
		private UnityEngine.UI.Text _kopdesBtnLabel;
		private UnityEngine.UI.Text _fpsBtnLabel;
		private GameObject _fpsBadgeRoot;
		private UnityEngine.UI.Text _fpsText;
		private bool _showFps = true;
		private int _fpsFrameCount;
		private float _fpsAccumTime;

		public static KitchenDebugMenuUI Create(Transform canvas)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			KitchenDebugMenuUI existing = FindAnyObjectByType<KitchenDebugMenuUI>(FindObjectsInactive.Include);
			if (existing != null)
			{
				return existing;
			}

			GameObject root = new GameObject("KitchenDebugMenuUI", typeof(RectTransform));
			root.transform.SetParent(canvas, false);
			RuntimeUiFactory.Stretch(root.GetComponent<RectTransform>());

			KitchenDebugMenuUI ui = root.AddComponent<KitchenDebugMenuUI>();
			ui.Build();
			return ui;
#else
			return null;
#endif
		}

		private void Build()
		{
			ResolveSceneReferences();

			// Tombol kecil "DBG" di kiri atas (di bawah kartu HUD kiri-atas)
			UnityEngine.UI.Button toggleBtn = RuntimeUiFactory.CreateButton(
				transform,
				"DebugToggleBtn",
				"DBG",
				new Color(0.55f, 0.18f, 0.68f, 0.92f),
				out UnityEngine.UI.Text toggleLabel);

			RuntimeUiFactory.SetRect(
				toggleBtn.GetComponent<RectTransform>(),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(20f, -224f),
				new Vector2(88f, 44f));
			toggleLabel.fontSize = 18;
			toggleBtn.onClick.AddListener(TogglePanel);

			// Panel Debug mengambang dengan ScrollView 2 kolom
			UnityEngine.UI.Image panel = RuntimeUiFactory.CreateImage(
				transform,
				"DebugPanel",
				new Color(0.08f, 0.09f, 0.12f, 0.95f),
				raycastTarget: true);
			_panelRoot = panel.gameObject;

			RuntimeUiFactory.SetRect(
				panel.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(20f, -274f),
				new Vector2(442f, 520f));

			UnityEngine.UI.Text header = RuntimeUiFactory.CreateText(
				panel.transform, "Header", "DEBUG MENU (TESTING)", 20, new Color(0.95f, 0.72f, 1f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(0f, 30f));

			_clockSummaryText = RuntimeUiFactory.CreateText(
				panel.transform, "ClockSummary", "Hari 1 • 00:00", 15, new Color(0.98f, 0.86f, 0.52f), TextAnchor.MiddleRight);
			RuntimeUiFactory.SetRect(_clockSummaryText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -10f), new Vector2(0f, 30f));

			_statusText = RuntimeUiFactory.CreateText(
				panel.transform, "Status", "Siap untuk testing.", 15, new Color(0.72f, 0.95f, 0.78f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(_statusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(-28f, 26f));

			CreateGridScrollView(panel.transform);

			// --- Kontrol Waktu ---
			AddGridBtn("+1 Jam", new Color(0.24f, 0.52f, 0.76f), () => AdvanceTime(60f));
			AddGridBtn("+4 Jam", new Color(0.20f, 0.44f, 0.70f), () => AdvanceTime(240f));
			AddGridBtn("Ke 23:55", new Color(0.46f, 0.36f, 0.68f), JumpTo2355);
			_speedBtnLabel = AddGridBtn("Speed: 1x", new Color(0.36f, 0.38f, 0.68f), ToggleSpeed);

			// --- Ekonomi & Progres ---
			AddGridBtn("+Rp 100k", new Color(0.18f, 0.62f, 0.34f), () => AddMoney(100000));
			AddGridBtn("+Rp 1 Juta", new Color(0.14f, 0.52f, 0.28f), () => AddMoney(1000000));
			AddGridBtn("Rating +0.5", new Color(0.84f, 0.68f, 0.16f), () => ChangeRating(0.5f));
			AddGridBtn("Rating -0.5", new Color(0.72f, 0.30f, 0.24f), () => ChangeRating(-0.5f));
			AddGridBtn("Skill Masak +1 Lv", new Color(0.86f, 0.52f, 0.18f), UpgradeCookingSkill);
			_kopdesBtnLabel = AddGridBtn("Kartu Kopdes: OFF", new Color(0.74f, 0.24f, 0.28f), ToggleKopdesCard);
			AddGridBtn("Unlock Ojol + Ctr", new Color(0.23f, 0.54f, 0.33f), UnlockOjolDebug);
			AddGridBtn("Spawn Order Ojol", new Color(0.18f, 0.48f, 0.29f), SpawnOjolOrderDebug);

			// --- Stok & Player ---
			AddGridBtn("Restock +5", new Color(0.22f, 0.60f, 0.64f), RestockAllIngredients);
			AddGridBtn("Kosongkan Stok", new Color(0.68f, 0.32f, 0.26f), ClearAllStock);
			AddGridBtn("Full Energi", new Color(0.24f, 0.66f, 0.46f), RestoreFullVitals);
			AddGridBtn("Save Sekarang", new Color(0.24f, 0.56f, 0.40f), SaveNowDebug);
			AddGridBtn("Reset Save", new Color(0.62f, 0.20f, 0.22f), ResetSaveDebug);
			_fpsBtnLabel = AddGridBtn("FPS: ON", new Color(0.22f, 0.48f, 0.62f), ToggleFpsCounter);
			AddGridBtn("Tutup Debug", new Color(0.32f, 0.34f, 0.38f), () => _panelRoot.SetActive(false));

			BuildMiniFpsCounter();
			RefreshClockAndKopdesLabels();
			_panelRoot.SetActive(false);
		}

		private void BuildMiniFpsCounter()
		{
			UnityEngine.UI.Image bg = RuntimeUiFactory.CreateImage(
				transform,
				"MiniFpsCounter",
				new Color(0.06f, 0.08f, 0.11f, 0.72f),
				raycastTarget: false);
			_fpsBadgeRoot = bg.gameObject;
			RuntimeUiFactory.SetRect(
				bg.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0f, 0f),
				new Vector2(0f, 0f),
				new Vector2(18f, 340f),
				new Vector2(96f, 32f));

			_fpsText = RuntimeUiFactory.CreateText(bg.transform, "FpsLabel", "-- FPS", 16, new Color(0.45f, 0.96f, 0.58f), TextAnchor.MiddleCenter);
			_fpsText.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.Stretch(_fpsText.rectTransform, 2f);
			_fpsBadgeRoot.SetActive(_showFps);
		}

		private void ToggleFpsCounter()
		{
			_showFps = !_showFps;
			if (_fpsBadgeRoot != null) _fpsBadgeRoot.SetActive(_showFps);
			if (_fpsBtnLabel != null) _fpsBtnLabel.text = _showFps ? "FPS: ON" : "FPS: OFF";
		}

		private void LateUpdate()
		{
			if (!_showFps || _fpsText == null) return;
			_fpsFrameCount++;
			_fpsAccumTime += Time.unscaledDeltaTime;
			if (_fpsAccumTime >= 0.5f)
			{
				int fps = Mathf.RoundToInt(_fpsFrameCount / _fpsAccumTime);
				_fpsText.text = $"{fps} FPS";
				_fpsText.color = fps >= 28
					? new Color(0.45f, 0.96f, 0.58f)
					: (fps >= 20 ? new Color(0.98f, 0.80f, 0.30f) : new Color(0.96f, 0.36f, 0.32f));
				_fpsFrameCount = 0;
				_fpsAccumTime = 0f;
			}
		}

		private void CreateGridScrollView(Transform parent)
		{
			GameObject scrollGo = new GameObject("DebugScrollView", typeof(RectTransform), typeof(ScrollRect));
			scrollGo.transform.SetParent(parent, false);
			RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
			scrollRt.anchorMin = Vector2.zero;
			scrollRt.anchorMax = Vector2.one;
			scrollRt.offsetMin = new Vector2(12f, 12f);
			scrollRt.offsetMax = new Vector2(-12f, -74f);

			ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
			scroll.horizontal = false;
			scroll.vertical = true;
			scroll.movementType = ScrollRect.MovementType.Clamped;
			scroll.scrollSensitivity = 24f;

			UnityEngine.UI.Image vpImg = RuntimeUiFactory.CreateImage(scrollGo.transform, "Viewport", new Color(1f, 1f, 1f, 0.004f), raycastTarget: true);
			RuntimeUiFactory.Stretch(vpImg.rectTransform);
			vpImg.gameObject.AddComponent<RectMask2D>();
			scroll.viewport = vpImg.rectTransform;

			RectTransform contentRt = RuntimeUiFactory.CreateRect(vpImg.transform, "Content");
			contentRt.anchorMin = new Vector2(0f, 1f);
			contentRt.anchorMax = new Vector2(1f, 1f);
			contentRt.pivot = new Vector2(0.5f, 1f);
			contentRt.anchoredPosition = Vector2.zero;
			contentRt.sizeDelta = Vector2.zero;

			GridLayoutGroup grid = contentRt.gameObject.AddComponent<GridLayoutGroup>();
			grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			grid.constraintCount = 2;
			grid.cellSize = new Vector2(198f, 46f);
			grid.spacing = new Vector2(10f, 8f);
			grid.padding = new RectOffset(4, 4, 2, 6);
			grid.childAlignment = TextAnchor.UpperCenter;

			ContentSizeFitter fitter = contentRt.gameObject.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			scroll.content = contentRt;
			_gridContent = contentRt;
		}

		private UnityEngine.UI.Text AddGridBtn(string label, Color color, UnityAction onClick)
		{
			UnityEngine.UI.Button btn = RuntimeUiFactory.CreateButton(_gridContent, $"Dbg_{label}", label, color, out UnityEngine.UI.Text txt);
			txt.fontSize = 16;
			btn.onClick.AddListener(() =>
			{
				ResolveSceneReferences();
				onClick?.Invoke();
				RefreshClockAndKopdesLabels();
			});
			return txt;
		}

		private void ResolveSceneReferences()
		{
			_queue ??= FindAnyObjectByType<CustomerQueueManager>();
			_day ??= FindAnyObjectByType<GameDayManager>();
			_rating ??= FindAnyObjectByType<StoreRatingManager>();
			_menu ??= FindAnyObjectByType<MenuProgressionManager>();
			_cooker ??= FindAnyObjectByType<RiceCookerStation>();
			_stock ??= FindAnyObjectByType<KitchenStockManager>();
			_vitals ??= FindAnyObjectByType<PlayerVitals>();
		}

		private void TogglePanel()
		{
			ResolveSceneReferences();
			bool next = !_panelRoot.activeSelf;
			_panelRoot.SetActive(next);
			if (next) RefreshClockAndKopdesLabels();
		}

		private void RefreshClockAndKopdesLabels()
		{
			GameSessionManager session = GameSessionManager.Instance;
			int dayNum = _day != null ? _day.DayNumber : (session != null ? session.DayNumber : 1);
			int totalMin = _day != null
				? _day.CurrentClockMinutes
				: (session != null ? Mathf.FloorToInt(session.CurrentData.currentTimeMinutes) : 0);
			totalMin = Mathf.Clamp(totalMin, 0, 1439);

			if (_clockSummaryText != null)
			{
				_clockSummaryText.text = $"Hari {dayNum} • {totalMin / 60:00}:{totalMin % 60:00}";
			}
			if (_kopdesBtnLabel != null)
			{
				bool hasCard = session != null && session.CurrentData.hasKopdesCard;
				_kopdesBtnLabel.text = hasCard ? "Kartu Kopdes: ON" : "Kartu Kopdes: OFF";
			}
			if (_speedBtnLabel != null)
			{
				_speedBtnLabel.text = $"Speed: {Time.timeScale:0}x";
			}
		}

		private void AdvanceTime(float minutes)
		{
			if (_day != null)
			{
				_day.AdvanceTimeMinutes(minutes);
				int m = Mathf.Clamp(_day.CurrentClockMinutes, 0, 1439);
				LogStatus($"Waktu maju -> Hari {_day.DayNumber}, {m / 60:00}:{m % 60:00}");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.AdvanceTimeMinutes(minutes);
				int m = Mathf.Clamp(Mathf.FloorToInt(session.CurrentData.currentTimeMinutes), 0, 1439);
				LogStatus($"Waktu maju -> Hari {session.DayNumber}, {m / 60:00}:{m % 60:00}");
				return;
			}

			LogStatus("GameDayManager / Session tidak ada.");
		}

		private void JumpTo2355()
		{
			const float target = 23f * 60f + 55f;
			if (_day != null)
			{
				_day.SetClockMinutes(target);
				LogStatus($"Waktu diatur ke 23:55 (Hari {_day.DayNumber})");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.SetClockMinutes(target);
				LogStatus($"Waktu diatur ke 23:55 (Hari {session.DayNumber})");
				return;
			}

			LogStatus("GameDayManager / Session tidak ada.");
		}

		private void AddMoney(int amount)
		{
			if (_queue != null)
			{
				_queue.SetMoney(_queue.Money + amount);
				if (GameSessionManager.Instance != null) GameSessionManager.Instance.CurrentData.money = _queue.Money;
				LogStatus($"Uang: Rp {_queue.Money:N0}");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.CurrentData.money = Mathf.Max(0, session.CurrentData.money + amount);
				session.SaveNow();
				LogStatus($"Uang: Rp {session.Money:N0}");
			}
		}

		private void ChangeRating(float delta)
		{
			if (_rating != null)
			{
				float next = Mathf.Clamp(_rating.Rating + delta, 0.1f, 10f);
				_rating.SetRating(next);
				if (GameSessionManager.Instance != null) GameSessionManager.Instance.CurrentData.rating = _rating.Rating;
				LogStatus($"Rating: {_rating.Rating:0.0}/10 ★");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.CurrentData.rating = Mathf.Clamp(session.CurrentData.rating + delta, 0.1f, 10f);
				session.SaveNow();
				LogStatus($"Rating: {session.CurrentData.rating:0.0}/10 ★");
			}
		}

		private void UpgradeCookingSkill()
		{
			CookingQualitySystem qSys = CookingQualitySystem.Instance;
			if (qSys != null)
			{
				if (qSys.IsMaxLevel)
				{
					LogStatus("Skill Masak sudah MAX (Lv.10).");
					return;
				}
				int nextLv = Mathf.Clamp(qSys.SkillLevel + 1, 1, 10);
				qSys.SetSkillProgress(nextLv, 0);
				if (GameSessionManager.Instance != null)
				{
					GameSessionManager.Instance.CurrentData.cookingSkillLevel = nextLv;
					GameSessionManager.Instance.CurrentData.cookingSkillExp = 0;
				}
				LogStatus($"Skill Masak -> Lv.{nextLv}");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				int nextLv = Mathf.Clamp(session.CurrentData.cookingSkillLevel + 1, 1, 10);
				session.CurrentData.cookingSkillLevel = nextLv;
				session.CurrentData.cookingSkillExp = 0;
				session.SaveNow();
				LogStatus($"Skill Masak -> Lv.{nextLv}");
			}
		}

		private void ToggleKopdesCard()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null)
			{
				LogStatus("GameSessionManager null.");
				return;
			}

			session.CurrentData.hasKopdesCard = !session.CurrentData.hasKopdesCard;
			session.SaveNow();
			LogStatus(session.CurrentData.hasKopdesCard ? "Kartu Kopdes: AKTIF" : "Kartu Kopdes: NONAKTIF");
		}

		private void RestockAllIngredients()
		{
			IngredientDefinition[] all = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
			if (_stock != null)
			{
				int added = 0;
				for (int i = 0; i < all.Length; i++)
				{
					IngredientDefinition ing = all[i];
					if (ing == null) continue;
					if (_stock.TryAdd(ing.PreferredContainerId, ing, 5))
					{
						added++;
					}
				}
				LogStatus($"Stok +5 ditambahkan ke {added} bahan.");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				int added = 0;
				for (int i = 0; i < all.Length; i++)
				{
					IngredientDefinition ing = all[i];
					if (ing == null || string.IsNullOrEmpty(ing.IngredientId)) continue;
					List<StockItemData> target = ing.PreferredContainerId == "chiller"
						? session.CurrentData.chillerStock
						: session.CurrentData.pantryStock;
					UpsertStockList(target, ing.IngredientId, 5);
					added++;
				}
				session.SaveNow();
				LogStatus($"Stok save +5 ditambahkan ke {added} bahan.");
			}
		}

		private void ClearAllStock()
		{
			if (_stock != null)
			{
				IngredientDefinition[] all = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
				int cleared = 0;
				for (int i = 0; i < all.Length; i++)
				{
					IngredientDefinition ing = all[i];
					if (ing == null) continue;
					if (_stock.TryRemoveAll("chiller", ing)) cleared++;
					if (_stock.TryRemoveAll("pantry", ing)) cleared++;
				}
				LogStatus($"Stok Chiller & Pantry dikosongkan ({cleared} jenis).");
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.CurrentData.chillerStock.Clear();
				session.CurrentData.pantryStock.Clear();
				session.SaveNow();
				LogStatus("Stok Chiller & Pantry save dikosongkan.");
			}
		}

		private void RestoreFullVitals()
		{
			_vitals?.StartNewDay();
			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.SetPlayerEnergy(100f);
				GameSessionManager.Instance.SaveNow();
			}
			LogStatus("Energi penuh (100%)!");
		}

		private void UnlockOjolDebug()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session != null)
			{
				session.DebugUnlockOjol(includeCounter: true);
				LogStatus("Ojol Merchant & Counter Pickup aktif!");
			}
			else
			{
				LogStatus("GameSessionManager tidak ditemukan.");
			}
		}

		private void SpawnOjolOrderDebug()
		{
			OjolOrderManager mgr = OjolOrderManager.Instance ?? FindAnyObjectByType<OjolOrderManager>();
			if (mgr == null)
			{
				LogStatus("OjolOrderManager hanya ada di Kios.");
				return;
			}
			bool ok = mgr.DebugSpawnIncomingOrder();
			LogStatus(ok ? "Order Ojol masuk dikirim!" : "Gagal spawn (cek menu aktif).");
		}

		private void SaveNowDebug()
		{
			if (GameSessionManager.Instance == null)
			{
				LogStatus("GameSessionManager null.");
				return;
			}
			GameSessionManager.Instance.SaveNow();
			LogStatus("Game berhasil disimpan!");
		}

		private void ResetSaveDebug()
		{
			if (GameSessionManager.Instance == null)
			{
				LogStatus("GameSessionManager null.");
				return;
			}
			GameSessionManager.Instance.ResetSaveAndStartFresh();
			LogStatus("Save data direset!");
		}

		private static void UpsertStockList(List<StockItemData> list, string ingredientId, int addQty)
		{
			if (list == null) return;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i] != null && list[i].ingredientId == ingredientId)
				{
					list[i].quantity += addQty;
					return;
				}
			}
			list.Add(new StockItemData(ingredientId, addQty));
		}

		private void ToggleSpeed()
		{
			Time.timeScale = Time.timeScale > 1.5f ? 1f : 3f;
			if (_speedBtnLabel != null)
			{
				_speedBtnLabel.text = $"Speed: {Time.timeScale:0}x";
			}
			LogStatus($"Game speed diatur ke {Time.timeScale:0}x");
		}

		private void LogStatus(string message)
		{
			if (_statusText != null)
			{
				_statusText.text = message;
			}
		}

		private void OnDestroy()
		{
			Time.timeScale = 1f;
		}
	}
}
