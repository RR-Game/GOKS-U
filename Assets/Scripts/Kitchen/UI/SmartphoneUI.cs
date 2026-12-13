using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// HP Warung smartphone controller. Supports Inspector-wired manual Canvas UI
	/// (Home grid + Atur Dapur, Atur Harga, Upgrade, Stok, Statistik, Bank) as well as
	/// legacy runtime fallback creation.
	/// </summary>
	public class SmartphoneUI : MonoBehaviour
	{
		private const int PriceStep = 500;

		[Serializable]
		public class UpgradeRowBinding
		{
			public Text infoText;
			public Button button;
			public Text buttonLabel;
		}

		private enum PhonePage { Home, AturHarga, Upgrade, Stok, Stat, Bank, Notice }
		private enum PhoneAppTab { Toko, Stat, Bank }
		private enum TokoSubTab { Upgrade, Stok }

		private struct UpgradeRow
		{
			public Text InfoText;
			public Button Button;
			public Text ButtonLabel;
		}

		[Header("Manual Canvas Wiring (HP Warung)")]
		[SerializeField] private Button openPhoneButton;
		[SerializeField] private GameObject phoneOverlay;
		[SerializeField] private Button closeButton;
		[SerializeField] private Text moneyText;

		[Header("Pages & Navigation")]
		[SerializeField] private GameObject homePage;
		[SerializeField] private GameObject subPageContainer;
		[SerializeField] private Text subPageTitleText;
		[SerializeField] private Button backHomeButton;
		[SerializeField] private Button navHomeButton;
		[SerializeField] private Button navHargaButton;
		[SerializeField] private Button navUpgradeButton;
		[SerializeField] private Button navStatButton;

		[Header("Home App Buttons")]
		[SerializeField] private Button appAturDapurButton;
		[SerializeField] private Button appAturHargaButton;
		[SerializeField] private Button appUpgradeButton;
		[SerializeField] private Button appStokButton;
		[SerializeField] private Button appStatButton;
		[SerializeField] private Button appBankButton;

		[Header("Sub-Pages")]
		[SerializeField] private GameObject aturHargaPage;
		[SerializeField] private Transform priceListContainer;
		[SerializeField] private GameObject priceRowTemplate;
		[SerializeField] private Text priceHeaderInfoText;

		[SerializeField] private GameObject upgradePage;
		[SerializeField] private UpgradeRowBinding stoveBinding;
		[SerializeField] private UpgradeRowBinding cookerBinding;
		[SerializeField] private UpgradeRowBinding chillerBinding;
		[SerializeField] private UpgradeRowBinding pantryBinding;

		[SerializeField] private GameObject stokPage;
		[SerializeField] private Text stokSummaryText;

		[SerializeField] private GameObject statPage;
		[SerializeField] private Text statSummaryText;
		[SerializeField] private Text statDayValueText;
		[SerializeField] private Text statRatingValueText;
		[SerializeField] private Text statServedValueText;
		[SerializeField] private Text statLostValueText;
		[SerializeField] private Text statMoneyValueText;

		[SerializeField] private GameObject bankPage;
		[SerializeField] private GameObject noticePage;
		[SerializeField] private Text noticeText;

		private MenuProgressionManager _menu;
		private CustomerQueueManager _queue;
		private RiceCookerStation _riceCooker;
		private KitchenStockManager _stock;
		private GameDayManager _dayManager;
		private StoreRatingManager _rating;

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

		private readonly List<GameObject> _priceRows = new List<GameObject>();
		private bool _isManualCanvas;
		private PhonePage _currentPage = PhonePage.Home;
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

		private void Start()
		{
			if (phoneOverlay != null)
			{
				InitializeManualCanvas();
			}
		}

		private void InitializeManualCanvas()
		{
			_isManualCanvas = true;
			_phoneOverlay = phoneOverlay;
			_moneyText = moneyText;
			_stokSummaryText = stokSummaryText;

			ResolveDependencies();

			if (stoveBinding != null) _stoveRow = new UpgradeRow { InfoText = stoveBinding.infoText, Button = stoveBinding.button, ButtonLabel = stoveBinding.buttonLabel };
			if (cookerBinding != null) _cookerRow = new UpgradeRow { InfoText = cookerBinding.infoText, Button = cookerBinding.button, ButtonLabel = cookerBinding.buttonLabel };
			if (chillerBinding != null) _chillerRow = new UpgradeRow { InfoText = chillerBinding.infoText, Button = chillerBinding.button, ButtonLabel = chillerBinding.buttonLabel };
			if (pantryBinding != null) _pantryRow = new UpgradeRow { InfoText = pantryBinding.infoText, Button = pantryBinding.button, ButtonLabel = pantryBinding.buttonLabel };

			if (priceRowTemplate != null) priceRowTemplate.SetActive(false);

			BindButton(openPhoneButton, TogglePhone);
			BindButton(closeButton, () => SetPhoneOpen(false));
			BindButton(backHomeButton, () => ShowManualPage(PhonePage.Home, "Home"));
			BindButton(navHomeButton, () => ShowManualPage(PhonePage.Home, "Home"));
			BindButton(navHargaButton, () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu"));
			BindButton(navUpgradeButton, () => ShowManualPage(PhonePage.Upgrade, "Upgrade Alat"));
			BindButton(navStatButton, () => ShowManualPage(PhonePage.Stat, "Statistik Warung"));

			BindButton(appAturDapurButton, OpenAturDapurFromPhone);
			BindButton(appAturHargaButton, () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu"));
			BindButton(appUpgradeButton, () => ShowManualPage(PhonePage.Upgrade, "Upgrade Alat"));
			BindButton(appStokButton, () => ShowManualPage(PhonePage.Stok, "Stok Bahan"));
			BindButton(appStatButton, () => ShowManualPage(PhonePage.Stat, "Statistik Warung"));
			BindButton(appBankButton, () => ShowManualPage(PhonePage.Bank, "Bank & Pinjaman"));

			BindButton(stoveBinding?.button, () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Stove,
				_menu != null ? _menu.StoveLevel + 1 : 1,
				() => _menu != null && _menu.TryUpgrade()));

			BindButton(cookerBinding?.button, () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.RiceCooker,
				_riceCooker != null ? _riceCooker.CookerLevel + 1 : 1,
				() => _riceCooker != null && _riceCooker.TryUpgrade(_queue)));

			BindButton(chillerBinding?.button, () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Chiller,
				_stock != null ? _stock.GetLevel("chiller") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("chiller", _queue)));

			BindButton(pantryBinding?.button, () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Pantry,
				_stock != null ? _stock.GetLevel("pantry") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("pantry", _queue)));

			SubscribeEvents();
			SetPhoneOpen(false);
			ShowManualPage(PhonePage.Home, "Home");
			Refresh();
		}

		private static void BindButton(Button btn, UnityAction action)
		{
			if (btn == null || action == null) return;
			btn.onClick.RemoveAllListeners();
			btn.onClick.AddListener(action);
		}

		private void ResolveDependencies()
		{
			_queue ??= FindAnyObjectByType<CustomerQueueManager>();
			_dayManager ??= FindAnyObjectByType<GameDayManager>();
			_menu ??= FindAnyObjectByType<MenuProgressionManager>();

			if (_menu == null && _queue != null)
			{
				GameObject host = _dayManager != null ? _dayManager.gameObject : _queue.gameObject;
				_menu = host.AddComponent<MenuProgressionManager>();
				_menu.Configure(_queue, _queue.MenuRecipes);
			}

			_riceCooker ??= FindAnyObjectByType<RiceCookerStation>();
			_stock ??= FindAnyObjectByType<KitchenStockManager>();
			_rating ??= FindAnyObjectByType<StoreRatingManager>();

			if (_isManualCanvas)
			{
				UnsubscribeEvents();
				SubscribeEvents();
			}
		}

		private void SetPhoneOpen(bool open)
		{
			if (_phoneOverlay == null) return;
			_phoneOverlay.SetActive(open);
			if (open)
			{
				ShowManualPage(PhonePage.Home, "Home");
				Refresh();
			}
		}

		private void OpenAturDapurFromPhone()
		{
			ResolveDependencies();
			if (_dayManager != null && _dayManager.IsStoreOpen)
			{
				if (noticeText != null)
				{
					noticeText.text = "Tutup warung terlebih dahulu sebelum menata ulang peralatan dapur.";
				}
				ShowManualPage(PhonePage.Notice, "Atur Dapur");
				return;
			}

			SetPhoneOpen(false);
			KitchenEditModeController.Instance?.SetEditMode(true);
		}

		private void ShowManualPage(PhonePage page, string title)
		{
			_currentPage = page;
			bool isHome = page == PhonePage.Home;

			if (homePage != null) homePage.SetActive(isHome);
			if (subPageContainer != null) subPageContainer.SetActive(!isHome);
			if (subPageTitleText != null) subPageTitleText.text = title;

			if (aturHargaPage != null) aturHargaPage.SetActive(page == PhonePage.AturHarga);
			if (upgradePage != null) upgradePage.SetActive(page == PhonePage.Upgrade);
			if (stokPage != null) stokPage.SetActive(page == PhonePage.Stok);
			if (statPage != null) statPage.SetActive(page == PhonePage.Stat);
			if (bankPage != null) bankPage.SetActive(page == PhonePage.Bank);
			if (noticePage != null) noticePage.SetActive(page == PhonePage.Notice);

			Refresh();
		}

		private void Build(MenuProgressionManager menu, CustomerQueueManager queue)
		{
			_menu = menu;
			_queue = queue;
			ResolveDependencies();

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

			RectTransform body = RuntimeUiFactory.CreateRect(frame.transform, "Body");
			body.anchorMin = Vector2.zero;
			body.anchorMax = Vector2.one;
			body.offsetMin = new Vector2(18f, 88f);
			body.offsetMax = new Vector2(-18f, -72f);

			BuildTokoPage(body);
			_statPage = BuildPlaceholderPage(body, "StatPage", "STATISTIK KIOS\n(Segera Hadir)");
			_bankPage = BuildPlaceholderPage(body, "BankPage", "BANK & KEUANGAN\n(Segera Hadir)");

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

			Button btnUpgrade = RuntimeUiFactory.CreateButton(page, "SubUpgrade", "UPGRADE GEAR", new Color(0.88f, 0.54f, 0.16f), out Text l1);
			RuntimeUiFactory.SetRect(btnUpgrade.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(-6f, 48f));
			l1.fontSize = 19;
			btnUpgrade.onClick.AddListener(() => SwitchTokoSub(TokoSubTab.Upgrade));

			Button btnStok = RuntimeUiFactory.CreateButton(page, "SubStok", "STOK BARANG", new Color(0.20f, 0.62f, 0.78f), out Text l2);
			RuntimeUiFactory.SetRect(btnStok.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-6f, 48f));
			l2.fontSize = 19;
			btnStok.onClick.AddListener(() => SwitchTokoSub(TokoSubTab.Stok));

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
			if (_phoneOverlay == null) return;
			bool next = !_phoneOverlay.activeSelf;
			if (_isManualCanvas) SetPhoneOpen(next);
			else
			{
				_phoneOverlay.SetActive(next);
				if (next) Refresh();
			}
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
			UnsubscribeEvents();
		}

		private void UnsubscribeEvents()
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

			if (grid != null && eq != null && !grid.CanExpandForUpgrade(eq, nextLevel))
			{
				_phoneOverlay.SetActive(false);
				KitchenEditModeController.Instance?.NotifyInsufficientSpaceAndEdit(eq);
				return;
			}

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
			ResolveDependencies();

			if (_moneyText != null && _queue != null)
			{
				_moneyText.text = $"Kas: Rp {_queue.Money:N0}";
			}

			if (_menu != null)
			{
				ApplyRow(_stoveRow,
					$"KOMPOR WOK LV {_menu.StoveLevel}\nMenu: {_menu.UnlockedMenuSummary}",
					_menu.IsMaxLevel, _menu.NextUpgradeCost);
			}

			if (_riceCooker != null)
			{
				ApplyRow(_cookerRow,
					$"RICE COOKER LV {_riceCooker.CookerLevel}\nKapasitas: {_riceCooker.MaxCapacityKg} kg ({_riceCooker.MaxCapacityKg * _riceCooker.PortionsPerKg} nasi)",
					_riceCooker.IsMaxLevel, _riceCooker.NextUpgradeCost);
			}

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

			if (_isManualCanvas)
			{
				if (_currentPage == PhonePage.AturHarga) RefreshPriceRows();
				if (_currentPage == PhonePage.Stat) RefreshStatText();
			}
		}

		private void RefreshPriceRows()
		{
			ResolveDependencies();

			for (int i = 0; i < _priceRows.Count; i++)
			{
				if (_priceRows[i] != null) Destroy(_priceRows[i]);
			}
			_priceRows.Clear();

			var qSys = CookingQualitySystem.Instance;
			if (priceHeaderInfoText != null)
			{
				if (qSys != null)
				{
					string expTxt = qSys.IsMaxLevel ? "MAX" : $"EXP {qSys.CurrentExp}/{qSys.ExpNeeded}";
					priceHeaderInfoText.text = $"Skill Masak Lv.{qSys.SkillLevel} ({expTxt})";
				}
				else
				{
					priceHeaderInfoText.text = "Atur harga jual menu yang sudah terbuka";
				}
			}

			if (priceListContainer == null || priceRowTemplate == null) return;

			RecipeDefinition[] recipes = _menu != null
				? _menu.GetUnlockedRecipes()
				: (_queue != null ? _queue.MenuRecipes : null);
			if (recipes == null) return;

			for (int i = 0; i < recipes.Length; i++)
			{
				RecipeDefinition recipe = recipes[i];
				if (recipe == null) continue;

				GameObject row = Instantiate(priceRowTemplate, priceListContainer);
				row.name = $"PriceRow_{recipe.RecipeId}";
				row.SetActive(true);
				_priceRows.Add(row);

				int currentPrice = qSys != null ? qSys.GetMenuPrice(recipe.RecipeId, recipe.SellPrice) : recipe.SellPrice;
				Color statusCol = new Color(0.46f, 0.31f, 0.20f);
				string statusTxt = qSys != null
					? qSys.GetPriceStatusLabel(recipe, out statusCol)
					: $"Wajar: Rp {recipe.SellPrice:N0}";

				Image iconImg = row.transform.Find("Icon")?.GetComponent<Image>();
				if (iconImg != null)
				{
					iconImg.sprite = recipe.Icon != null ? recipe.Icon : RuntimeUiFactory.WhiteSprite;
					iconImg.color = recipe.Icon != null ? Color.white : recipe.DishColor;
					iconImg.preserveAspect = recipe.Icon != null;
				}

				Text nameTxt = row.transform.Find("NameText")?.GetComponent<Text>();
				if (nameTxt != null)
				{
					nameTxt.text = $"{recipe.DisplayName}\n{statusTxt}";
				}

				Text priceTxt = row.transform.Find("PriceText")?.GetComponent<Text>();
				if (priceTxt != null)
				{
					priceTxt.text = $"Rp {currentPrice:N0}";
				}

				RecipeDefinition captured = recipe;
				Button minusBtn = row.transform.Find("MinusBtn")?.GetComponent<Button>();
				Button plusBtn = row.transform.Find("PlusBtn")?.GetComponent<Button>();
				BindButton(minusBtn, () => AdjustPrice(captured, -PriceStep));
				BindButton(plusBtn, () => AdjustPrice(captured, +PriceStep));
			}

			if (priceListContainer is RectTransform listRt)
			{
				LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
			}
		}

		private void AdjustPrice(RecipeDefinition recipe, int delta)
		{
			var qSys = CookingQualitySystem.Instance;
			if (qSys == null || recipe == null) return;
			int cur = qSys.GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			qSys.SetMenuPrice(recipe.RecipeId, cur + delta);
			RefreshPriceRows();
		}

		private void RefreshStatText()
		{
			string ratingStr = _rating != null ? $"{_rating.Rating:F1} / 10" : "-";
			int served = _queue != null ? _queue.ServedCount : 0;
			int lost = _queue != null ? _queue.LostCount : 0;
			int money = _queue != null ? _queue.Money : 0;
			int day = _dayManager != null ? _dayManager.DayNumber : 1;

			if (statDayValueText != null) statDayValueText.text = $"Hari ke-{day}";
			if (statRatingValueText != null) statRatingValueText.text = ratingStr;
			if (statServedValueText != null) statServedValueText.text = $"{served} orang";
			if (statLostValueText != null) statLostValueText.text = $"{lost} orang";
			if (statMoneyValueText != null) statMoneyValueText.text = $"Rp {money:N0}";

			if (statSummaryText != null)
			{
				statSummaryText.text =
					$"Hari Operasional   : Hari ke-{day}\n" +
					$"Rating Warung      : {ratingStr}\n" +
					$"Pelanggan Terlayani: {served} orang\n" +
					$"Pelanggan Pergi    : {lost} orang\n" +
					$"Total Kas          : Rp {money:N0}";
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
