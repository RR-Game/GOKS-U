using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// UI Smartphone modular untuk Android.
	/// Memiliki tombol buka HP di HUD, tab bawah (TOKO, STAT, BANK),
	/// cek stok Chiller/Pantry, dan upgrade 4 gear dengan validasi ruang KitchenGridManager.
	/// </summary>
	public class SmartphoneUI : MonoBehaviour
	{
		private enum PhoneAppTab { Toko, Stat, Bank }
		private enum TokoSubTab { Upgrade, Stok }

		private struct UpgradeRow
		{
			public Text InfoText;
			public Button Button;
			public Text ButtonLabel;
		}

		private MenuProgressionManager _menu;
		private CustomerQueueManager _queue;
		private RiceCookerStation _riceCooker;
		private KitchenStockManager _stock;

		private GameObject _phoneOverlay;
		private Text _moneyText;
		private GameObject _tokoPage;
		private GameObject _statPage;
		private GameObject _bankPage;
		private GameObject _upgradeContainer;
		private GameObject _stokContainer;
		private Text _stokSummaryText;

		private UpgradeRow _stoveRow;
		private UpgradeRow _cookerRow;
		private UpgradeRow _chillerRow;
		private UpgradeRow _pantryRow;

		private PhoneAppTab _activeApp = PhoneAppTab.Toko;
		private TokoSubTab _activeTokoSub = TokoSubTab.Upgrade;

		public static SmartphoneUI Create(
			Transform canvas,
			MenuProgressionManager menu,
			CustomerQueueManager queue)
		{
			GameObject root = new GameObject("SmartphoneUI", typeof(RectTransform));
			root.transform.SetParent(canvas, false);
			RuntimeUiFactory.Stretch(root.GetComponent<RectTransform>());

			SmartphoneUI ui = root.AddComponent<SmartphoneUI>();
			ui.Build(menu, queue);
			return ui;
		}

		private void Build(MenuProgressionManager menu, CustomerQueueManager queue)
		{
			_menu = menu;
			_queue = queue;
			_riceCooker = FindAnyObjectByType<RiceCookerStation>();
			_stock = FindAnyObjectByType<KitchenStockManager>();

			// 1. Tombol buka HP di HUD kanan atas
			Button openBtn = RuntimeUiFactory.CreateButton(
				transform,
				"OpenPhoneButton",
				"HP\nTOKO",
				new Color(0.16f, 0.56f, 0.88f, 0.95f),
				out Text openLabel);

			RuntimeUiFactory.SetRect(
				openBtn.GetComponent<RectTransform>(),
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(-36f, -444f),
				new Vector2(140f, 92f));
			openLabel.fontSize = 22;
			openBtn.onClick.AddListener(TogglePhone);

			// 2. Overlay gelap + Frame HP di tengah layar
			Image dimmer = RuntimeUiFactory.CreateImage(
				transform,
				"PhoneOverlay",
				new Color(0f, 0f, 0f, 0.55f),
				raycastTarget: true);
			_phoneOverlay = dimmer.gameObject;

			Image frame = RuntimeUiFactory.CreateImage(
				_phoneOverlay.transform,
				"PhoneFrame",
				new Color(0.08f, 0.10f, 0.14f, 0.97f),
				raycastTarget: true);

			RuntimeUiFactory.SetRect(
				frame.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(540f, 760f));

			// Header HP: Judul, Saldo, Tombol Tutup
			Text title = RuntimeUiFactory.CreateText(
				frame.transform, "HeaderTitle", "HP WARUNG", 26, Color.white, TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(220f, 40f));

			_moneyText = RuntimeUiFactory.CreateText(
				frame.transform, "MoneyText", "Rp 0", 22, new Color(0.45f, 0.95f, 0.55f), TextAnchor.MiddleRight);
			RuntimeUiFactory.SetRect(_moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -16f), new Vector2(220f, 40f));

			Button closeBtn = RuntimeUiFactory.CreateButton(
				frame.transform, "CloseBtn", "X", new Color(0.82f, 0.24f, 0.24f, 0.95f), out _);
			RuntimeUiFactory.SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -14f), new Vector2(54f, 44f));
			closeBtn.onClick.AddListener(() => _phoneOverlay.SetActive(false));

			// Area Konten Tengah
			RectTransform body = RuntimeUiFactory.CreateRect(frame.transform, "Body");
			body.anchorMin = Vector2.zero;
			body.anchorMax = Vector2.one;
			body.offsetMin = new Vector2(18f, 88f);
			body.offsetMax = new Vector2(-18f, -72f);

			BuildTokoPage(body);
			_statPage = BuildPlaceholderPage(body, "StatPage", "STATISTIK KIOS\n(Segera Hadir)");
			_bankPage = BuildPlaceholderPage(body, "BankPage", "BANK & KEUANGAN\n(Segera Hadir)");

			// Bottom Navigation Bar HP (TOKO | STAT | BANK)
			BuildBottomTab(frame.transform, "TabToko", "TOKO", 0, () => SwitchApp(PhoneAppTab.Toko));
			BuildBottomTab(frame.transform, "TabStat", "STAT", 1, () => SwitchApp(PhoneAppTab.Stat));
			BuildBottomTab(frame.transform, "TabBank", "BANK", 2, () => SwitchApp(PhoneAppTab.Bank));

			SubscribeEvents();
			_phoneOverlay.SetActive(false);
			SwitchApp(PhoneAppTab.Toko);
			Refresh();
		}

		private void BuildTokoPage(Transform parent)
		{
			RectTransform page = RuntimeUiFactory.CreateRect(parent, "TokoPage");
			RuntimeUiFactory.Stretch(page);
			_tokoPage = page.gameObject;

			// Sub-tab: UPGRADE GEAR | STOK BARANG
			Button btnUpgrade = RuntimeUiFactory.CreateButton(page, "SubUpgrade", "UPGRADE GEAR", new Color(0.88f, 0.54f, 0.16f), out Text l1);
			RuntimeUiFactory.SetRect(btnUpgrade.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(-6f, 48f));
			l1.fontSize = 19;
			btnUpgrade.onClick.AddListener(() => SwitchTokoSub(TokoSubTab.Upgrade));

			Button btnStok = RuntimeUiFactory.CreateButton(page, "SubStok", "STOK BARANG", new Color(0.20f, 0.62f, 0.78f), out Text l2);
			RuntimeUiFactory.SetRect(btnStok.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-6f, 48f));
			l2.fontSize = 19;
			btnStok.onClick.AddListener(() => SwitchTokoSub(TokoSubTab.Stok));

			// Container Upgrade (4 Gear: Kompor, Rice Cooker, Chiller, Pantry) dengan cek ruang grid
			RectTransform upg = RuntimeUiFactory.CreateRect(page, "UpgradeContainer");
			upg.anchorMin = Vector2.zero; upg.anchorMax = Vector2.one;
			upg.offsetMin = Vector2.zero; upg.offsetMax = new Vector2(0f, -60f);
			_upgradeContainer = upg.gameObject;

			_stoveRow = CreateUpgradeRow(upg, "StoveRow", 0f, new Color(0.92f, 0.56f, 0.18f),
			() => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Stove,
				_menu != null ? _menu.StoveLevel + 1 : 1,
				() => _menu != null && _menu.TryUpgrade()));

			_cookerRow = CreateUpgradeRow(upg, "CookerRow", -126f, new Color(0.22f, 0.68f, 0.85f),
			() => TryUpgradeWithGridCheck(
				EquipmentVisualSource.RiceCooker,
				_riceCooker != null ? _riceCooker.CookerLevel + 1 : 1,
				() => _riceCooker != null && _riceCooker.TryUpgrade(_queue)));

			_chillerRow = CreateUpgradeRow(upg, "ChillerRow", -252f, new Color(0.20f, 0.72f, 0.62f),
			() => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Chiller,
				_stock != null ? _stock.GetLevel("chiller") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("chiller", _queue)));

			_pantryRow = CreateUpgradeRow(upg, "PantryRow", -378f, new Color(0.62f, 0.48f, 0.30f),
			() => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Pantry,
				_stock != null ? _stock.GetLevel("pantry") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("pantry", _queue)));

			// Container Cek Stok Barang (Chiller & Pantry)
			RectTransform stk = RuntimeUiFactory.CreateRect(page, "StokContainer");
			stk.anchorMin = Vector2.zero; stk.anchorMax = Vector2.one;
			stk.offsetMin = Vector2.zero; stk.offsetMax = new Vector2(0f, -60f);
			_stokContainer = stk.gameObject;

			Image bg = RuntimeUiFactory.CreateImage(stk, "StokBg", new Color(0.13f, 0.16f, 0.22f, 0.9f));
			_stokSummaryText = RuntimeUiFactory.CreateText(bg.transform, "StokText", "-", 20, Color.white, TextAnchor.UpperLeft);
			RuntimeUiFactory.Stretch(_stokSummaryText.rectTransform, 16f);
			_stokSummaryText.horizontalOverflow = HorizontalWrapMode.Wrap;
			_stokSummaryText.verticalOverflow = VerticalWrapMode.Overflow;

			SwitchTokoSub(TokoSubTab.Upgrade);
		}

		private UpgradeRow CreateUpgradeRow(Transform parent, string name, float yPos, Color btnColor, UnityAction onClick)
		{
			Image card = RuntimeUiFactory.CreateImage(parent, name, new Color(0.14f, 0.17f, 0.23f, 0.92f));
			RuntimeUiFactory.SetRect(card.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(0f, 114f));

			Text info = RuntimeUiFactory.CreateText(card.transform, "Info", "-", 18, Color.white, TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(info.rectTransform, new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(-14f, -12f));
			info.horizontalOverflow = HorizontalWrapMode.Wrap;

			Button btn = RuntimeUiFactory.CreateButton(card.transform, "Btn", "UPGRADE", btnColor, out Text btnLabel);
			RuntimeUiFactory.SetRect(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(174f, 76f));
			btnLabel.fontSize = 18;
			btn.onClick.AddListener(onClick);

			return new UpgradeRow { InfoText = info, Button = btn, ButtonLabel = btnLabel };
		}

		private GameObject BuildPlaceholderPage(Transform parent, string name, string message)
		{
			Image bg = RuntimeUiFactory.CreateImage(parent, name, new Color(0.12f, 0.15f, 0.20f, 0.85f));
			RuntimeUiFactory.CreateText(bg.transform, "Msg", message, 24, new Color(0.75f, 0.82f, 0.90f));
			return bg.gameObject;
		}

		private void BuildBottomTab(Transform parent, string name, string label, int index, UnityAction onClick)
		{
			float w = 1f / 3f;
			Button btn = RuntimeUiFactory.CreateButton(parent, name, label, new Color(0.16f, 0.20f, 0.28f), out Text txt);
			RectTransform rt = btn.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(index * w, 0f);
			rt.anchorMax = new Vector2((index + 1) * w, 0f);
			rt.pivot = new Vector2(0.5f, 0f);
			rt.offsetMin = new Vector2(6f, 12f);
			rt.offsetMax = new Vector2(-6f, 74f);
			txt.fontSize = 20;
			btn.onClick.AddListener(onClick);
		}

		private void TogglePhone()
		{
			bool next = !_phoneOverlay.activeSelf;
			_phoneOverlay.SetActive(next);
			if (next) Refresh();
		}

		private void SwitchApp(PhoneAppTab tab)
		{
			_activeApp = tab;
			_tokoPage.SetActive(tab == PhoneAppTab.Toko);
			_statPage.SetActive(tab == PhoneAppTab.Stat);
			_bankPage.SetActive(tab == PhoneAppTab.Bank);
			Refresh();
		}

		private void SwitchTokoSub(TokoSubTab sub)
		{
			_activeTokoSub = sub;
			_upgradeContainer.SetActive(sub == TokoSubTab.Upgrade);
			_stokContainer.SetActive(sub == TokoSubTab.Stok);
			Refresh();
		}

		private void SubscribeEvents()
		{
			if (_menu != null) _menu.OnMenuChanged += Refresh;
			if (_queue != null) _queue.OnStatsChanged += Refresh;
			if (_riceCooker != null) _riceCooker.OnCookerChanged += Refresh;
			if (_stock != null) _stock.OnStockChanged += Refresh;
		}

		private void OnDestroy()
		{
			if (_menu != null) _menu.OnMenuChanged -= Refresh;
			if (_queue != null) _queue.OnStatsChanged -= Refresh;
			if (_riceCooker != null) _riceCooker.OnCookerChanged -= Refresh;
			if (_stock != null) _stock.OnStockChanged -= Refresh;
		}

		private void TryUpgradeWithGridCheck(
			EquipmentVisualSource source,
			int nextLevel,
			Func<bool> executeUpgrade)
		{
			KitchenGridManager grid = FindAnyObjectByType<KitchenGridManager>();
			PlaceableEquipment eq = FindPlaceableBySource(source);

			// Cek ruang grid terlebih dahulu sebelum uang dipotong & level naik
			if (grid != null && eq != null && !grid.CanExpandForUpgrade(eq, nextLevel))
			{
				_phoneOverlay.SetActive(false);
				KitchenEditModeController.Instance?.NotifyInsufficientSpaceAndEdit(eq);
				return;
			}

			// Jika ruang cukup, jalankan upgrade lalu perbarui tile grid & BoxCollider
			if (executeUpgrade != null && executeUpgrade())
			{
				eq?.RefreshAfterUpgrade();
				Refresh();
			}
		}

		private static PlaceableEquipment FindPlaceableBySource(EquipmentVisualSource source)
		{
			PlaceableEquipment[] all = FindObjectsByType<PlaceableEquipment>(FindObjectsSortMode.None);
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] != null && all[i].EquipmentSource == source)
				{
					return all[i];
				}
			}

			return null;
		}

		private void Refresh()
		{
			if (_moneyText != null && _queue != null)
			{
				_moneyText.text = $"Rp {_queue.Money:N0}";
			}

			// 1. Kompor Wok
			if (_menu != null)
			{
				ApplyRow(_stoveRow,
					$"KOMPOR WOK LV {_menu.StoveLevel}\nMenu: {_menu.UnlockedMenuSummary}",
					_menu.IsMaxLevel, _menu.NextUpgradeCost);
			}

			// 2. Rice Cooker
			if (_riceCooker != null)
			{
				ApplyRow(_cookerRow,
					$"RICE COOKER LV {_riceCooker.CookerLevel}\nKapasitas: {_riceCooker.MaxCapacityKg} kg ({_riceCooker.MaxCapacityKg * _riceCooker.PortionsPerKg} nasi)",
					_riceCooker.IsMaxLevel, _riceCooker.NextUpgradeCost);
			}

			// 3. Chiller & 4. Pantry
			if (_stock != null)
			{
				var chiller = _stock.GetContainer("chiller");
				if (chiller != null)
				{
					int slowPct = Mathf.RoundToInt((1f - chiller.CurrentFreshnessMultiplier) * 100f);
					ApplyRow(_chillerRow,
						$"CHILLER LV {chiller.level}\nSlot: {_stock.GetUsedSlots("chiller")}/{chiller.capacitySlots} | Awet +{slowPct}%",
						chiller.IsMaxLevel, chiller.NextUpgradeCost);
				}

				var pantry = _stock.GetContainer("pantry");
				if (pantry != null)
				{
					ApplyRow(_pantryRow,
						$"PANTRY LV {pantry.level}\nSlot Bahan Kering: {_stock.GetUsedSlots("pantry")}/{pantry.capacitySlots}",
						pantry.IsMaxLevel, pantry.NextUpgradeCost);
				}

				RefreshStockText();
			}
		}

		private void ApplyRow(UpgradeRow row, string info, bool isMax, int cost)
		{
			if (row.InfoText != null) row.InfoText.text = info;
			if (row.Button == null || row.ButtonLabel == null) return;

			if (isMax)
			{
				row.Button.interactable = false;
				row.ButtonLabel.text = "MAX\nLEVEL";
				return;
			}

			bool affordable = _queue == null || _queue.Money >= cost;
			row.Button.interactable = affordable;
			row.ButtonLabel.text = $"UPGRADE\nRp {cost:N0}";
		}

		private void RefreshStockText()
		{
			if (_stokSummaryText == null || _stock == null) return;

			StringBuilder sb = new StringBuilder();
			AppendContainerStock(sb, "chiller", "STOK CHILLER");
			sb.AppendLine();
			AppendContainerStock(sb, "pantry", "STOK PANTRY");
			_stokSummaryText.text = sb.ToString();
		}

		private void AppendContainerStock(StringBuilder sb, string containerId, string title)
		{
			sb.AppendLine($"=== {title} ({_stock.GetUsedSlots(containerId)}/{_stock.GetCapacity(containerId)}) ===");
			var map = _stock.GetRawStockMap(containerId);
			if (map == null || map.Count == 0)
			{
				sb.AppendLine("  (Kosong)");
				return;
			}

			foreach (KeyValuePair<string, int> kv in map)
			{
				sb.AppendLine($"  • {kv.Key} : {kv.Value}");
			}
		}
	}
}