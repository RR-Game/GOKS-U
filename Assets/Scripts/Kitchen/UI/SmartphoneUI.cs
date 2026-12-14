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

		private enum PhonePage { Home, AturHarga, Upgrade, Stok, Resep, Stat, Bank, Notice }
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
		[SerializeField] private Button appResepButton;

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
		[SerializeField] private Text stokChillerCapValueText;
		[SerializeField] private Image stokChillerCapFillImage;
		[SerializeField] private Text stokPantryCapValueText;
		[SerializeField] private Image stokPantryCapFillImage;
		[SerializeField] private Button stokFilterAllButton;
		[SerializeField] private Button stokFilterChillerButton;
		[SerializeField] private Button stokFilterPantryButton;
		[SerializeField] private Text stokFilterAllLabel;
		[SerializeField] private Text stokFilterChillerLabel;
		[SerializeField] private Text stokFilterPantryLabel;
		[SerializeField] private Transform stokListContainer;
		[SerializeField] private GameObject stokRowTemplate;
		[SerializeField] private Text stokEmptyText;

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

		[Header("Resep & Toggle Jual")]
		[SerializeField] private GameObject resepPage;
		[SerializeField] private GameObject resepListView;
		[SerializeField] private Text resepUnlockedCountText;
		[SerializeField] private Transform resepListContainer;
		[SerializeField] private GameObject resepSectionHeaderTemplate;
		[SerializeField] private GameObject resepRowTemplate;
		[SerializeField] private GameObject resepDetailView;
		[SerializeField] private Button resepBackToListButton;
		[SerializeField] private Image resepDetailIcon;
		[SerializeField] private Text resepDetailNameText;
		[SerializeField] private Image resepDetailStatusBadge;
		[SerializeField] private Text resepDetailStatusText;
		[SerializeField] private Text resepDetailPriceChipText;
		[SerializeField] private Text resepDetailCookChipText;
		[SerializeField] private Image resepComboIng1Icon;
		[SerializeField] private Text resepComboIng1Text;
		[SerializeField] private Image resepComboIng2Icon;
		[SerializeField] private Text resepComboIng2Text;
		[SerializeField] private Image resepComboResultIcon;
		[SerializeField] private Text resepComboResultText;
		[SerializeField] private Text resepDetailIngredientsText;
		[SerializeField] private Text resepDetailCookPriceText;
		[SerializeField] private Text resepDetailUnlockText;
		[SerializeField] private Button resepSellToggleButton;
		[SerializeField] private Text resepSellToggleLabel;
		[SerializeField] private Text resepDetailNoticeText;

		[Header("Fallback Catalogs (Outside Kios)")]
		[SerializeField] private RecipeDefinition[] fallbackRecipes;
		[SerializeField] private IngredientDefinition[] fallbackIngredients;
		[SerializeField] private ShopCatalogDefinition[] fallbackShopCatalogs;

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
		private readonly List<GameObject> _stockRows = new List<GameObject>();
		private readonly List<GameObject> _resepRows = new List<GameObject>();
		private Dictionary<string, IngredientDefinition> _ingredientCache;
		private Dictionary<(string ingredientId, int grade), int> _shopPriceLookup;
		private bool _suppressSessionRefresh;
		private string _activeStockFilter = "all";
		private RecipeDefinition _selectedRecipe;
		private bool _isManualCanvas;
		private PhonePage _currentPage = PhonePage.Home;
		private PhoneAppTab _activeApp = PhoneAppTab.Toko;
		private TokoSubTab _activeTokoSub = TokoSubTab.Upgrade;

		private bool IsInsideKios => FindAnyObjectByType<KitchenEditModeController>() != null;

		public void BindOpenPhoneButton(Button btn)
		{
			if (btn == null) return;
			openPhoneButton = btn;
			BindButton(openPhoneButton, TogglePhone);
		}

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

		private void Awake()
		{
			if (phoneOverlay != null)
			{
				InitializeManualCanvas();
			}
		}

		private void Start()
		{
			if (phoneOverlay != null && !_isManualCanvas)
			{
				InitializeManualCanvas();
			}
		}

		private void InitializeManualCanvas()
		{
			if (_isManualCanvas) return;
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
			if (stokRowTemplate != null) stokRowTemplate.SetActive(false);
			if (resepSectionHeaderTemplate != null) resepSectionHeaderTemplate.SetActive(false);
			if (resepRowTemplate != null) resepRowTemplate.SetActive(false);

			BindButton(openPhoneButton, TogglePhone);
			BindButton(closeButton, () =>
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				SetPhoneOpen(false);
			});
			BindButton(backHomeButton, HandleBackButtonClicked);
			BindButton(navHomeButton, () => ShowManualPage(PhonePage.Home, "Home"));
			BindButton(navHargaButton, () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu"));
			BindButton(navUpgradeButton, OpenUpgradeFromPhone);
			BindButton(navStatButton, () => ShowManualPage(PhonePage.Stat, "Statistik Warung"));

			BindButton(appAturDapurButton, OpenAturDapurFromPhone);
			BindButton(appAturHargaButton, () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu"));
			BindButton(appUpgradeButton, OpenUpgradeFromPhone);
			BindButton(appStokButton, () => ShowManualPage(PhonePage.Stok, "Stok Bahan"));
			BindButton(appStatButton, () => ShowManualPage(PhonePage.Stat, "Statistik Warung"));
			BindButton(appBankButton, () => ShowManualPage(PhonePage.Bank, "Bank & Pinjaman"));
			BindButton(appResepButton, () => ShowManualPage(PhonePage.Resep, "Buku Resep"));
			BindButton(stokFilterAllButton, () => { AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick); SwitchStockFilter("all"); });
			BindButton(stokFilterChillerButton, () => { AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick); SwitchStockFilter("chiller"); });
			BindButton(stokFilterPantryButton, () => { AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick); SwitchStockFilter("pantry"); });
			BindButton(resepBackToListButton, ShowResepList);
			BindButton(resepSellToggleButton, HandleToggleSelectedRecipeSell);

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
			RefreshKiosOnlyButtonStates();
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
			if (open)
			{
				transform.SetAsLastSibling();
			}
			_phoneOverlay.SetActive(open);
			if (open)
			{
				ShowManualPage(PhonePage.Home, "Home");
				Refresh();
			}
		}

		private void OpenAturDapurFromPhone()
		{
			if (!IsInsideKios)
			{
				ShowOutsideKiosNotice("Atur Dapur");
				return;
			}

			ResolveDependencies();
			if (_dayManager != null && _dayManager.IsStoreOpen)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				if (noticeText != null)
				{
					noticeText.text = "Tutup warung terlebih dahulu sebelum menata ulang peralatan dapur.";
				}
				ShowManualPage(PhonePage.Notice, "Atur Dapur");
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			SetPhoneOpen(false);
			KitchenEditModeController.Instance?.SetEditMode(true);
		}

		private void OpenUpgradeFromPhone()
		{
			if (!IsInsideKios)
			{
				ShowOutsideKiosNotice("Upgrade Alat");
				return;
			}

			ShowManualPage(PhonePage.Upgrade, "Upgrade Alat");
		}

		private void ShowOutsideKiosNotice(string featureTitle)
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			if (noticeText != null)
			{
				noticeText.text = "Fitur ini hanya bisa digunakan di dalam Kios.";
			}
			ShowManualPage(PhonePage.Notice, featureTitle);
		}

		private void RefreshKiosOnlyButtonStates()
		{
			bool insideKios = IsInsideKios;
			SetDimmedButtonState(appAturDapurButton, insideKios);
			SetDimmedButtonState(appUpgradeButton, insideKios);
			SetDimmedButtonState(navUpgradeButton, insideKios);
		}

		private static void SetDimmedButtonState(Button btn, bool active)
		{
			if (btn == null) return;
			CanvasGroup cg = btn.GetComponent<CanvasGroup>();
			if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
			cg.alpha = active ? 1f : 0.45f;
		}

		private void ShowManualPage(PhonePage page, string title)
		{
			if (_phoneOverlay != null && _phoneOverlay.activeSelf && page != _currentPage)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiPageFlip);
			}
			_currentPage = page;
			bool isHome = page == PhonePage.Home;

			if (homePage != null) homePage.SetActive(isHome);
			if (subPageContainer != null) subPageContainer.SetActive(!isHome);
			if (subPageTitleText != null) subPageTitleText.text = title;

			if (aturHargaPage != null) aturHargaPage.SetActive(page == PhonePage.AturHarga);
			if (upgradePage != null) upgradePage.SetActive(page == PhonePage.Upgrade);
			if (stokPage != null) stokPage.SetActive(page == PhonePage.Stok);
			if (resepPage != null) resepPage.SetActive(page == PhonePage.Resep);
			if (statPage != null) statPage.SetActive(page == PhonePage.Stat);
			if (bankPage != null) bankPage.SetActive(page == PhonePage.Bank);
			if (noticePage != null) noticePage.SetActive(page == PhonePage.Notice);

			if (page == PhonePage.Resep)
			{
				_selectedRecipe = null;
				if (resepDetailNoticeText != null) resepDetailNoticeText.gameObject.SetActive(false);
			}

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

		public void TogglePhone()
		{
			if (_phoneOverlay == null) return;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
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
			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= HandleSessionDataChanged;
				GameSessionManager.Instance.OnSessionDataChanged += HandleSessionDataChanged;
			}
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
			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= HandleSessionDataChanged;
			}
		}

		private void HandleSessionDataChanged()
		{
			if (_suppressSessionRefresh || !_isManualCanvas || _phoneOverlay == null || !_phoneOverlay.activeSelf)
			{
				return;
			}
			Refresh();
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
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				_phoneOverlay.SetActive(false);
				KitchenEditModeController.Instance?.NotifyInsufficientSpaceAndEdit(eq);
				return;
			}

			if (executeUpgrade != null && executeUpgrade())
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
				eq?.RefreshAfterUpgrade();
				Refresh();
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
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

		private int GetCurrentMoney()
		{
			if (_queue != null) return _queue.Money;
			if (GameSessionManager.Instance != null) return GameSessionManager.Instance.Money;
			return 0;
		}

		private RecipeDefinition[] GetAllRecipes()
		{
			if (_menu != null && _menu.AllRecipes != null && _menu.AllRecipes.Length > 0)
			{
				return _menu.AllRecipes;
			}
			if (_queue != null && _queue.MenuRecipes != null && _queue.MenuRecipes.Length > 0)
			{
				return _queue.MenuRecipes;
			}
			if (fallbackRecipes != null && fallbackRecipes.Length > 0)
			{
				return fallbackRecipes;
			}
			return Resources.FindObjectsOfTypeAll<RecipeDefinition>();
		}

		private bool IsRecipeUnlockedSafe(RecipeDefinition recipe)
		{
			if (recipe == null) return false;
			if (_menu != null) return _menu.IsUnlocked(recipe);

			int stoveLv = GameSessionManager.Instance != null ? Mathf.Max(1, GameSessionManager.Instance.CurrentData.stoveLevel) : 1;
			int skillLv = CookingQualitySystem.Instance != null
				? CookingQualitySystem.Instance.SkillLevel
				: (GameSessionManager.Instance != null ? Mathf.Max(1, GameSessionManager.Instance.CurrentData.cookingSkillLevel) : 1);
			MenuProgressionManager.GetUnlockRequirement(recipe, out int reqStove, out int reqSkill);
			return stoveLv >= reqStove && skillLv >= reqSkill;
		}

		private bool IsRecipeSellingSafe(RecipeDefinition recipe)
		{
			if (recipe == null) return false;
			if (_menu != null) return _menu.IsSellingEnabled(recipe);
			if (GameSessionManager.Instance == null || string.IsNullOrEmpty(recipe.RecipeId)) return true;
			var disabled = GameSessionManager.Instance.CurrentData.disabledRecipeIds;
			return disabled == null || !disabled.Contains(recipe.RecipeId);
		}

		private void Refresh()
		{
			ResolveDependencies();
			RefreshKiosOnlyButtonStates();

			if (_moneyText != null)
			{
				_moneyText.text = $"Kas: Rp {GetCurrentMoney():N0}";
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
			else if (!_isManualCanvas)
			{
				RefreshStockText();
			}

			if (_isManualCanvas)
			{
				if (_currentPage == PhonePage.AturHarga) RefreshPriceRows();
				if (_currentPage == PhonePage.Stok) RefreshStockRows();
				if (_currentPage == PhonePage.Resep) RefreshResepPage();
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
			int skillLv = qSys != null
				? qSys.SkillLevel
				: (GameSessionManager.Instance != null ? Mathf.Max(1, GameSessionManager.Instance.CurrentData.cookingSkillLevel) : 1);

			if (priceHeaderInfoText != null)
			{
				if (qSys != null)
				{
					string expTxt = qSys.IsMaxLevel ? "MAX" : $"EXP {qSys.CurrentExp}/{qSys.ExpNeeded}";
					priceHeaderInfoText.text = $"Skill Masak Lv.{qSys.SkillLevel} ({expTxt})";
				}
				else
				{
					priceHeaderInfoText.text = $"Skill Masak Lv.{skillLv} • Atur harga & pantau HPP";
				}
			}

			if (priceListContainer == null || priceRowTemplate == null) return;

			RecipeDefinition[] allRecipes = GetAllRecipes();
			if (allRecipes == null) return;

			var unlockedList = new List<RecipeDefinition>(allRecipes.Length);
			for (int i = 0; i < allRecipes.Length; i++)
			{
				if (allRecipes[i] != null && IsRecipeUnlockedSafe(allRecipes[i]))
				{
					unlockedList.Add(allRecipes[i]);
				}
			}
			RecipeDefinition[] recipes = unlockedList.ToArray();

			for (int i = 0; i < recipes.Length; i++)
			{
				RecipeDefinition recipe = recipes[i];
				if (recipe == null) continue;

				GameObject row = Instantiate(priceRowTemplate, priceListContainer);
				row.name = $"PriceRow_{recipe.RecipeId}";
				row.SetActive(true);
				_priceRows.Add(row);

				LayoutElement rowLayout = row.GetComponent<LayoutElement>();
				if (rowLayout != null)
				{
					rowLayout.minHeight = 98f;
					rowLayout.preferredHeight = 98f;
				}
				if (row.transform is RectTransform rowRt)
				{
					rowRt.sizeDelta = new Vector2(rowRt.sizeDelta.x, 98f);
				}

				int currentPrice = GetEffectiveMenuPrice(recipe);
				bool hasStockGrade = CookingQualitySystem.TryGetAverageStockStarForRecipe(recipe, _stock, out float avgStockStar);
				float demandStar = hasStockGrade ? avgStockStar : 1f;
				float demandChance = CookingQualitySystem.EvaluatePriceDemandChance(
					currentPrice, recipe, skillLv, demandStar, out _, out float ratio);
				string statusTxt = CookingQualitySystem.FormatPriceStatusLabel(ratio, demandChance, out Color statusCol);

				int referenceHpp;
				string hppPrefix;
				if (hasStockGrade)
				{
					int stockGrade = CookingQualitySystem.RoundDishGrade(avgStockStar);
					referenceHpp = CalculateRecipeHppForGrade(recipe, stockGrade);
					hppPrefix = $"HPP: Rp{referenceHpp:N0} (★{stockGrade})";
				}
				else
				{
					GetRecipeHppRange(recipe, out int minHpp, out int maxHpp, out int star1Hpp);
					referenceHpp = star1Hpp;
					hppPrefix = minHpp == maxHpp
						? $"HPP: Rp{minHpp:N0}"
						: $"HPP: Rp{minHpp:N0}–{maxHpp:N0} (★1–★3)";
				}

				int profit = currentPrice - referenceHpp;
				string profitPart = profit >= 0
					? $"<color=#2E7D32>Untung: +Rp{profit:N0}</color>"
					: $"<color=#C62828>RUGI: -Rp{Mathf.Abs(profit):N0}</color>";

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
					nameTxt.supportRichText = true;
					nameTxt.fontSize = 14;
					nameTxt.resizeTextForBestFit = true;
					nameTxt.resizeTextMinSize = 11;
					nameTxt.resizeTextMaxSize = 15;
					nameTxt.lineSpacing = 1.05f;
					nameTxt.verticalOverflow = VerticalWrapMode.Overflow;
					string statusHex = ColorUtility.ToHtmlStringRGB(statusCol);
					nameTxt.text = $"<b>{recipe.DisplayName}</b>\n<color=#5D4037>{hppPrefix}</color> | {profitPart}\n<color=#{statusHex}>{statusTxt}</color>";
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

		private int GetEffectiveMenuPrice(RecipeDefinition recipe)
		{
			if (recipe == null) return 0;
			if (GameSessionManager.Instance != null)
			{
				return GameSessionManager.Instance.GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			}
			if (CookingQualitySystem.Instance != null)
			{
				return CookingQualitySystem.Instance.GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			}
			return recipe.SellPrice;
		}

		private void AdjustPrice(RecipeDefinition recipe, int delta)
		{
			if (recipe == null) return;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			int cur = GetEffectiveMenuPrice(recipe);
			int next = Mathf.Max(500, cur + delta);

			if (GameSessionManager.Instance != null)
			{
				_suppressSessionRefresh = true;
				GameSessionManager.Instance.SetMenuPrice(recipe.RecipeId, next, saveAndNotify: true);
				_suppressSessionRefresh = false;
			}
			else if (CookingQualitySystem.Instance != null)
			{
				CookingQualitySystem.Instance.SetMenuPrice(recipe.RecipeId, next);
			}

			RefreshPriceRows();
		}

		private int CalculateRecipeHppForGrade(RecipeDefinition recipe, int grade)
		{
			if (recipe == null) return 0;
			int total = 0;
			var list = recipe.RequiredIngredients;
			if (list != null && list.Count > 0)
			{
				for (int i = 0; i < list.Count; i++)
				{
					var req = list[i];
					if (req == null || req.Ingredient == null) continue;
					total += GetIngredientUnitHpp(req.Ingredient.IngredientId, grade) * Mathf.Max(1, req.Amount);
				}
			}
			else if (recipe.RequiredIngredient != null)
			{
				total += GetIngredientUnitHpp(recipe.RequiredIngredient.IngredientId, grade);
			}
			return total;
		}

		private void GetRecipeHppRange(RecipeDefinition recipe, out int minHpp, out int maxHpp, out int star1Hpp)
		{
			star1Hpp = CalculateRecipeHppForGrade(recipe, 1);
			int star2Hpp = CalculateRecipeHppForGrade(recipe, 2);
			int star3Hpp = CalculateRecipeHppForGrade(recipe, 3);
			minHpp = Mathf.Min(star1Hpp, Mathf.Min(star2Hpp, star3Hpp));
			maxHpp = Mathf.Max(star1Hpp, Mathf.Max(star2Hpp, star3Hpp));
		}

		private int GetIngredientUnitHpp(string ingredientId, int grade)
		{
			if (string.IsNullOrEmpty(ingredientId)) return 0;
			int clampedGrade = Mathf.Clamp(grade, 1, 3);

			// Khusus nasi_raw: 1 kg beras menjadi 5 porsi nasi
			if (string.Equals(ingredientId, "nasi_raw", StringComparison.OrdinalIgnoreCase))
			{
				int berasPrice = LookupShopPrice("beras_raw", clampedGrade);
				return Mathf.RoundToInt(berasPrice / 5f);
			}

			return LookupShopPrice(ingredientId, clampedGrade);
		}

		private int LookupShopPrice(string ingredientId, int grade)
		{
			EnsureShopPriceLookup();
			if (_shopPriceLookup.TryGetValue((ingredientId.ToLowerInvariant(), grade), out int found))
			{
				return found;
			}
			for (int g = 1; g <= 3; g++)
			{
				if (_shopPriceLookup.TryGetValue((ingredientId.ToLowerInvariant(), g), out int anyGrade))
				{
					return anyGrade;
				}
			}
			return 0;
		}

		private void EnsureShopPriceLookup()
		{
			if (_shopPriceLookup != null) return;
			_shopPriceLookup = new Dictionary<(string ingredientId, int grade), int>();

			var catalogs = new List<ShopCatalogDefinition>();
			if (fallbackShopCatalogs != null)
			{
				for (int i = 0; i < fallbackShopCatalogs.Length; i++)
				{
					if (fallbackShopCatalogs[i] != null && !catalogs.Contains(fallbackShopCatalogs[i]))
					{
						catalogs.Add(fallbackShopCatalogs[i]);
					}
				}
			}

			ShopCatalogDefinition[] loaded = Resources.FindObjectsOfTypeAll<ShopCatalogDefinition>();
			for (int i = 0; i < loaded.Length; i++)
			{
				if (loaded[i] != null && !catalogs.Contains(loaded[i]))
				{
					catalogs.Add(loaded[i]);
				}
			}

			// Pass 1: pakai harga pasar reguler (non-Kopdes) agar HPP realistis tidak terdistorsi subsidi kuota
			PopulatePricesFromCatalogs(catalogs, includeKopdes: false);
			// Pass 2: fallback ke Kopdes jika ada grade bahan yang hanya dijual di Kopdes
			PopulatePricesFromCatalogs(catalogs, includeKopdes: true);

			// Pass 3: fallback built-in jika belum ada ShopCatalogDefinition yang ter-load di scene test
			SeedFallbackPrice("beras_raw", 20000, 15000, 17500);
			SeedFallbackPrice("mie_raw", 5500, 3000, 4000);
			SeedFallbackPrice("kwetiau_raw", 7000, 4000, 5500);
			SeedFallbackPrice("telur_raw", 5500, 3000, 4000);
			SeedFallbackPrice("sayur_raw", 5000, 2500, 3500);
			SeedFallbackPrice("ayam_raw", 9500, 6000, 7500);
			SeedFallbackPrice("bakso_raw", 8500, 5000, 6500);
			SeedFallbackPrice("udang_raw", 14000, 9000, 11000);
			SeedFallbackPrice("sapi_raw", 18500, 13500, 15000);
		}

		private void PopulatePricesFromCatalogs(List<ShopCatalogDefinition> catalogs, bool includeKopdes)
		{
			for (int i = 0; i < catalogs.Count; i++)
			{
				ShopCatalogDefinition cat = catalogs[i];
				if (cat == null || cat.Items == null) continue;
				if (!includeKopdes && cat.IsKopdes) continue;

				for (int j = 0; j < cat.Items.Length; j++)
				{
					ShopItemEntry entry = cat.Items[j];
					if (entry == null || entry.ingredient == null || string.IsNullOrEmpty(entry.ingredient.IngredientId)) continue;

					string keyId = entry.ingredient.IngredientId.ToLowerInvariant();
					int grade = Mathf.Clamp((int)entry.quality, 1, 3);
					var key = (keyId, grade);

					if (!_shopPriceLookup.TryGetValue(key, out int existing) || (!includeKopdes && entry.price < existing))
					{
						_shopPriceLookup[key] = entry.price;
					}
				}
			}
		}

		private void SeedFallbackPrice(string ingredientId, int star1, int star2, int star3)
		{
			var k1 = (ingredientId, 1);
			var k2 = (ingredientId, 2);
			var k3 = (ingredientId, 3);
			if (!_shopPriceLookup.ContainsKey(k1)) _shopPriceLookup[k1] = star1;
			if (!_shopPriceLookup.ContainsKey(k2)) _shopPriceLookup[k2] = star2;
			if (!_shopPriceLookup.ContainsKey(k3)) _shopPriceLookup[k3] = star3;
		}

		private void RefreshStatText()
		{
			GameSessionManager session = GameSessionManager.Instance;
			float ratingVal = _rating != null ? _rating.Rating : (session != null ? session.CurrentData.rating : 0f);
			string ratingStr = ratingVal > 0f ? $"{ratingVal:F1} / 10" : "-";
			int served = _queue != null ? _queue.ServedCount : 0;
			int lost = _queue != null ? _queue.LostCount : 0;
			int money = GetCurrentMoney();
			int day = _dayManager != null ? _dayManager.DayNumber : (session != null ? session.DayNumber : 1);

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

			bool affordable = GetCurrentMoney() >= cost;
			row.Button.interactable = affordable;
			row.ButtonLabel.text = $"UPGRADE\nRp {cost:N0}";
		}

		private void RefreshStockText()
		{
			if (_stokSummaryText == null) return;

			if (_stock != null)
			{
				StringBuilder sb = new StringBuilder();
				AppendContainerStock(sb, "chiller", "STOK CHILLER");
				sb.AppendLine();
				AppendContainerStock(sb, "pantry", "STOK PANTRY");
				_stokSummaryText.text = sb.ToString();
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session == null) return;
			StringBuilder offlineSb = new StringBuilder();
			AppendSaveStockSummary(offlineSb, "STOK CHILLER", session.CurrentData.chillerStock);
			offlineSb.AppendLine();
			AppendSaveStockSummary(offlineSb, "STOK PANTRY", session.CurrentData.pantryStock);
			offlineSb.AppendLine();
			AppendSaveStockSummary(offlineSb, "TAS BELANJA", session.CurrentData.shoppingBag);
			_stokSummaryText.text = offlineSb.ToString();
		}

		private static void AppendSaveStockSummary(StringBuilder sb, string title, List<StockItemData> list)
		{
			sb.AppendLine($"=== {title} ===");
			bool any = false;
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					if (list[i] != null && list[i].quantity > 0)
					{
						sb.AppendLine($"  • {list[i].ingredientId} : {list[i].quantity}");
						any = true;
					}
				}
			}
			if (!any) sb.AppendLine("  (Kosong)");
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

		private void SwitchStockFilter(string filter)
		{
			_activeStockFilter = filter == "chiller" || filter == "pantry" ? filter : "all";
			RefreshStockRows();
		}

		private void RefreshStockRows()
		{
			ResolveDependencies();
			if (stokListContainer == null || stokRowTemplate == null) return;

			GameSessionManager session = GameSessionManager.Instance;
			if (_stock == null && session == null) return;

			int chUsed, chCap, paUsed, paCap;
			if (_stock != null)
			{
				chUsed = _stock.GetUsedSlots("chiller");
				chCap = Mathf.Max(1, _stock.GetCapacity("chiller"));
				paUsed = _stock.GetUsedSlots("pantry");
				paCap = Mathf.Max(1, _stock.GetCapacity("pantry"));
			}
			else
			{
				var data = session.CurrentData;
				chUsed = CountPositiveSlots(data.chillerStock);
				chCap = Mathf.Max(1, 4 + (Mathf.Max(1, data.chillerLevel) - 1) * 2);
				paUsed = CountPositiveSlots(data.pantryStock);
				paCap = Mathf.Max(1, 4 + (Mathf.Max(1, data.pantryLevel) - 1) * 2);
			}

			if (stokChillerCapValueText != null) stokChillerCapValueText.text = $"{chUsed}/{chCap}";
			if (stokChillerCapFillImage != null) stokChillerCapFillImage.fillAmount = Mathf.Clamp01((float)chUsed / chCap);
			if (stokPantryCapValueText != null) stokPantryCapValueText.text = $"{paUsed}/{paCap}";
			if (stokPantryCapFillImage != null) stokPantryCapFillImage.fillAmount = Mathf.Clamp01((float)paUsed / paCap);

			UpdateFilterChip(stokFilterAllButton, stokFilterAllLabel, _activeStockFilter == "all");
			UpdateFilterChip(stokFilterChillerButton, stokFilterChillerLabel, _activeStockFilter == "chiller");
			UpdateFilterChip(stokFilterPantryButton, stokFilterPantryLabel, _activeStockFilter == "pantry");

			for (int i = 0; i < _stockRows.Count; i++)
			{
				if (_stockRows[i] != null) Destroy(_stockRows[i]);
			}
			_stockRows.Clear();

			bool hasItems = false;
			if (_stock != null)
			{
				if (_activeStockFilter == "all" || _activeStockFilter == "chiller")
				{
					hasItems |= AppendFilterRows("chiller", "CHILLER", new Color32(90, 163, 158, 255));
				}
				if (_activeStockFilter == "all" || _activeStockFilter == "pantry")
				{
					hasItems |= AppendFilterRows("pantry", "PANTRY", new Color32(182, 123, 72, 255));
				}
			}
			else if (session != null)
			{
				var data = session.CurrentData;
				if (_activeStockFilter == "all" || _activeStockFilter == "chiller")
				{
					hasItems |= AppendClassifiedSaveStockRows("chiller", data.chillerStock, data.pantryStock, "CHILLER", new Color32(90, 163, 158, 255));
				}
				if (_activeStockFilter == "all" || _activeStockFilter == "pantry")
				{
					hasItems |= AppendClassifiedSaveStockRows("pantry", data.pantryStock, data.chillerStock, "PANTRY", new Color32(182, 123, 72, 255));
				}
				if (_activeStockFilter == "all")
				{
					hasItems |= AppendSaveStockRows("bag", data.shoppingBag, "TAS BELANJA", new Color32(194, 122, 18, 255));
				}
			}

			if (stokEmptyText != null)
			{
				stokEmptyText.gameObject.SetActive(!hasItems);
				if (!hasItems)
				{
					stokEmptyText.text = _activeStockFilter == "chiller"
						? "Chiller masih kosong"
						: _activeStockFilter == "pantry" ? "Pantry masih kosong" : "Stok bahan masih kosong";
				}
			}

			if (stokListContainer is RectTransform listRt)
			{
				LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
			}
		}

		private static int CountPositiveSlots(List<StockItemData> items)
		{
			if (items == null) return 0;
			int count = 0;
			for (int i = 0; i < items.Count; i++)
			{
				if (items[i] != null && items[i].quantity > 0) count++;
			}
			return count;
		}

		private bool AppendClassifiedSaveStockRows(
			string targetContainerId,
			List<StockItemData> primaryList,
			List<StockItemData> otherList,
			string locTag,
			Color locColor)
		{
			var totals = new Dictionary<string, int>();

			void Accumulate(List<StockItemData> list)
			{
				if (list == null) return;
				for (int i = 0; i < list.Count; i++)
				{
					StockItemData entry = list[i];
					if (entry == null || entry.quantity <= 0 || string.IsNullOrEmpty(entry.ingredientId)) continue;
					IngredientDefinition def = ResolveIngredient(entry.ingredientId);
					if (def != null && !string.Equals(def.PreferredContainerId, targetContainerId, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					if (def == null && list != primaryList)
					{
						continue;
					}
					totals.TryGetValue(entry.ingredientId, out int cur);
					totals[entry.ingredientId] = cur + entry.quantity;
				}
			}

			Accumulate(primaryList);
			Accumulate(otherList);

			bool added = false;
			foreach (var kv in totals)
			{
				if (kv.Value <= 0) continue;
				added = true;
				BuildSingleStockRow(targetContainerId, kv.Key, kv.Value, locTag, locColor, hasStarCounts: false);
			}
			return added;
		}

		private bool AppendSaveStockRows(string sourceKey, List<StockItemData> items, string locTag, Color locColor)
		{
			if (items == null) return false;
			bool added = false;
			for (int i = 0; i < items.Count; i++)
			{
				StockItemData entry = items[i];
				if (entry == null || entry.quantity <= 0 || string.IsNullOrEmpty(entry.ingredientId)) continue;
				if (sourceKey == "chiller" || sourceKey == "pantry")
				{
					IngredientDefinition def = ResolveIngredient(entry.ingredientId);
					if (def != null && !string.Equals(def.PreferredContainerId, sourceKey, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
				}
				added = true;
				BuildSingleStockRow(sourceKey, entry.ingredientId, entry.quantity, locTag, locColor, hasStarCounts: false);
			}
			return added;
		}

		private bool AppendFilterRows(string containerId, string locTag, Color locColor)
		{
			var map = _stock.GetRawStockMap(containerId);
			if (map == null) return false;

			bool added = false;
			foreach (KeyValuePair<string, int> kv in map)
			{
				if (kv.Value <= 0) continue;
				IngredientDefinition def = ResolveIngredient(kv.Key);
				if (def != null && !string.Equals(def.PreferredContainerId, containerId, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				added = true;
				BuildSingleStockRow(containerId, kv.Key, kv.Value, locTag, locColor, hasStarCounts: true);
			}

			return added;
		}

		private void BuildSingleStockRow(string containerId, string ingredientId, int quantity, string locTag, Color locColor, bool hasStarCounts)
		{
			IngredientDefinition def = ResolveIngredient(ingredientId);
			string displayName = def != null ? def.DisplayName : ingredientId;
			Sprite iconSpr = def != null ? def.Icon : null;
			Color fallbackCol = def != null ? def.VisualColor : new Color32(214, 165, 110, 255);

			GameObject row = Instantiate(stokRowTemplate, stokListContainer);
			row.name = $"StockRow_{containerId}_{ingredientId}";
			row.SetActive(true);
			_stockRows.Add(row);

			Image iconImg = row.transform.Find("IconFrame/Icon")?.GetComponent<Image>();
			if (iconImg != null)
			{
				iconImg.sprite = iconSpr != null ? iconSpr : RuntimeUiFactory.WhiteSprite;
				iconImg.color = iconSpr != null ? Color.white : fallbackCol;
				iconImg.preserveAspect = iconSpr != null;
			}

			Text nameTxt = row.transform.Find("NameText")?.GetComponent<Text>();
			if (nameTxt != null) nameTxt.text = displayName;

			Image locBg = row.transform.Find("LocBadge")?.GetComponent<Image>();
			if (locBg != null) locBg.color = locColor;
			Text locTxt = row.transform.Find("LocBadge/LocText")?.GetComponent<Text>();
			if (locTxt != null) locTxt.text = locTag;

			Text gradeTxt = row.transform.Find("GradeText")?.GetComponent<Text>();
			if (gradeTxt != null)
			{
				if (hasStarCounts && _stock != null)
				{
					_stock.GetStarCounts(containerId, ingredientId, quantity, out int g1, out int g2, out int g3);
					gradeTxt.text = FormatGradeSummary(g1, g2, g3, out Color gradeCol);
					gradeTxt.color = gradeCol;
				}
				else
				{
					gradeTxt.text = containerId == "bag" ? "Di Tas Belanja" : "Tersimpan";
					gradeTxt.color = new Color32(117, 79, 52, 255);
				}
			}

			string unit = ingredientId.Contains("beras") ? "kg" : "pcs";
			Text qtyTxt = row.transform.Find("QtyBadge/QtyText")?.GetComponent<Text>();
			if (qtyTxt != null)
			{
				qtyTxt.text = $"{quantity} {unit}";
				qtyTxt.color = quantity <= 2
					? new Color32(201, 74, 56, 255)
					: new Color32(79, 138, 91, 255);
			}

			Image qtyBg = row.transform.Find("QtyBadge")?.GetComponent<Image>();
			if (qtyBg != null)
			{
				qtyBg.color = quantity <= 2
					? new Color32(253, 233, 230, 255)
					: new Color32(250, 240, 220, 255);
			}
		}

		private static void UpdateFilterChip(Button btn, Text lbl, bool active)
		{
			if (btn != null && btn.targetGraphic is Image img)
			{
				img.color = active
					? new Color32(82, 49, 27, 255)
					: new Color32(250, 240, 220, 255);
			}
			if (lbl != null)
			{
				lbl.color = active
					? new Color32(255, 250, 240, 255)
					: new Color32(70, 42, 22, 255);
			}
		}

		private static string FormatGradeSummary(int g1, int g2, int g3, out Color color)
		{
			int types = (g1 > 0 ? 1 : 0) + (g2 > 0 ? 1 : 0) + (g3 > 0 ? 1 : 0);
			if (types <= 1)
			{
				if (g3 > 0)
				{
					color = new Color32(194, 122, 18, 255);
					return "Grade 3 ★★★";
				}
				if (g2 > 0)
				{
					color = new Color32(194, 122, 18, 255);
					return "Grade 2 ★★";
				}
				color = new Color32(117, 79, 52, 255);
				return "Grade 1 ★";
			}

			color = new Color32(79, 138, 91, 255);
			List<string> parts = new List<string>(3);
			if (g1 > 0) parts.Add($"★1: {g1}");
			if (g2 > 0) parts.Add($"★2: {g2}");
			if (g3 > 0) parts.Add($"★3: {g3}");
			return string.Join("  •  ", parts);
		}

		private IngredientDefinition ResolveIngredient(string ingredientId)
		{
			if (string.IsNullOrEmpty(ingredientId)) return null;
			if (_ingredientCache == null)
			{
				_ingredientCache = new Dictionary<string, IngredientDefinition>();
				if (fallbackIngredients != null)
				{
					for (int i = 0; i < fallbackIngredients.Length; i++)
					{
						if (fallbackIngredients[i] != null && !string.IsNullOrEmpty(fallbackIngredients[i].IngredientId))
						{
							_ingredientCache[fallbackIngredients[i].IngredientId] = fallbackIngredients[i];
						}
					}
				}
				IngredientDefinition[] all = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
				for (int i = 0; i < all.Length; i++)
				{
					if (all[i] != null && !string.IsNullOrEmpty(all[i].IngredientId))
					{
						_ingredientCache[all[i].IngredientId] = all[i];
					}
				}
			}

			_ingredientCache.TryGetValue(ingredientId, out IngredientDefinition def);
			return def;
		}

		private void HandleBackButtonClicked()
		{
			if (_currentPage == PhonePage.Resep && resepDetailView != null && resepDetailView.activeSelf)
			{
				ShowResepList();
				return;
			}

			ShowManualPage(PhonePage.Home, "Home");
		}

		private void ShowResepList()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiPageFlip);
			_selectedRecipe = null;
			ResetDetailNoticeToRule();
			RefreshResepPage();
		}

		private void OpenResepDetail(RecipeDefinition recipe)
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiPageFlip);
			_selectedRecipe = recipe;
			ResetDetailNoticeToRule();
			RefreshResepPage();
		}

		private void ResetDetailNoticeToRule()
		{
			if (resepDetailNoticeText == null) return;
			resepDetailNoticeText.text = "Minimal 1 menu terbuka wajib tetap ON";
			resepDetailNoticeText.color = new Color32(117, 79, 52, 255);
			resepDetailNoticeText.gameObject.SetActive(true);
		}

		private void HandleToggleSelectedRecipeSell()
		{
			if (_selectedRecipe == null) return;

			if (_menu != null)
			{
				bool next = !_menu.IsSellingEnabled(_selectedRecipe);
				if (!_menu.TrySetSellingEnabled(_selectedRecipe, next, out string err))
				{
					ShowResepToggleError(err);
					return;
				}
			}
			else if (GameSessionManager.Instance != null)
			{
				if (!IsRecipeUnlockedSafe(_selectedRecipe))
				{
					ShowResepToggleError("Resep ini masih terkunci.");
					return;
				}

				var disabled = GameSessionManager.Instance.CurrentData.disabledRecipeIds;
				bool next = disabled.Contains(_selectedRecipe.RecipeId);
				if (!next)
				{
					// Hitung jumlah resep terbuka yang masih aktif dijual
					int activeUnlocked = 0;
					RecipeDefinition[] all = GetAllRecipes();
					for (int i = 0; i < all.Length; i++)
					{
						if (all[i] != null && IsRecipeUnlockedSafe(all[i]) && !disabled.Contains(all[i].RecipeId))
						{
							activeUnlocked++;
						}
					}
					if (activeUnlocked <= 1)
					{
						ShowResepToggleError("Minimal 1 menu terbuka harus tetap aktif dijual.");
						return;
					}
					if (!disabled.Contains(_selectedRecipe.RecipeId))
					{
						disabled.Add(_selectedRecipe.RecipeId);
					}
				}
				else
				{
					disabled.Remove(_selectedRecipe.RecipeId);
				}
				GameSessionManager.Instance.SaveNow();
			}
			else
			{
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			ResetDetailNoticeToRule();
			RefreshResepPage();
		}

		private void ShowResepToggleError(string err)
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			if (resepDetailNoticeText != null)
			{
				resepDetailNoticeText.text = err;
				resepDetailNoticeText.color = new Color32(201, 74, 56, 255);
				resepDetailNoticeText.gameObject.SetActive(true);
			}
		}

		private void RefreshResepPage()
		{
			ResolveDependencies();
			bool showDetail = _selectedRecipe != null;
			if (resepListView != null) resepListView.SetActive(!showDetail);
			if (resepDetailView != null) resepDetailView.SetActive(showDetail);

			if (showDetail)
			{
				RefreshResepDetail();
			}
			else
			{
				RefreshResepList();
			}
		}

		private void RefreshResepList()
		{
			if (resepListContainer == null || resepRowTemplate == null) return;

			for (int i = 0; i < _resepRows.Count; i++)
			{
				if (_resepRows[i] != null) Destroy(_resepRows[i]);
			}
			_resepRows.Clear();

			RecipeDefinition[] all = GetAllRecipes();
			if (all == null) return;

			List<RecipeDefinition> sorted = new List<RecipeDefinition>(all.Length);
			int unlockedTotal = 0;
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] == null) continue;
				sorted.Add(all[i]);
				if (IsRecipeUnlockedSafe(all[i])) unlockedTotal++;
			}

			if (resepUnlockedCountText != null)
			{
				resepUnlockedCountText.text = $"{unlockedTotal} / {sorted.Count}";
			}

			sorted.Sort((a, b) =>
			{
				int tierA = GetRecipeSortTier(a);
				int tierB = GetRecipeSortTier(b);
				if (tierA != tierB) return tierA.CompareTo(tierB);

				MenuProgressionManager.GetUnlockRequirement(a, out int stA, out int skA);
				MenuProgressionManager.GetUnlockRequirement(b, out int stB, out int skB);
				int reqA = stA * 100 + skA;
				int reqB = stB * 100 + skB;
				if (reqA != reqB) return reqA.CompareTo(reqB);

				return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
			});

			bool addedUnlockedHeader = false;
			bool addedLockedHeader = false;

			for (int i = 0; i < sorted.Count; i++)
			{
				RecipeDefinition recipe = sorted[i];
				bool unlocked = IsRecipeUnlockedSafe(recipe);
				bool selling = unlocked && IsRecipeSellingSafe(recipe);

				if (unlocked && !addedUnlockedHeader)
				{
					AddResepSectionHeader("MENU TERBUKA");
					addedUnlockedHeader = true;
				}
				else if (!unlocked && !addedLockedHeader)
				{
					AddResepSectionHeader("MENU TERKUNCI");
					addedLockedHeader = true;
				}

				GameObject row = Instantiate(resepRowTemplate, resepListContainer);
				row.name = $"ResepRow_{recipe.RecipeId}";
				row.SetActive(true);
				_resepRows.Add(row);

				Image rowBg = row.GetComponent<Image>();
				if (rowBg != null)
				{
					rowBg.color = unlocked
						? new Color32(255, 250, 240, 255)
						: new Color32(239, 230, 213, 255);
				}

				CanvasGroup cg = row.GetComponent<CanvasGroup>();
				if (cg != null)
				{
					cg.alpha = unlocked ? 1f : 0.72f;
				}

				Image iconImg = row.transform.Find("IconFrame/Icon")?.GetComponent<Image>();
				if (iconImg != null)
				{
					iconImg.sprite = recipe.Icon != null ? recipe.Icon : RuntimeUiFactory.WhiteSprite;
					iconImg.color = recipe.Icon != null
						? (unlocked ? Color.white : new Color(0.85f, 0.85f, 0.85f, 0.85f))
						: recipe.DishColor;
					iconImg.preserveAspect = recipe.Icon != null;
				}

				Text nameTxt = row.transform.Find("NameText")?.GetComponent<Text>();
				if (nameTxt != null) nameTxt.text = recipe.DisplayName;

				Text subTxt = row.transform.Find("SubText")?.GetComponent<Text>();
				if (subTxt != null)
				{
					int displayPrice = CookingQualitySystem.Instance != null
						? CookingQualitySystem.Instance.GetMenuPrice(recipe.RecipeId, recipe.SellPrice)
						: recipe.SellPrice;
					subTxt.text = unlocked
						? $"{BuildIngredientsComboText(recipe)} • Rp{displayPrice:N0}"
						: MenuProgressionManager.GetUnlockRequirementText(recipe);
				}

				Image badgeImg = row.transform.Find("StatusBadge")?.GetComponent<Image>();
				Text badgeTxt = row.transform.Find("StatusBadge/StatusText")?.GetComponent<Text>();
				if (badgeImg != null && badgeTxt != null)
				{
					if (!unlocked)
					{
						badgeImg.color = new Color32(230, 213, 184, 255);
						badgeTxt.color = new Color32(117, 79, 52, 255);
						badgeTxt.text = "TERKUNCI";
					}
					else if (selling)
					{
						badgeImg.color = new Color32(214, 240, 219, 255);
						badgeTxt.color = new Color32(43, 89, 52, 255);
						badgeTxt.text = "DIJUAL";
					}
					else
					{
						badgeImg.color = new Color32(232, 226, 214, 255);
						badgeTxt.color = new Color32(110, 101, 90, 255);
						badgeTxt.text = "OFF";
					}
				}

				Button rowBtn = row.GetComponent<Button>();
				RecipeDefinition captured = recipe;
				BindButton(rowBtn, () => OpenResepDetail(captured));
			}

			if (resepListContainer is RectTransform listRt)
			{
				LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
			}
		}

		private int GetRecipeSortTier(RecipeDefinition recipe)
		{
			if (IsRecipeUnlockedSafe(recipe))
			{
				return IsRecipeSellingSafe(recipe) ? 0 : 1;
			}
			return 2;
		}

		private void AddResepSectionHeader(string title)
		{
			if (resepSectionHeaderTemplate == null || resepListContainer == null) return;
			GameObject header = Instantiate(resepSectionHeaderTemplate, resepListContainer);
			header.name = $"Section_{title}";
			header.SetActive(true);
			_resepRows.Add(header);
			Text txt = header.GetComponentInChildren<Text>(true);
			if (txt != null) txt.text = title;
		}

		private void RefreshResepDetail()
		{
			if (_selectedRecipe == null) return;
			bool unlocked = IsRecipeUnlockedSafe(_selectedRecipe);
			bool selling = unlocked && IsRecipeSellingSafe(_selectedRecipe);

			if (resepDetailIcon != null)
			{
				resepDetailIcon.sprite = _selectedRecipe.Icon != null ? _selectedRecipe.Icon : RuntimeUiFactory.WhiteSprite;
				resepDetailIcon.color = _selectedRecipe.Icon != null ? Color.white : _selectedRecipe.DishColor;
				resepDetailIcon.preserveAspect = _selectedRecipe.Icon != null;
			}

			if (resepDetailNameText != null) resepDetailNameText.text = _selectedRecipe.DisplayName;

			if (resepDetailStatusBadge != null && resepDetailStatusText != null)
			{
				if (!unlocked)
				{
					resepDetailStatusBadge.color = new Color32(230, 213, 184, 255);
					resepDetailStatusText.color = new Color32(117, 79, 52, 255);
					resepDetailStatusText.text = "TERKUNCI";
				}
				else if (selling)
				{
					resepDetailStatusBadge.color = new Color32(214, 240, 219, 255);
					resepDetailStatusText.color = new Color32(43, 89, 52, 255);
					resepDetailStatusText.text = "TERBUKA • DIJUAL";
				}
				else
				{
					resepDetailStatusBadge.color = new Color32(232, 226, 214, 255);
					resepDetailStatusText.color = new Color32(110, 101, 90, 255);
					resepDetailStatusText.text = "TERBUKA • OFF";
				}
			}

			if (resepDetailPriceChipText != null)
			{
				resepDetailPriceChipText.text = $"Rp {_selectedRecipe.SellPrice:N0}";
			}

			if (resepDetailCookChipText != null)
			{
				resepDetailCookChipText.text = $"{_selectedRecipe.CookDuration:0.0}s • Gosong +{_selectedRecipe.BurnGraceDuration:0.0}s";
			}

			// Visual 3-box combo
			IngredientDefinition ing1 = null;
			IngredientDefinition ing2 = null;
			var reqs = _selectedRecipe.RequiredIngredients;
			if (reqs != null && reqs.Count > 0)
			{
				for (int i = 0; i < reqs.Count; i++)
				{
					if (reqs[i]?.Ingredient == null) continue;
					if (ing1 == null) ing1 = reqs[i].Ingredient;
					else if (ing2 == null) { ing2 = reqs[i].Ingredient; break; }
				}
			}
			if (ing1 == null) ing1 = _selectedRecipe.RequiredIngredient;

			SetComboSlot(resepComboIng1Icon, resepComboIng1Text, ing1 != null ? ing1.Icon : null, ing1 != null ? ing1.VisualColor : new Color32(214, 165, 110, 255), ing1 != null ? ing1.DisplayName : "-");
			SetComboSlot(resepComboIng2Icon, resepComboIng2Text, ing2 != null ? ing2.Icon : null, ing2 != null ? ing2.VisualColor : new Color32(214, 165, 110, 255), ing2 != null ? ing2.DisplayName : "-");
			SetComboSlot(resepComboResultIcon, resepComboResultText, _selectedRecipe.Icon, _selectedRecipe.DishColor, _selectedRecipe.DisplayName);

			if (resepDetailIngredientsText != null)
			{
				resepDetailIngredientsText.text = $"Bahan: {BuildIngredientsComboText(_selectedRecipe)}";
			}

			if (resepDetailCookPriceText != null)
			{
				resepDetailCookPriceText.text =
					$"Harga Default: Rp {_selectedRecipe.SellPrice:N0}\n" +
					$"Waktu Masak: {_selectedRecipe.CookDuration:0.0} dtk  •  Batas Gosong: +{_selectedRecipe.BurnGraceDuration:0.0} dtk";
			}

			if (resepDetailUnlockText != null)
			{
				resepDetailUnlockText.text = MenuProgressionManager.GetUnlockRequirementText(_selectedRecipe);
			}

			if (resepSellToggleButton != null)
			{
				resepSellToggleButton.gameObject.SetActive(unlocked);
				if (unlocked && resepSellToggleButton.targetGraphic is Image toggleImg)
				{
					toggleImg.color = selling
						? new Color32(79, 138, 91, 255)
						: new Color32(201, 74, 56, 255);
				}
				if (resepSellToggleLabel != null)
				{
					resepSellToggleLabel.text = selling ? "JUAL MENU INI : ON" : "JUAL MENU INI : OFF";
				}
			}

			if (resepDetailNoticeText != null)
			{
				resepDetailNoticeText.gameObject.SetActive(unlocked);
			}
		}

		private static void SetComboSlot(Image iconImg, Text labelTxt, Sprite spr, Color fallbackColor, string label)
		{
			if (iconImg != null)
			{
				iconImg.sprite = spr != null ? spr : RuntimeUiFactory.WhiteSprite;
				iconImg.color = spr != null ? Color.white : fallbackColor;
				iconImg.preserveAspect = spr != null;
			}
			if (labelTxt != null)
			{
				labelTxt.text = label;
			}
		}

		private static string BuildIngredientsComboText(RecipeDefinition recipe)
		{
			if (recipe == null) return "-";
			var list = recipe.RequiredIngredients;
			if (list == null || list.Count == 0)
			{
				return recipe.RequiredIngredient != null ? recipe.RequiredIngredient.DisplayName : "-";
			}

			StringBuilder sb = new StringBuilder();
			for (int i = 0; i < list.Count; i++)
			{
				var req = list[i];
				if (req == null || req.Ingredient == null) continue;
				if (sb.Length > 0) sb.Append(" + ");
				if (req.Amount > 1) sb.Append($"{req.Amount}x ");
				sb.Append(req.Ingredient.DisplayName);
			}

			return sb.Length > 0 ? sb.ToString() : "-";
		}
	}
}
