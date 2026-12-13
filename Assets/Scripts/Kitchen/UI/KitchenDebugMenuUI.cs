using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Panel Debug ringan untuk mengetes fitur (uang, upgrade gear, stok, rating, hari, dan speed 3x).
	/// Hanya aktif di Unity Editor dan Android Development Build.
	/// </summary>
	public class KitchenDebugMenuUI : MonoBehaviour
	{
		private CustomerQueueManager _queue;
		private GameDayManager _day;
		private StoreRatingManager _rating;
		private MenuProgressionManager _menu;
		private RiceCookerStation _cooker;
		private KitchenStockManager _stock;
		private PlayerVitals _vitals;

		private GameObject _panelRoot;
		private Text _statusText;
		private Text _speedBtnLabel;

		public static KitchenDebugMenuUI Create(Transform canvas)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
			_queue = FindAnyObjectByType<CustomerQueueManager>();
			_day = FindAnyObjectByType<GameDayManager>();
			_rating = FindAnyObjectByType<StoreRatingManager>();
			_menu = FindAnyObjectByType<MenuProgressionManager>();
			_cooker = FindAnyObjectByType<RiceCookerStation>();
			_stock = FindAnyObjectByType<KitchenStockManager>();
			_vitals = FindAnyObjectByType<PlayerVitals>();

			// Tombol kecil "DBG" di kiri atas agar tidak mengganggu joystick / HUD
			Button toggleBtn = RuntimeUiFactory.CreateButton(
				transform,
				"DebugToggleBtn",
				"DBG",
				new Color(0.55f, 0.18f, 0.68f, 0.9f),
				out Text toggleLabel);

			RuntimeUiFactory.SetRect(
				toggleBtn.GetComponent<RectTransform>(),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(20f, -200f),
				new Vector2(88f, 48f));
			toggleLabel.fontSize = 18;
			toggleBtn.onClick.AddListener(TogglePanel);

			// Panel Debug mengambang
			Image panel = RuntimeUiFactory.CreateImage(
				transform,
				"DebugPanel",
				new Color(0.06f, 0.07f, 0.10f, 0.94f),
				raycastTarget: true);
			_panelRoot = panel.gameObject;

			RuntimeUiFactory.SetRect(
				panel.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(20f, -256f),
				new Vector2(420f, 490f));

			Text header = RuntimeUiFactory.CreateText(
				panel.transform, "Header", "DEBUG MENU (TESTING)", 20, new Color(0.95f, 0.72f, 1f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -10f), new Vector2(-28f, 32f));

			_statusText = RuntimeUiFactory.CreateText(
				panel.transform, "Status", "Siap untuk testing.", 15, new Color(0.72f, 0.95f, 0.78f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(_statusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -44f), new Vector2(-28f, 26f));

			// Baris 1: Uang
			AddBtn(panel.transform, "+Rp 100k", 0, 0, new Color(0.18f, 0.62f, 0.34f), () => AddMoney(100000));
			AddBtn(panel.transform, "+Rp 1 Juta", 1, 0, new Color(0.14f, 0.52f, 0.28f), () => AddMoney(1000000));

			// Baris 2: Upgrade Kompor & Rice Cooker
			AddBtn(panel.transform, "Upg Kompor", 0, 1, new Color(0.88f, 0.52f, 0.16f), () =>
			{
				bool ok = _menu != null && _menu.TryUpgrade();
				LogStatus(ok ? $"Kompor -> Lv {_menu.StoveLevel}" : "Kompor gagal/MAX (cek uang)");
			});
			AddBtn(panel.transform, "Upg Cooker", 1, 1, new Color(0.20f, 0.62f, 0.80f), () =>
			{
				bool ok = _cooker != null && _cooker.TryUpgrade(_queue);
				LogStatus(ok ? $"Rice Cooker -> Lv {_cooker.CookerLevel}" : "Cooker gagal/MAX (cek uang)");
			});

			// Baris 3: Upgrade Chiller & Pantry
			AddBtn(panel.transform, "Upg Chiller", 0, 2, new Color(0.18f, 0.68f, 0.58f), () =>
			{
				bool ok = _stock != null && _stock.TryUpgradeContainer("chiller", _queue);
				LogStatus(ok ? $"Chiller -> Lv {_stock.GetLevel("chiller")}" : "Chiller gagal/MAX (cek uang)");
			});
			AddBtn(panel.transform, "Upg Pantry", 1, 2, new Color(0.58f, 0.44f, 0.28f), () =>
			{
				bool ok = _stock != null && _stock.TryUpgradeContainer("pantry", _queue);
				LogStatus(ok ? $"Pantry -> Lv {_stock.GetLevel("pantry")}" : "Pantry gagal/MAX (cek uang)");
			});

			// Baris 4: Stok & Vitals
			AddBtn(panel.transform, "Stok +5 Semua", 0, 3, new Color(0.26f, 0.54f, 0.72f), RestockAllIngredients);
			AddBtn(panel.transform, "Full Energi", 1, 3, new Color(0.24f, 0.66f, 0.46f), () =>
			{
				_vitals?.StartNewDay();
				LogStatus("Energi & Satiety penuh!");
			});

			// Baris 5: Rating
			AddBtn(panel.transform, "Rating +1.0", 0, 4, new Color(0.84f, 0.68f, 0.16f), () => ChangeRating(1f));
			AddBtn(panel.transform, "Rating -1.0", 1, 4, new Color(0.72f, 0.30f, 0.24f), () => ChangeRating(-1f));

			// Baris 6: Hari & TimeScale
			AddBtn(panel.transform, "Akhiri Hari", 0, 5, new Color(0.68f, 0.26f, 0.32f), () =>
			{
				if (_day == null) return;
				_day.CloseStore();
				_day.EndDay();
				LogStatus($"Hari {_day.DayNumber} diakhiri.");
			});
			_speedBtnLabel = AddBtn(panel.transform, "Speed: 1x", 1, 5, new Color(0.36f, 0.38f, 0.68f), ToggleSpeed);

			// Baris 7: Lanjut hari berikutnya (dari rekap)
			AddBtn(panel.transform, "Next Day", 0, 6, new Color(0.22f, 0.50f, 0.68f), () =>
			{
				_day?.ContinueFromSummary();
				LogStatus(_day != null ? $"Masuk Hari {_day.DayNumber}" : "GameDayManager null");
			});
			AddBtn(panel.transform, "Tutup Debug", 1, 6, new Color(0.32f, 0.34f, 0.38f), () => _panelRoot.SetActive(false));

			_panelRoot.SetActive(false);
		}

		private Text AddBtn(Transform parent, string label, int col, int row, Color color, UnityAction onClick)
		{
			Button btn = RuntimeUiFactory.CreateButton(parent, $"Dbg_{label}", label, color, out Text txt);
			float x = 14f + col * 200f;
			float y = -80f - row * 56f;
			RuntimeUiFactory.SetRect(
				btn.GetComponent<RectTransform>(),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(x, y),
				new Vector2(190f, 48f));
			txt.fontSize = 17;
			btn.onClick.AddListener(onClick);
			return txt;
		}

		private void TogglePanel()
		{
			_panelRoot.SetActive(!_panelRoot.activeSelf);
		}

		private void AddMoney(int amount)
		{
			if (_queue == null) return;
			_queue.SetMoney(_queue.Money + amount);
			LogStatus($"Uang sekarang: Rp {_queue.Money:N0}");
		}

		private void ChangeRating(float delta)
		{
			if (_rating == null) return;
			float next = Mathf.Clamp(_rating.Rating + delta, 0.1f, 10f);
			_rating.SetRating(next);
			LogStatus($"Rating: {_rating.Rating:0.0}/10 ★");
		}

		private void RestockAllIngredients()
		{
			if (_stock == null) return;
			IngredientDefinition[] all = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
			int added = 0;

			for (int i = 0; i < all.Length; i++)
			{
				IngredientDefinition ing = all[i];
				if (ing == null) continue;

				// Coba masukkan ke chiller dulu; jika ditolak/penuh, coba pantry
				if (_stock.TryAdd("chiller", ing, 5) || _stock.TryAdd("pantry", ing, 5))
				{
					added++;
				}
			}

			LogStatus($"Stok +5 ditambahkan ke {added} bahan.");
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