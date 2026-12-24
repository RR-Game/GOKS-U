using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Uitk = UnityEngine.UIElements;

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

		private enum PhonePage { Home, AturHarga, Upgrade, Stok, Resep, Stat, Bank, Ojol, Settings, Notice }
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

		[Header("UI Toolkit (HP Warung)")]
		[SerializeField] private Uitk.UIDocument uiDocument;
		[SerializeField] private Uitk.PanelSettings uiDocumentPanelSettings;
		[SerializeField] private Uitk.VisualTreeAsset smartphoneUxml;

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

		// UI Toolkit runtime state
		private bool _usingToolkit;
		private bool _isToolkitOpen;
		private int _toolkitAnimToken;
		private string _activeToolkitStockTab = "chiller";
		private Rect _lastSafeArea;
		private Vector2Int _lastScreenSize;

		private Uitk.VisualElement _tkRoot;
		private Uitk.VisualElement _tkBackdrop;
		private Uitk.VisualElement _tkFrame;
		private Uitk.Label _tkMoneyText;
		private Uitk.Button _tkSettingsBtn;
		private Uitk.Button _tkCloseBtn;
		private Uitk.VisualElement _tkHomePage;
		private Uitk.VisualElement _tkSubContainer;
		private Uitk.Button _tkBackHomeBtn;
		private Uitk.Label _tkSubTitleText;

		private Uitk.Button _tkAppDapurBtn;
		private Uitk.Button _tkAppHargaBtn;
		private Uitk.Button _tkAppUpgradeBtn;
		private Uitk.Button _tkAppStokBtn;
		private Uitk.Button _tkAppResepBtn;
		private Uitk.Button _tkAppStatBtn;
		private Uitk.Button _tkAppBankBtn;
		private Uitk.Button _tkAppOjolBtn;
		private Uitk.Label _tkAppOjolBadge;
		private Uitk.VisualElement _tkOjolPage;
		private Uitk.Label _tkOjolHeaderInfo;
		private Uitk.ScrollView _tkOjolScrollView;
		private Uitk.Label _tkOjolEmptyText;
		private OjolOrderManager _subscribedOjol;
		private GameObject _hpOjolBadgeGo;
		private Text _hpOjolBadgeText;
		private float _ojolUiTickTimer;

		private Uitk.Button _tkNavHomeBtn;
		private Uitk.Button _tkNavHargaBtn;
		private Uitk.Button _tkNavStokBtn;
		private Uitk.Button _tkNavUpgradeBtn;
		private Uitk.Button _tkNavStatBtn;

		private Uitk.VisualElement _tkAturHargaPage;
		private Uitk.Label _tkPriceHeaderInfo;
		private Uitk.ScrollView _tkPriceScrollView;

		private Uitk.VisualElement _tkUpgradePage;
		private Uitk.Label _tkStoveInfoText;
		private Uitk.Button _tkStoveUpgradeBtn;
		private Uitk.Label _tkCookerInfoText;
		private Uitk.Button _tkCookerUpgradeBtn;
		private Uitk.Label _tkChillerInfoText;
		private Uitk.Button _tkChillerUpgradeBtn;
		private Uitk.Label _tkPantryInfoText;
		private Uitk.Button _tkPantryUpgradeBtn;
		private Uitk.Label _tkOjolCounterInfoText;
		private Uitk.Button _tkOjolCounterUpgradeBtn;

		private Uitk.VisualElement _tkStokPage;
		private Uitk.Button _tkStokTabChillerBtn;
		private Uitk.Button _tkStokTabPantryBtn;
		private Uitk.Label _tkStokCapTitle;
		private Uitk.Label _tkStokCapValue;
		private Uitk.VisualElement _tkStokCapFill;
		private Uitk.Label _tkStokBagBanner;
		private Uitk.ScrollView _tkStokScrollView;
		private Uitk.Label _tkStokEmptyText;

		private Uitk.VisualElement _tkResepPage;
		private Uitk.VisualElement _tkResepListView;
		private Uitk.Label _tkResepUnlockedCount;
		private Uitk.ScrollView _tkResepScrollView;
		private Uitk.ScrollView _tkResepDetailView;
		private Uitk.VisualElement _tkResepDetailIcon;
		private Uitk.Label _tkResepDetailName;
		private Uitk.Label _tkResepDetailStatusBadge;
		private Uitk.Label _tkResepDetailPriceChip;
		private Uitk.Label _tkResepDetailCookChip;
		private Uitk.VisualElement _tkComboIng1Icon;
		private Uitk.Label _tkComboIng1Text;
		private Uitk.VisualElement _tkComboIng2Icon;
		private Uitk.Label _tkComboIng2Text;
		private Uitk.VisualElement _tkComboResultIcon;
		private Uitk.Label _tkComboResultText;
		private Uitk.Label _tkResepDetailUnlockText;
		private Uitk.Button _tkResepSellToggleBtn;
		private Uitk.Label _tkResepDetailNoticeText;
		private Uitk.Label _tkResepMarginHpp;
		private Uitk.Label _tkResepMarginPrice;
		private Uitk.Label _tkResepMarginProfit;
		private Uitk.Label _tkResepMarginTips;

		private Uitk.VisualElement _tkStatPage;
		private Uitk.Label _tkStatDayValue;
		private Uitk.Label _tkStatRatingValue;
		private Uitk.Label _tkStatServedValue;
		private Uitk.Label _tkStatLostValue;
		private Uitk.Label _tkStatMoneyValue;
		private Uitk.Label _tkHomeEventTitle;
		private Uitk.Label _tkHomeEventBadge;
		private Uitk.Label _tkHomeEventTip;
		private Uitk.Label _tkStatEventTitle;
		private Uitk.Label _tkStatEventBadge;
		private Uitk.Label _tkStatEventTip;

		private Uitk.VisualElement _tkBankPage;
		private Uitk.Label _tkBankDebtBadge;
		private Uitk.Label _tkBankDebtRemainingText;
		private Uitk.Label _tkBankDebtProgressText;
		private Uitk.VisualElement _tkBankDebtProgressFill;
		private Uitk.Button _tkBankPay50Btn;
		private Uitk.Button _tkBankPay100Btn;
		private Uitk.Button _tkBankPayAllBtn;
		private Uitk.Label _tkBankFeedbackText;
		private Uitk.Label _tkBankRentBadge;
		private Uitk.Label _tkBankRentDueText;
		private Uitk.Label _tkBankRentAmountText;
		private Uitk.Button _tkBankPayRentBtn;
		private string _bankFeedbackMessage = string.Empty;
		private bool _bankFeedbackIsError;
		private Uitk.VisualElement _tkSettingsPage;
		private Uitk.Slider _tkSfxSlider;
		private Uitk.Label _tkSfxValue;
		private Uitk.Slider _tkBgmSlider;
		private Uitk.Label _tkBgmValue;
		private Uitk.Button _tkAudioResetBtn;
		private Uitk.VisualElement _tkNoticePage;
		private float _lastSliderSfxPreviewTime;
		private Uitk.Label _tkNoticeText;

		public bool IsPhoneOpen => _usingToolkit ? _isToolkitOpen : (_phoneOverlay != null && _phoneOverlay.activeSelf);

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
			if (phoneOverlay != null || smartphoneUxml != null || uiDocument != null)
			{
				InitializeManualCanvas();
			}
		}

		private void Start()
		{
			if ((phoneOverlay != null || smartphoneUxml != null || uiDocument != null) && !_isManualCanvas)
			{
				InitializeManualCanvas();
			}
		}

		private void LateUpdate()
		{
			if (_usingToolkit && _isToolkitOpen)
			{
				ApplyToolkitSafeAreaIfNeeded();
			}

			OjolOrderManager ojol = OjolOrderManager.Instance;
			if (ojol != _subscribedOjol)
			{
				if (_subscribedOjol != null) _subscribedOjol.OnOrdersChanged -= HandleOjolOrdersChanged;
				_subscribedOjol = ojol;
				if (_subscribedOjol != null) _subscribedOjol.OnOrdersChanged += HandleOjolOrdersChanged;
				RefreshOjolBadges();
			}

			if (_usingToolkit && _isToolkitOpen && _currentPage == PhonePage.Ojol && _subscribedOjol != null)
			{
				_ojolUiTickTimer -= Time.unscaledDeltaTime;
				if (_ojolUiTickTimer <= 0f)
				{
					_ojolUiTickTimer = 0.5f;
					RefreshToolkitOjolPage();
				}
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
			TryInitializeToolkitUi();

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

		private void TryInitializeToolkitUi()
		{
			if (uiDocument == null)
			{
				uiDocument = GetComponent<Uitk.UIDocument>();
			}

			if (uiDocument == null && smartphoneUxml != null && uiDocumentPanelSettings != null)
			{
				uiDocument = gameObject.AddComponent<Uitk.UIDocument>();
			}

			if (uiDocument == null)
			{
				return;
			}

			if (uiDocumentPanelSettings != null)
			{
				uiDocument.panelSettings = uiDocumentPanelSettings;
			}
			if (smartphoneUxml != null && uiDocument.visualTreeAsset != smartphoneUxml)
			{
				uiDocument.visualTreeAsset = smartphoneUxml;
			}

			Uitk.VisualElement root = uiDocument.rootVisualElement;
			if (root == null)
			{
				return;
			}

			Uitk.VisualElement backdrop = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "PhoneBackdrop");
			if (backdrop == null)
			{
				return;
			}

			_usingToolkit = true;
			_tkRoot = root;
			_tkBackdrop = backdrop;
			_tkRoot.pickingMode = Uitk.PickingMode.Ignore;

			// Keep legacy uGUI modal disabled so UI Toolkit renders exclusively without double overlays.
			if (_phoneOverlay != null)
			{
				_phoneOverlay.SetActive(false);
			}

			_tkFrame = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "PhoneFrame");
			_tkMoneyText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "MoneyText");
			_tkSettingsBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "SettingsBtn");
			_tkCloseBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "CloseBtn");
			_tkHomePage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "HomePage");
			_tkSubContainer = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "SubPageContainer");
			_tkBackHomeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "BackHomeBtn");
			_tkSubTitleText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "SubPageTitle");

			_tkAppDapurBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppAturDapurBtn");
			_tkAppHargaBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppAturHargaBtn");
			_tkAppUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppUpgradeBtn");
			_tkAppStokBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppStokBtn");
			_tkAppResepBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppResepBtn");
			_tkAppStatBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppStatBtn");
			_tkAppBankBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppBankBtn");
			_tkAppOjolBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AppOjolBtn");
			_tkAppOjolBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "AppOjolBadge");
			_tkOjolPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "OjolPage");
			_tkOjolHeaderInfo = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "OjolHeaderInfo");
			_tkOjolScrollView = Uitk.UQueryExtensions.Q<Uitk.ScrollView>(root, "OjolScrollView");
			_tkOjolEmptyText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "OjolEmptyText");

			_tkNavHomeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "NavHomeBtn");
			_tkNavHargaBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "NavHargaBtn");
			_tkNavStokBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "NavStokBtn");
			_tkNavUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "NavUpgradeBtn");
			_tkNavStatBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "NavStatBtn");

			_tkAturHargaPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "AturHargaPage");
			_tkPriceHeaderInfo = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "PriceHeaderInfo");
			_tkPriceScrollView = Uitk.UQueryExtensions.Q<Uitk.ScrollView>(root, "PriceScrollView");

			_tkUpgradePage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "UpgradePage");
			_tkStoveInfoText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StoveInfoText");
			_tkStoveUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "StoveUpgradeBtn");
			_tkCookerInfoText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "CookerInfoText");
			_tkCookerUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "CookerUpgradeBtn");
			_tkChillerInfoText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ChillerInfoText");
			_tkChillerUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "ChillerUpgradeBtn");
			_tkPantryInfoText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "PantryInfoText");
			_tkPantryUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "PantryUpgradeBtn");
			_tkOjolCounterInfoText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "OjolCounterInfoText");
			_tkOjolCounterUpgradeBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "OjolCounterUpgradeBtn");

			_tkStokPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "StokPage");
			_tkStokTabChillerBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "StokTabChillerBtn");
			_tkStokTabPantryBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "StokTabPantryBtn");
			_tkStokCapTitle = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StokCapTitle");
			_tkStokCapValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StokCapValue");
			_tkStokCapFill = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "StokCapFill");
			_tkStokBagBanner = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StokBagBanner");
			_tkStokScrollView = Uitk.UQueryExtensions.Q<Uitk.ScrollView>(root, "StokScrollView");
			_tkStokEmptyText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StokEmptyText");

			_tkResepPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ResepPage");
			_tkResepListView = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ResepListView");
			_tkResepUnlockedCount = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepUnlockedCount");
			_tkResepScrollView = Uitk.UQueryExtensions.Q<Uitk.ScrollView>(root, "ResepScrollView");
			_tkResepDetailView = Uitk.UQueryExtensions.Q<Uitk.ScrollView>(root, "ResepDetailView");
			_tkResepDetailIcon = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ResepDetailIcon");
			_tkResepDetailName = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailName");
			_tkResepDetailStatusBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailStatusBadge");
			_tkResepDetailPriceChip = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailPriceChip");
			_tkResepDetailCookChip = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailCookChip");
			_tkComboIng1Icon = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ComboIng1Icon");
			_tkComboIng1Text = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ComboIng1Text");
			_tkComboIng2Icon = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ComboIng2Icon");
			_tkComboIng2Text = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ComboIng2Text");
			_tkComboResultIcon = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "ComboResultIcon");
			_tkComboResultText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ComboResultText");
			_tkResepDetailUnlockText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailUnlockText");
			_tkResepSellToggleBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "ResepSellToggleBtn");
			_tkResepDetailNoticeText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepDetailNoticeText");
			_tkResepMarginHpp = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepMarginHpp");
			_tkResepMarginPrice = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepMarginPrice");
			_tkResepMarginProfit = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepMarginProfit");
			_tkResepMarginTips = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "ResepMarginTips");

			if (_tkStokTabChillerBtn != null) _tkStokTabChillerBtn.focusable = false;
			if (_tkStokTabPantryBtn != null) _tkStokTabPantryBtn.focusable = false;
			if (_tkNavHomeBtn != null) _tkNavHomeBtn.focusable = false;
			if (_tkNavHargaBtn != null) _tkNavHargaBtn.focusable = false;
			if (_tkNavStokBtn != null) _tkNavStokBtn.focusable = false;
			if (_tkNavUpgradeBtn != null) _tkNavUpgradeBtn.focusable = false;
			if (_tkNavStatBtn != null) _tkNavStatBtn.focusable = false;

			_tkStatPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "StatPage");
			_tkStatDayValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatDayValue");
			_tkStatRatingValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatRatingValue");
			_tkStatServedValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatServedValue");
			_tkStatLostValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatLostValue");
			_tkStatMoneyValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatMoneyValue");
			_tkHomeEventTitle = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "HomeEventTitle");
			_tkHomeEventBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "HomeEventBadge");
			_tkHomeEventTip = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "HomeEventTip");
			_tkStatEventTitle = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatEventTitle");
			_tkStatEventBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatEventBadge");
			_tkStatEventTip = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "StatEventTip");

			_tkBankPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "BankPage");
			_tkBankDebtBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankDebtBadge");
			_tkBankDebtRemainingText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankDebtRemainingText");
			_tkBankDebtProgressText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankDebtProgressText");
			_tkBankDebtProgressFill = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "BankDebtProgressFill");
			_tkBankPay50Btn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "BankPay50Btn");
			_tkBankPay100Btn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "BankPay100Btn");
			_tkBankPayAllBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "BankPayAllBtn");
			_tkBankFeedbackText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankFeedbackText");
			_tkBankRentBadge = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankRentBadge");
			_tkBankRentDueText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankRentDueText");
			_tkBankRentAmountText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BankRentAmountText");
			_tkBankPayRentBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "BankPayRentBtn");

			if (_tkBankPay50Btn != null) { _tkBankPay50Btn.focusable = false; _tkBankPay50Btn.clicked += () => HandleBankPayDebt(50000); }
			if (_tkBankPay100Btn != null) { _tkBankPay100Btn.focusable = false; _tkBankPay100Btn.clicked += () => HandleBankPayDebt(100000); }
			if (_tkBankPayAllBtn != null) { _tkBankPayAllBtn.focusable = false; _tkBankPayAllBtn.clicked += () => HandleBankPayDebt(int.MaxValue); }
			if (_tkBankPayRentBtn != null) { _tkBankPayRentBtn.focusable = false; _tkBankPayRentBtn.clicked += HandleBankPayRent; }

			_tkSettingsPage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "SettingsPage");
			_tkSfxSlider = Uitk.UQueryExtensions.Q<Uitk.Slider>(root, "SfxVolumeSlider");
			_tkSfxValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "SfxVolumeValue");
			_tkBgmSlider = Uitk.UQueryExtensions.Q<Uitk.Slider>(root, "BgmVolumeSlider");
			_tkBgmValue = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "BgmVolumeValue");
			_tkAudioResetBtn = Uitk.UQueryExtensions.Q<Uitk.Button>(root, "AudioResetBtn");
			_tkNoticePage = Uitk.UQueryExtensions.Q<Uitk.VisualElement>(root, "NoticePage");
			_tkNoticeText = Uitk.UQueryExtensions.Q<Uitk.Label>(root, "NoticeText");

			if (_tkSettingsBtn != null) _tkSettingsBtn.focusable = false;
			if (_tkAudioResetBtn != null) _tkAudioResetBtn.focusable = false;
			if (_tkSfxSlider != null)
			{
				Uitk.INotifyValueChangedExtensions.RegisterValueChangedCallback(_tkSfxSlider, evt =>
				{
					float v = Mathf.Clamp01(evt.newValue);
					if (AudioManager.Instance != null)
					{
						AudioManager.Instance.SetSfxVolume(v, save: true);
					}
					else
					{
						PlayerPrefs.SetFloat(AudioManager.SfxVolumePrefKey, v);
						PlayerPrefs.Save();
					}
					if (_tkSfxValue != null) _tkSfxValue.text = $"{Mathf.RoundToInt(v * 100f)}%";
					if (Time.unscaledTime - _lastSliderSfxPreviewTime >= 0.14f)
					{
						_lastSliderSfxPreviewTime = Time.unscaledTime;
						AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.7f);
					}
				});
			}
			if (_tkBgmSlider != null)
			{
				Uitk.INotifyValueChangedExtensions.RegisterValueChangedCallback(_tkBgmSlider, evt =>
				{
					float v = Mathf.Clamp01(evt.newValue);
					if (AudioManager.Instance != null)
					{
						AudioManager.Instance.SetBgmVolume(v, save: true);
					}
					else
					{
						PlayerPrefs.SetFloat(AudioManager.BgmVolumePrefKey, v);
						PlayerPrefs.Save();
					}
					if (_tkBgmValue != null) _tkBgmValue.text = $"{Mathf.RoundToInt(v * 100f)}%";
				});
			}
			if (_tkAudioResetBtn != null)
			{
				_tkAudioResetBtn.clicked += () =>
				{
					AudioManager.Instance?.SetSfxVolume(1f, save: true);
					AudioManager.Instance?.SetBgmVolume(1f, save: true);
					if (AudioManager.Instance == null)
					{
						PlayerPrefs.SetFloat(AudioManager.SfxVolumePrefKey, 1f);
						PlayerPrefs.SetFloat(AudioManager.BgmVolumePrefKey, 1f);
						PlayerPrefs.Save();
					}
					SyncAudioSliders();
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				};
			}

			if (_tkSettingsBtn != null)
			{
				_tkSettingsBtn.clicked += () =>
				{
					if (_currentPage == PhonePage.Settings)
					{
						ShowManualPage(PhonePage.Home, "Home");
					}
					else
					{
						ShowManualPage(PhonePage.Settings, "Pengaturan Audio");
					}
				};
			}

			ConfigureScrollTouch(_tkPriceScrollView);
			ConfigureScrollTouch(_tkStokScrollView);
			ConfigureScrollTouch(_tkResepScrollView);
			ConfigureScrollTouch(_tkResepDetailView);
			ConfigureScrollTouch(_tkOjolScrollView);

			if (_tkCloseBtn != null) _tkCloseBtn.clicked += () =>
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				SetPhoneOpen(false);
			};
			if (_tkBackHomeBtn != null) _tkBackHomeBtn.clicked += HandleBackButtonClicked;

			if (_tkNavHomeBtn != null) _tkNavHomeBtn.clicked += () => ShowManualPage(PhonePage.Home, "Home");
			if (_tkNavHargaBtn != null) _tkNavHargaBtn.clicked += () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu");
			if (_tkNavStokBtn != null) _tkNavStokBtn.clicked += () => ShowManualPage(PhonePage.Stok, "Stok Bahan");
			if (_tkNavUpgradeBtn != null) _tkNavUpgradeBtn.clicked += OpenUpgradeFromPhone;
			if (_tkNavStatBtn != null) _tkNavStatBtn.clicked += () => ShowManualPage(PhonePage.Stat, "Statistik Warung");

			if (_tkAppDapurBtn != null) _tkAppDapurBtn.clicked += OpenAturDapurFromPhone;
			if (_tkAppHargaBtn != null) _tkAppHargaBtn.clicked += () => ShowManualPage(PhonePage.AturHarga, "Atur Harga Menu");
			if (_tkAppUpgradeBtn != null) _tkAppUpgradeBtn.clicked += OpenUpgradeFromPhone;
			if (_tkAppStokBtn != null) _tkAppStokBtn.clicked += () => ShowManualPage(PhonePage.Stok, "Stok Bahan");
			if (_tkAppResepBtn != null) _tkAppResepBtn.clicked += () => ShowManualPage(PhonePage.Resep, "Buku Resep");
			if (_tkAppStatBtn != null) _tkAppStatBtn.clicked += () => ShowManualPage(PhonePage.Stat, "Statistik Warung");
			if (_tkAppBankBtn != null) _tkAppBankBtn.clicked += () => ShowManualPage(PhonePage.Bank, "Bank & Pinjaman");
			if (_tkAppOjolBtn != null) _tkAppOjolBtn.clicked += OpenOjolFromPhone;

			if (_tkStokTabChillerBtn != null) _tkStokTabChillerBtn.clicked += () =>
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				_activeToolkitStockTab = "chiller";
				RefreshToolkitStokPage();
			};
			if (_tkStokTabPantryBtn != null) _tkStokTabPantryBtn.clicked += () =>
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				_activeToolkitStockTab = "pantry";
				RefreshToolkitStokPage();
			};

			if (_tkResepSellToggleBtn != null) _tkResepSellToggleBtn.clicked += HandleToggleSelectedRecipeSell;

			if (_tkStoveUpgradeBtn != null) _tkStoveUpgradeBtn.clicked += () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Stove,
				_menu != null ? _menu.StoveLevel + 1 : 1,
				() => _menu != null && _menu.TryUpgrade());
			if (_tkCookerUpgradeBtn != null) _tkCookerUpgradeBtn.clicked += () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.RiceCooker,
				_riceCooker != null ? _riceCooker.CookerLevel + 1 : 1,
				() => _riceCooker != null && _riceCooker.TryUpgrade(_queue));
			if (_tkChillerUpgradeBtn != null) _tkChillerUpgradeBtn.clicked += () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Chiller,
				_stock != null ? _stock.GetLevel("chiller") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("chiller", _queue));
			if (_tkPantryUpgradeBtn != null) _tkPantryUpgradeBtn.clicked += () => TryUpgradeWithGridCheck(
				EquipmentVisualSource.Pantry,
				_stock != null ? _stock.GetLevel("pantry") + 1 : 1,
				() => _stock != null && _stock.TryUpgradeContainer("pantry", _queue));
			if (_tkOjolCounterUpgradeBtn != null)
			{
				_tkOjolCounterUpgradeBtn.focusable = false;
				_tkOjolCounterUpgradeBtn.clicked += HandleBuyOjolCounter;
			}
		}

		private static void ConfigureScrollTouch(Uitk.ScrollView sv)
		{
			if (sv == null) return;
			sv.touchScrollBehavior = Uitk.ScrollView.TouchScrollBehavior.Clamped;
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
			if (_usingToolkit)
			{
				_isToolkitOpen = open;
				_toolkitAnimToken++;
				int token = _toolkitAnimToken;

				if (_tkBackdrop != null)
				{
					if (open)
					{
						_tkBackdrop.AddToClassList("phone-backdrop--visible");
						_tkBackdrop.pickingMode = Uitk.PickingMode.Position;
						ApplyToolkitSafeAreaIfNeeded(force: true);
						if (_tkFrame != null)
						{
							_tkFrame.RemoveFromClassList("phone-frame--open");
							_tkFrame.schedule.Execute(() =>
							{
								if (_toolkitAnimToken == token && _isToolkitOpen && _tkFrame != null)
								{
									_tkFrame.AddToClassList("phone-frame--open");
								}
							}).ExecuteLater(16);
						}
						ShowManualPage(PhonePage.Home, "Home");
						Refresh();
						PrologObjectiveManager.Instance?.NotifySmartphoneOpened();
					}
					else
					{
						_tkBackdrop.pickingMode = Uitk.PickingMode.Ignore;
						if (_tkFrame != null)
						{
							_tkFrame.RemoveFromClassList("phone-frame--open");
							_tkFrame.schedule.Execute(() =>
							{
								if (_toolkitAnimToken == token && !_isToolkitOpen && _tkBackdrop != null)
								{
									_tkBackdrop.RemoveFromClassList("phone-backdrop--visible");
								}
							}).ExecuteLater(145);
						}
						else
						{
							_tkBackdrop.RemoveFromClassList("phone-backdrop--visible");
						}
					}
				}
				return;
			}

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
				PrologObjectiveManager.Instance?.NotifySmartphoneOpened();
			}
		}

		private void ApplyToolkitSafeAreaIfNeeded(bool force = false)
		{
			if (_tkBackdrop == null || _tkBackdrop.panel == null) return;
			Rect safe = Screen.safeArea;
			int w = Screen.width;
			int h = Screen.height;
			if (w <= 0 || h <= 0) return;
			if (!force && safe == _lastSafeArea && w == _lastScreenSize.x && h == _lastScreenSize.y) return;

			_lastSafeArea = safe;
			_lastScreenSize = new Vector2Int(w, h);

			Rect panelRect = _tkBackdrop.panel.visualTree.layout;
			float pw = panelRect.width > 0f ? panelRect.width : 1920f;
			float ph = panelRect.height > 0f ? panelRect.height : 1080f;

			float left = Mathf.Max(0f, (safe.xMin / w) * pw);
			float right = Mathf.Max(0f, ((w - safe.xMax) / w) * pw);
			float bottom = Mathf.Max(0f, (safe.yMin / h) * ph);
			float top = Mathf.Max(0f, ((h - safe.yMax) / h) * ph);

			_tkBackdrop.style.paddingLeft = left;
			_tkBackdrop.style.paddingRight = right;
			_tkBackdrop.style.paddingTop = top;
			_tkBackdrop.style.paddingBottom = bottom;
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
				const string msg = "Tutup warung terlebih dahulu sebelum menata ulang peralatan dapur.";
				if (noticeText != null) noticeText.text = msg;
				if (_tkNoticeText != null) _tkNoticeText.text = msg;
				ShowManualPage(PhonePage.Notice, "Atur Dapur");
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			SetPhoneOpen(false);
			KitchenEditModeController.Instance?.SetEditMode(true);
		}

		private void OpenOjolFromPhone()
		{
			if (!IsInsideKios)
			{
				ShowOutsideKiosNotice("Orderan Ojol");
				return;
			}

			ShowManualPage(PhonePage.Ojol, "Orderan Ojol");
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
			const string msg = "Fitur ini hanya bisa digunakan di dalam Kios.";
			if (noticeText != null)
			{
				noticeText.text = msg;
			}
			if (_tkNoticeText != null)
			{
				_tkNoticeText.text = msg;
			}
			ShowManualPage(PhonePage.Notice, featureTitle);
		}

		private void RefreshKiosOnlyButtonStates()
		{
			bool insideKios = IsInsideKios;
			SetDimmedButtonState(appAturDapurButton, insideKios);
			SetDimmedButtonState(appUpgradeButton, insideKios);
			SetDimmedButtonState(navUpgradeButton, insideKios);

			if (_usingToolkit)
			{
				_tkAppDapurBtn?.EnableInClassList("app-card--dimmed", !insideKios);
				_tkAppUpgradeBtn?.EnableInClassList("app-card--dimmed", !insideKios);
				_tkAppOjolBtn?.EnableInClassList("app-card--dimmed", !insideKios);
				_tkNavUpgradeBtn?.EnableInClassList("nav-tab--dimmed", !insideKios);
			}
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
			if (IsPhoneOpen && page != _currentPage)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiPageFlip);
			}
			_currentPage = page;
			bool isHome = page == PhonePage.Home;

			if (_usingToolkit)
			{
				SetTkVisible(_tkHomePage, isHome);
				if (_tkSubContainer != null) _tkSubContainer.EnableInClassList("subpage-container--visible", !isHome);
				if (_tkSubTitleText != null) _tkSubTitleText.text = title;
				if (_tkBackHomeBtn != null) _tkBackHomeBtn.text = "← Home";

				SetTkSubPageVisible(_tkAturHargaPage, page == PhonePage.AturHarga);
				SetTkSubPageVisible(_tkUpgradePage, page == PhonePage.Upgrade);
				SetTkSubPageVisible(_tkStokPage, page == PhonePage.Stok);
				SetTkSubPageVisible(_tkResepPage, page == PhonePage.Resep);
				SetTkSubPageVisible(_tkStatPage, page == PhonePage.Stat);
				SetTkSubPageVisible(_tkBankPage, page == PhonePage.Bank);
				SetTkSubPageVisible(_tkOjolPage, page == PhonePage.Ojol);
				SetTkSubPageVisible(_tkSettingsPage, page == PhonePage.Settings);
				SetTkSubPageVisible(_tkNoticePage, page == PhonePage.Notice);

				UpdateToolkitBottomNavHighlight(page);

				if (page == PhonePage.Resep)
				{
					_selectedRecipe = null;
					ResetDetailNoticeToRule();
				}

				Refresh();
				return;
			}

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

		private static void SetTkVisible(Uitk.VisualElement el, bool visible)
		{
			if (el == null) return;
			el.style.display = visible ? Uitk.DisplayStyle.Flex : Uitk.DisplayStyle.None;
		}

		private static void SetTkSubPageVisible(Uitk.VisualElement el, bool visible)
		{
			if (el == null) return;
			el.EnableInClassList("sub-page--visible", visible);
		}

		private void UpdateToolkitBottomNavHighlight(PhonePage page)
		{
			_tkNavHomeBtn?.EnableInClassList("nav-tab--active", page == PhonePage.Home);
			_tkNavHargaBtn?.EnableInClassList("nav-tab--active", page == PhonePage.AturHarga);
			_tkNavStokBtn?.EnableInClassList("nav-tab--active", page == PhonePage.Stok);
			_tkNavUpgradeBtn?.EnableInClassList("nav-tab--active", page == PhonePage.Upgrade);
			_tkNavStatBtn?.EnableInClassList("nav-tab--active", page == PhonePage.Stat);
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
			if (!_usingToolkit && _phoneOverlay == null) return;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
			bool next = !IsPhoneOpen;
			if (_isManualCanvas) SetPhoneOpen(next);
			else if (_phoneOverlay != null)
			{
				_phoneOverlay.SetActive(next);
				if (next)
				{
					Refresh();
					PrologObjectiveManager.Instance?.NotifySmartphoneOpened();
				}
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
			if (_subscribedOjol != null)
			{
				_subscribedOjol.OnOrdersChanged -= HandleOjolOrdersChanged;
				_subscribedOjol = null;
			}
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
			if (_suppressSessionRefresh || !_isManualCanvas || !IsPhoneOpen)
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
				SetPhoneOpen(false);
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
			if (_tkMoneyText != null)
			{
				_tkMoneyText.text = $"Kas: Rp {GetCurrentMoney():N0}";
			}

			if (_menu != null)
			{
				string stoveInfo = $"KOMPOR WOK LV {_menu.StoveLevel}\nMenu: {_menu.UnlockedMenuSummary}";
				ApplyRow(_stoveRow, stoveInfo, _menu.IsMaxLevel, _menu.NextUpgradeCost);
				ApplyToolkitUpgradeRow(_tkStoveInfoText, _tkStoveUpgradeBtn, stoveInfo, _menu.IsMaxLevel, _menu.NextUpgradeCost);
			}

			if (_riceCooker != null)
			{
				string cookerInfo = $"RICE COOKER LV {_riceCooker.CookerLevel}\nKapasitas: {_riceCooker.MaxCapacityKg} kg ({_riceCooker.MaxCapacityKg * _riceCooker.PortionsPerKg} nasi)";
				ApplyRow(_cookerRow, cookerInfo, _riceCooker.IsMaxLevel, _riceCooker.NextUpgradeCost);
				ApplyToolkitUpgradeRow(_tkCookerInfoText, _tkCookerUpgradeBtn, cookerInfo, _riceCooker.IsMaxLevel, _riceCooker.NextUpgradeCost);
			}

			if (_stock != null)
			{
				var chiller = _stock.GetContainer("chiller");
				if (chiller != null)
				{
					int slowPct = Mathf.RoundToInt((1f - chiller.CurrentFreshnessMultiplier) * 100f);
					string chInfo = $"CHILLER LV {chiller.level}\nSlot: {_stock.GetUsedSlots("chiller")}/{chiller.capacitySlots} | Awet +{slowPct}%";
					ApplyRow(_chillerRow, chInfo, chiller.IsMaxLevel, chiller.NextUpgradeCost);
					ApplyToolkitUpgradeRow(_tkChillerInfoText, _tkChillerUpgradeBtn, chInfo, chiller.IsMaxLevel, chiller.NextUpgradeCost);
				}

				var pantry = _stock.GetContainer("pantry");
				if (pantry != null)
				{
					string paInfo = $"PANTRY LV {pantry.level}\nSlot Bahan Kering: {_stock.GetUsedSlots("pantry")}/{pantry.capacitySlots}";
					ApplyRow(_pantryRow, paInfo, pantry.IsMaxLevel, pantry.NextUpgradeCost);
					ApplyToolkitUpgradeRow(_tkPantryInfoText, _tkPantryUpgradeBtn, paInfo, pantry.IsMaxLevel, pantry.NextUpgradeCost);
				}

				RefreshStockText();
			}
			else if (!_isManualCanvas)
			{
				RefreshStockText();
			}

			RefreshOjolCounterUpgradeRow();

			if (_usingToolkit)
			{
				if (_currentPage == PhonePage.AturHarga) RefreshToolkitPriceRows();
				if (_currentPage == PhonePage.Stok) RefreshToolkitStokPage();
				RefreshToolkitEventBanners();
				RefreshOjolBadges();
				if (_currentPage == PhonePage.Resep) RefreshToolkitResepPage();
				if (_currentPage == PhonePage.Stat) RefreshToolkitStatText();
				if (_currentPage == PhonePage.Ojol) RefreshToolkitOjolPage();
				if (_currentPage == PhonePage.Bank) RefreshToolkitBankPage();
				if (_currentPage == PhonePage.Settings) SyncAudioSliders();
			}
			else if (_isManualCanvas)
			{
				if (_currentPage == PhonePage.AturHarga) RefreshPriceRows();
				if (_currentPage == PhonePage.Stok) RefreshStockRows();
				if (_currentPage == PhonePage.Resep) RefreshResepPage();
				if (_currentPage == PhonePage.Stat) RefreshStatText();
			}
		}

		private void HandleBankPayDebt(int requestedAmount)
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || session.CurrentData == null) return;

			if (session.CurrentData.debtRemaining <= 0)
			{
				SetBankFeedback("Hutang Orang Tua sudah lunas!", false);
				RefreshToolkitBankPage();
				return;
			}

			int targetAmount = requestedAmount == int.MaxValue
				? session.CurrentData.debtRemaining
				: Mathf.Min(requestedAmount, session.CurrentData.debtRemaining);

			if (!session.TryPayDebt(targetAmount, out int paid))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetBankFeedback($"Uang tidak cukup! Butuh Rp {targetAmount:N0}.", true);
				RefreshToolkitBankPage();
				return;
			}

			if (session.CurrentData.debtRemaining <= 0)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
				SetBankFeedback($"Lunas! Terima kasih telah membayar Rp {paid:N0}.", false);
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.cashRegister);
				SetBankFeedback($"Cicilan Rp {paid:N0} berhasil dibayar!", false);
			}
			Refresh();
		}

		private void HandleBankPayRent()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || session.CurrentData == null) return;

			int rent = Mathf.Max(0, session.CurrentData.weeklyRentAmount);
			if (!session.TryPayWeeklyRent(out int paid))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetBankFeedback($"Uang kurang untuk sewa minggu ini (Rp {rent:N0}).", true);
				RefreshToolkitBankPage();
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.cashRegister);
			SetBankFeedback($"Sewa Rp {paid:N0} lunas! Berikutnya Hari ke-{session.CurrentData.nextRentDueDay}.", false);
			Refresh();
		}

		private void SetBankFeedback(string message, bool isError)
		{
			_bankFeedbackMessage = message;
			_bankFeedbackIsError = isError;
		}

		private void RefreshToolkitBankPage()
		{
			GameSessionManager session = GameSessionManager.Instance;
			GameSaveData data = session != null ? session.CurrentData : null;
			int debtRem = data != null ? Mathf.Max(0, data.debtRemaining) : GameSaveData.DefaultInitialDebt;
			int debtTotal = data != null ? Mathf.Max(GameSaveData.DefaultInitialDebt, data.debtTotal, debtRem) : GameSaveData.DefaultInitialDebt;
			int paid = Mathf.Max(0, debtTotal - debtRem);
			float ratio = debtTotal > 0 ? Mathf.Clamp01((float)paid / debtTotal) : 1f;
			int pct = Mathf.RoundToInt(ratio * 100f);
			int money = GetCurrentMoney();
			bool isPaidOff = debtRem <= 0;

			if (_tkBankDebtRemainingText != null)
			{
				_tkBankDebtRemainingText.text = isPaidOff ? "LUNAS!" : $"Rp {debtRem:N0}";
				_tkBankDebtRemainingText.EnableInClassList("bank-big-amount--paid", isPaidOff);
			}
			if (_tkBankDebtBadge != null)
			{
				_tkBankDebtBadge.text = isPaidOff ? "LUNAS" : "CICILAN";
				_tkBankDebtBadge.EnableInClassList("bank-badge--paid", isPaidOff);
				_tkBankDebtBadge.EnableInClassList("bank-badge--debt", !isPaidOff);
			}
			if (_tkBankDebtProgressText != null)
			{
				_tkBankDebtProgressText.text = $"Terbayar: Rp {paid:N0} / Rp {debtTotal:N0} ({pct}%)";
			}
			if (_tkBankDebtProgressFill != null)
			{
				_tkBankDebtProgressFill.style.width = new Uitk.Length(ratio * 100f, Uitk.LengthUnit.Percent);
			}

			if (_tkBankPay50Btn != null) _tkBankPay50Btn.SetEnabled(!isPaidOff && money >= Mathf.Min(50000, debtRem));
			if (_tkBankPay100Btn != null) _tkBankPay100Btn.SetEnabled(!isPaidOff && money >= Mathf.Min(100000, debtRem));
			if (_tkBankPayAllBtn != null) _tkBankPayAllBtn.SetEnabled(!isPaidOff && money >= debtRem);

			if (_tkBankFeedbackText != null)
			{
				bool hasMsg = !string.IsNullOrEmpty(_bankFeedbackMessage);
				_tkBankFeedbackText.text = _bankFeedbackMessage;
				_tkBankFeedbackText.EnableInClassList("bank-feedback-text--visible", hasMsg);
				_tkBankFeedbackText.EnableInClassList("bank-feedback-text--error", _bankFeedbackIsError);
			}

			// Sewa mingguan
			int day = data != null ? Mathf.Max(1, data.dayNumber) : 1;
			int dueDay = data != null && data.nextRentDueDay > 0 ? data.nextRentDueDay : 7;
			int rentAmt = data != null && data.weeklyRentAmount > 0 ? data.weeklyRentAmount : GameSaveData.DefaultWeeklyRent;
			int daysLeft = dueDay - day;

			if (_tkBankRentDueText != null)
			{
				_tkBankRentDueText.text = daysLeft <= 0
					? $"Jatuh tempo HARI INI! (Hari ke-{dueDay})"
					: $"Jatuh tempo: Hari ke-{dueDay} ({daysLeft} hari lagi)";
			}
			if (_tkBankRentAmountText != null)
			{
				_tkBankRentAmountText.text = rentAmt == 750000
					? "Sewa Kios & Kos: Rp 750.000 / minggu (Kios 500rb + Kos 250rb)"
					: $"Sewa Kios & Kos: Rp {rentAmt:N0} / minggu";
			}
			if (_tkBankRentBadge != null)
			{
				bool overdue = daysLeft <= 0;
				bool soon = daysLeft > 0 && daysLeft <= 2;
				_tkBankRentBadge.text = overdue ? "JATUH TEMPO" : (soon ? "SEGERA" : "AMAN");
				_tkBankRentBadge.EnableInClassList("bank-badge--debt", overdue);
				_tkBankRentBadge.EnableInClassList("bank-badge--warn", soon);
				_tkBankRentBadge.EnableInClassList("bank-badge--safe", !overdue && !soon);
			}
			if (_tkBankPayRentBtn != null)
			{
				_tkBankPayRentBtn.text = $"Bayar Sewa (Rp {rentAmt:N0})";
				_tkBankPayRentBtn.SetEnabled(money >= rentAmt);
			}
		}

		private void SyncAudioSliders()
		{
			float sfx = AudioManager.Instance != null
				? AudioManager.Instance.SfxVolume
				: Mathf.Clamp01(PlayerPrefs.GetFloat(AudioManager.SfxVolumePrefKey, 1f));
			float bgm = AudioManager.Instance != null
				? AudioManager.Instance.BgmVolume
				: Mathf.Clamp01(PlayerPrefs.GetFloat(AudioManager.BgmVolumePrefKey, 1f));

			_tkSfxSlider?.SetValueWithoutNotify(sfx);
			_tkBgmSlider?.SetValueWithoutNotify(bgm);
			if (_tkSfxValue != null) _tkSfxValue.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
			if (_tkBgmValue != null) _tkBgmValue.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
		}

		private void ApplyToolkitUpgradeRow(Uitk.Label infoLbl, Uitk.Button btn, string info, bool isMax, int cost)
		{
			if (infoLbl != null) infoLbl.text = info;
			if (btn == null) return;

			if (isMax)
			{
				btn.SetEnabled(false);
				btn.AddToClassList("btn-disabled");
				btn.text = "MAX\nLEVEL";
				return;
			}

			bool affordable = GetCurrentMoney() >= cost;
			btn.SetEnabled(affordable);
			btn.EnableInClassList("btn-disabled", !affordable);
			btn.text = $"UPGRADE\nRp {cost:N0}";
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

			if (_usingToolkit) RefreshToolkitPriceRows();
			else RefreshPriceRows();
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
			if (_usingToolkit)
			{
				if (_currentPage == PhonePage.Resep && _selectedRecipe != null)
				{
					ShowResepList();
					return;
				}
				ShowManualPage(PhonePage.Home, "Home");
				return;
			}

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
			if (_usingToolkit) RefreshToolkitResepPage();
			else RefreshResepPage();
		}

		private void OpenResepDetail(RecipeDefinition recipe)
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiPageFlip);
			_selectedRecipe = recipe;
			ResetDetailNoticeToRule();
			if (_usingToolkit) RefreshToolkitResepPage();
			else RefreshResepPage();
		}

		private void ResetDetailNoticeToRule()
		{
			if (_tkResepDetailNoticeText != null)
			{
				_tkResepDetailNoticeText.text = "Minimal 1 menu terbuka wajib tetap ON";
				_tkResepDetailNoticeText.style.color = (Color)new Color32(117, 79, 52, 255);
				_tkResepDetailNoticeText.style.display = Uitk.DisplayStyle.Flex;
			}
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
			if (_usingToolkit) RefreshToolkitResepPage();
			else RefreshResepPage();
		}

		private void ShowResepToggleError(string err)
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			if (_tkResepDetailNoticeText != null)
			{
				_tkResepDetailNoticeText.text = err;
				_tkResepDetailNoticeText.style.color = (Color)new Color32(201, 74, 56, 255);
				_tkResepDetailNoticeText.style.display = Uitk.DisplayStyle.Flex;
			}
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

			if (_tkResepDetailView != null) _tkResepDetailView.scrollOffset = Vector2.zero;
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
					int displayPrice = GetEffectiveMenuPrice(recipe);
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

		// =====================================================================
		// UI Toolkit Renderers (Cosmetic Cozy Warung Modal + 100% Live Logic)
		// =====================================================================

		private void RefreshToolkitPriceRows()
		{
			ResolveDependencies();
			if (_tkPriceScrollView == null) return;
			_tkPriceScrollView.scrollOffset = Vector2.zero;
			_tkPriceScrollView.Clear();

			var qSys = CookingQualitySystem.Instance;
			int skillLv = qSys != null
				? qSys.SkillLevel
				: (GameSessionManager.Instance != null ? Mathf.Max(1, GameSessionManager.Instance.CurrentData.cookingSkillLevel) : 1);

			if (_tkPriceHeaderInfo != null)
			{
				if (qSys != null)
				{
					string expTxt = qSys.IsMaxLevel ? "MAX" : $"EXP {qSys.CurrentExp}/{qSys.ExpNeeded}";
					_tkPriceHeaderInfo.text = $"Skill Masak Lv.{qSys.SkillLevel} ({expTxt})";
				}
				else
				{
					_tkPriceHeaderInfo.text = $"Skill Masak Lv.{skillLv} • Atur harga & pantau HPP";
				}
			}

			RecipeDefinition[] allRecipes = GetAllRecipes();
			if (allRecipes == null) return;

			for (int i = 0; i < allRecipes.Length; i++)
			{
				RecipeDefinition recipe = allRecipes[i];
				if (recipe == null || !IsRecipeUnlockedSafe(recipe)) continue;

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

				var card = new Uitk.VisualElement();
				card.AddToClassList("price-row-card");

				var topRow = new Uitk.VisualElement();
				topRow.AddToClassList("price-row-top");

				var iconBox = new Uitk.VisualElement();
				iconBox.AddToClassList("item-icon-box");
				var iconImg = new Uitk.VisualElement();
				iconImg.AddToClassList("item-icon-img");
				ApplySpriteOrColor(iconImg, recipe.Icon, recipe.DishColor);
				iconBox.Add(iconImg);
				topRow.Add(iconBox);

				var infoCol = new Uitk.VisualElement();
				infoCol.AddToClassList("item-info");
				var titleLbl = new Uitk.Label(recipe.DisplayName);
				titleLbl.AddToClassList("item-name");
				var hppLbl = new Uitk.Label($"{hppPrefix} | {profitPart}");
				hppLbl.enableRichText = true;
				hppLbl.AddToClassList("item-sub");
				infoCol.Add(titleLbl);
				infoCol.Add(hppLbl);
				topRow.Add(infoCol);
				card.Add(topRow);

				var bottomRow = new Uitk.VisualElement();
				bottomRow.AddToClassList("price-row-bottom");

				var statusLbl = new Uitk.Label(statusTxt);
				statusLbl.AddToClassList("price-demand-lbl");
				statusLbl.style.color = statusCol;
				bottomRow.Add(statusLbl);

				var ctrlRow = new Uitk.VisualElement();
				ctrlRow.AddToClassList("price-controls");

				RecipeDefinition captured = recipe;
				var minusBtn = new Uitk.Button(() => AdjustPrice(captured, -PriceStep)) { text = "-" };
				minusBtn.AddToClassList("tactile-btn-sm");
				minusBtn.AddToClassList("btn-cream");
				minusBtn.AddToClassList("price-step-btn");

				var priceLbl = new Uitk.Label($"Rp {currentPrice:N0}");
				priceLbl.AddToClassList("price-value-lbl");

				var plusBtn = new Uitk.Button(() => AdjustPrice(captured, +PriceStep)) { text = "+" };
				plusBtn.AddToClassList("tactile-btn-sm");
				plusBtn.AddToClassList("btn-matcha");
				plusBtn.AddToClassList("price-step-btn");

				ctrlRow.Add(minusBtn);
				ctrlRow.Add(priceLbl);
				ctrlRow.Add(plusBtn);
				bottomRow.Add(ctrlRow);
				card.Add(bottomRow);

				_tkPriceScrollView.Add(card);
			}
		}

		private void RefreshToolkitStokPage()
		{
			ResolveDependencies();
			if (_tkStokScrollView == null) return;
			_tkStokScrollView.scrollOffset = Vector2.zero;
			_tkStokScrollView.Clear();

			GameSessionManager session = GameSessionManager.Instance;
			if (_stock == null && session == null) return;

			bool isChiller = _activeToolkitStockTab != "pantry";
			int chUsed, chCap, paUsed, paCap, chLv = 1, paLv = 1;
			if (_stock != null)
			{
				chUsed = _stock.GetUsedSlots("chiller");
				chCap = Mathf.Max(1, _stock.GetCapacity("chiller"));
				paUsed = _stock.GetUsedSlots("pantry");
				paCap = Mathf.Max(1, _stock.GetCapacity("pantry"));
				chLv = _stock.GetLevel("chiller");
				paLv = _stock.GetLevel("pantry");
			}
			else
			{
				var data = session.CurrentData;
				chLv = Mathf.Max(1, data.chillerLevel);
				paLv = Mathf.Max(1, data.pantryLevel);
				chUsed = CountClassifiedSlots(data.chillerStock, data.pantryStock, "chiller");
				chCap = Mathf.Max(1, 4 + (chLv - 1) * 2);
				paUsed = CountClassifiedSlots(data.pantryStock, data.chillerStock, "pantry");
				paCap = Mathf.Max(1, 4 + (paLv - 1) * 2);
			}

			if (_tkStokTabChillerBtn != null)
			{
				_tkStokTabChillerBtn.text = $"Chiller ({chUsed}/{chCap})";
				_tkStokTabChillerBtn.EnableInClassList("stok-tab--chiller-active", isChiller);
			}
			if (_tkStokTabPantryBtn != null)
			{
				_tkStokTabPantryBtn.text = $"Pantry ({paUsed}/{paCap})";
				_tkStokTabPantryBtn.EnableInClassList("stok-tab--pantry-active", !isChiller);
			}

			int activeUsed = isChiller ? chUsed : paUsed;
			int activeCap = isChiller ? chCap : paCap;
			int activeLv = isChiller ? chLv : paLv;

			if (_tkStokCapTitle != null)
			{
				_tkStokCapTitle.text = isChiller
					? $"Kapasitas Chiller Lv.{activeLv}"
					: $"Kapasitas Pantry Lv.{activeLv}";
			}
			if (_tkStokCapValue != null)
			{
				_tkStokCapValue.text = $"{activeUsed} / {activeCap} slot";
			}
			if (_tkStokCapFill != null)
			{
				float pct = Mathf.Clamp01((float)activeUsed / Mathf.Max(1, activeCap)) * 100f;
				_tkStokCapFill.style.width = Uitk.Length.Percent(pct);
				_tkStokCapFill.EnableInClassList("bar-fill--pantry", !isChiller);
			}

			if (_tkStokBagBanner != null)
			{
				string bagText = BuildShoppingBagBannerText(session);
				bool showBag = !string.IsNullOrEmpty(bagText);
				_tkStokBagBanner.style.display = showBag ? Uitk.DisplayStyle.Flex : Uitk.DisplayStyle.None;
				if (showBag) _tkStokBagBanner.text = bagText;
			}

			string targetContainer = isChiller ? "chiller" : "pantry";
			string categorySub = isChiller ? "Bahan Segar / Chiller" : "Bahan Kering / Pantry";
			bool any = false;

			if (_stock != null)
			{
				var map = _stock.GetRawStockMap(targetContainer);
				if (map != null)
				{
					foreach (KeyValuePair<string, int> kv in map)
					{
						if (kv.Value <= 0) continue;
						IngredientDefinition def = ResolveIngredient(kv.Key);
						if (def != null && !string.Equals(def.PreferredContainerId, targetContainer, StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						any = true;
						_stock.GetStarCounts(targetContainer, kv.Key, kv.Value, out int g1, out int g2, out int g3);
						string gradeSummary = FormatGradeSummary(g1, g2, g3, out _);
						AddToolkitStockRow(kv.Key, kv.Value, $"{categorySub} • {gradeSummary}");
					}
				}
			}
			else if (session != null)
			{
				var data = session.CurrentData;
				var primary = isChiller ? data.chillerStock : data.pantryStock;
				var other = isChiller ? data.pantryStock : data.chillerStock;
				var totals = new Dictionary<string, int>();
				AccumulateClassified(primary, primary, targetContainer, totals);
				AccumulateClassified(other, primary, targetContainer, totals);
				foreach (var kv in totals)
				{
					if (kv.Value <= 0) continue;
					any = true;
					AddToolkitStockRow(kv.Key, kv.Value, categorySub);
				}
			}

			if (_tkStokEmptyText != null)
			{
				_tkStokEmptyText.style.display = any ? Uitk.DisplayStyle.None : Uitk.DisplayStyle.Flex;
				if (!any)
				{
					_tkStokEmptyText.text = isChiller ? "Chiller masih kosong" : "Pantry masih kosong";
				}
			}
		}

		private int CountClassifiedSlots(List<StockItemData> primary, List<StockItemData> other, string targetContainer)
		{
			var totals = new Dictionary<string, int>();
			AccumulateClassified(primary, primary, targetContainer, totals);
			AccumulateClassified(other, primary, targetContainer, totals);
			return totals.Count;
		}

		private void AccumulateClassified(
			List<StockItemData> list,
			List<StockItemData> primaryList,
			string targetContainerId,
			Dictionary<string, int> totals)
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

		private string BuildShoppingBagBannerText(GameSessionManager session)
		{
			if (session == null || session.CurrentData.shoppingBag == null || session.CurrentData.shoppingBag.Count == 0)
			{
				return string.Empty;
			}

			List<string> parts = new List<string>();
			var bag = session.CurrentData.shoppingBag;
			for (int i = 0; i < bag.Count; i++)
			{
				if (bag[i] == null || bag[i].quantity <= 0) continue;
				IngredientDefinition def = ResolveIngredient(bag[i].ingredientId);
				string name = def != null ? def.DisplayName : bag[i].ingredientId;
				parts.Add($"{name} ×{bag[i].quantity}");
			}
			return parts.Count > 0 ? $"Di Tas Belanja: {string.Join(", ", parts)}" : string.Empty;
		}

		private void AddToolkitStockRow(string ingredientId, int quantity, string subLabel)
		{
			IngredientDefinition def = ResolveIngredient(ingredientId);
			string displayName = def != null ? def.DisplayName : ingredientId;
			Sprite iconSpr = def != null ? def.Icon : null;
			Color fallbackCol = def != null ? def.VisualColor : new Color32(214, 165, 110, 255);
			string unit = ingredientId.Contains("beras") ? "kg" : "pcs";

			var row = new Uitk.VisualElement();
			row.AddToClassList("stok-row-card");

			var iconBox = new Uitk.VisualElement();
			iconBox.AddToClassList("item-icon-box");
			var iconImg = new Uitk.VisualElement();
			iconImg.AddToClassList("item-icon-img");
			ApplySpriteOrColor(iconImg, iconSpr, fallbackCol);
			iconBox.Add(iconImg);
			row.Add(iconBox);

			var info = new Uitk.VisualElement();
			info.AddToClassList("item-info");
			var nameLbl = new Uitk.Label(displayName);
			nameLbl.AddToClassList("item-name");
			var subLbl = new Uitk.Label(subLabel);
			subLbl.AddToClassList("item-sub");
			info.Add(nameLbl);
			info.Add(subLbl);
			row.Add(info);

			var qtyPill = new Uitk.VisualElement();
			qtyPill.AddToClassList("qty-pill");
			if (quantity <= 2) qtyPill.AddToClassList("qty-pill--low");
			var qtyLbl = new Uitk.Label($"{quantity} {unit}");
			qtyLbl.AddToClassList("qty-pill-text");
			qtyPill.Add(qtyLbl);
			row.Add(qtyPill);

			_tkStokScrollView.Add(row);
		}

		private void RefreshToolkitResepPage()
		{
			ResolveDependencies();
			bool showDetail = _selectedRecipe != null;
			SetTkVisible(_tkResepListView, !showDetail);
			SetTkVisible(_tkResepDetailView, showDetail);

			if (_tkBackHomeBtn != null)
			{
				_tkBackHomeBtn.text = showDetail ? "← Kembali" : "← Home";
			}

			if (_tkResepDetailView != null) _tkResepDetailView.scrollOffset = Vector2.zero;
			if (showDetail)
			{
				RefreshToolkitResepDetail();
			}
			else
			{
				RefreshToolkitResepList();
			}
		}

		private void RefreshToolkitResepList()
		{
			if (_tkResepScrollView == null) return;
			_tkResepScrollView.scrollOffset = Vector2.zero;
			_tkResepScrollView.Clear();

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

			if (_tkResepUnlockedCount != null)
			{
				_tkResepUnlockedCount.text = $"{unlockedTotal} / {sorted.Count}";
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
					var h = new Uitk.Label("MENU TERBUKA");
					h.AddToClassList("resep-section-lbl");
					_tkResepScrollView.Add(h);
					addedUnlockedHeader = true;
				}
				else if (!unlocked && !addedLockedHeader)
				{
					var h = new Uitk.Label("MENU TERKUNCI");
					h.AddToClassList("resep-section-lbl");
					_tkResepScrollView.Add(h);
					addedLockedHeader = true;
				}

				RecipeDefinition captured = recipe;
				var btn = new Uitk.Button(() => OpenResepDetail(captured));
				btn.focusable = false;
				btn.AddToClassList("resep-row-card");
				if (!unlocked) btn.AddToClassList("resep-row-card--locked");

				var iconBox = new Uitk.VisualElement();
				iconBox.AddToClassList("resep-icon-box");
				iconBox.pickingMode = Uitk.PickingMode.Ignore;
				var iconImg = new Uitk.VisualElement();
				iconImg.AddToClassList("resep-icon-img");
				iconImg.pickingMode = Uitk.PickingMode.Ignore;
				ApplySpriteOrColor(iconImg, recipe.Icon, recipe.DishColor);
				iconBox.Add(iconImg);
				btn.Add(iconBox);

				var info = new Uitk.VisualElement();
				info.AddToClassList("item-info");
				info.pickingMode = Uitk.PickingMode.Ignore;
				var nameLbl = new Uitk.Label(recipe.DisplayName);
				nameLbl.AddToClassList("item-name");
				nameLbl.pickingMode = Uitk.PickingMode.Ignore;

				int displayPrice = GetEffectiveMenuPrice(recipe);
				string subStr = unlocked
					? $"{BuildIngredientsComboText(recipe)} • Rp{displayPrice:N0}"
					: MenuProgressionManager.GetUnlockRequirementText(recipe);
				var subLbl = new Uitk.Label(subStr);
				subLbl.AddToClassList("item-sub");
				subLbl.pickingMode = Uitk.PickingMode.Ignore;
				info.Add(nameLbl);
				info.Add(subLbl);
				btn.Add(info);

				string badgeText = !unlocked ? "TERKUNCI" : (selling ? "DIJUAL" : "OFF");
				string badgeClass = !unlocked ? "status-badge--locked" : (selling ? "status-badge--open" : "status-badge--off");
				var badge = new Uitk.Label(badgeText);
				badge.AddToClassList("status-badge");
				badge.AddToClassList(badgeClass);
				badge.pickingMode = Uitk.PickingMode.Ignore;
				btn.Add(badge);

				var arrow = new Uitk.Label(">");
				arrow.AddToClassList("resep-arrow");
				arrow.pickingMode = Uitk.PickingMode.Ignore;
				btn.Add(arrow);

				_tkResepScrollView.Add(btn);
			}
		}

		private void RefreshToolkitResepDetail()
		{
			if (_selectedRecipe == null) return;
			bool unlocked = IsRecipeUnlockedSafe(_selectedRecipe);
			bool selling = unlocked && IsRecipeSellingSafe(_selectedRecipe);

			if (_tkResepDetailIcon != null)
			{
				ApplySpriteOrColor(_tkResepDetailIcon, _selectedRecipe.Icon, _selectedRecipe.DishColor);
			}
			if (_tkResepDetailName != null) _tkResepDetailName.text = _selectedRecipe.DisplayName;

			if (_tkResepDetailStatusBadge != null)
			{
				_tkResepDetailStatusBadge.RemoveFromClassList("status-badge--open");
				_tkResepDetailStatusBadge.RemoveFromClassList("status-badge--off");
				_tkResepDetailStatusBadge.RemoveFromClassList("status-badge--locked");

				if (!unlocked)
				{
					_tkResepDetailStatusBadge.AddToClassList("status-badge--locked");
					_tkResepDetailStatusBadge.text = "TERKUNCI";
				}
				else if (selling)
				{
					_tkResepDetailStatusBadge.AddToClassList("status-badge--open");
					_tkResepDetailStatusBadge.text = "TERBUKA • DIJUAL";
				}
				else
				{
					_tkResepDetailStatusBadge.AddToClassList("status-badge--off");
					_tkResepDetailStatusBadge.text = "TERBUKA • OFF";
				}
			}

			if (_tkResepDetailPriceChip != null)
			{
				_tkResepDetailPriceChip.text = $"Rp {GetEffectiveMenuPrice(_selectedRecipe):N0}";
			}
			if (_tkResepDetailCookChip != null)
			{
				_tkResepDetailCookChip.text = $"{_selectedRecipe.CookDuration:0.0}s • Gosong +{_selectedRecipe.BurnGraceDuration:0.0}s";
			}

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

			SetTkComboSlot(_tkComboIng1Icon, _tkComboIng1Text, ing1 != null ? ing1.Icon : null, ing1 != null ? ing1.VisualColor : new Color32(214, 165, 110, 255), ing1 != null ? ing1.DisplayName : "-");
			SetTkComboSlot(_tkComboIng2Icon, _tkComboIng2Text, ing2 != null ? ing2.Icon : null, ing2 != null ? ing2.VisualColor : new Color32(214, 165, 110, 255), ing2 != null ? ing2.DisplayName : "-");
			SetTkComboSlot(_tkComboResultIcon, _tkComboResultText, _selectedRecipe.Icon, _selectedRecipe.DishColor, _selectedRecipe.DisplayName);

			if (_tkResepDetailUnlockText != null)
			{
				_tkResepDetailUnlockText.text = MenuProgressionManager.GetUnlockRequirementText(_selectedRecipe);
			}

			if (_tkResepSellToggleBtn != null)
			{
				SetTkVisible(_tkResepSellToggleBtn, unlocked);
				_tkResepSellToggleBtn.EnableInClassList("btn-matcha", selling);
				_tkResepSellToggleBtn.EnableInClassList("btn-terracotta", !selling);
				_tkResepSellToggleBtn.text = selling ? "JUAL MENU INI : ON" : "JUAL MENU INI : OFF";
			}
			if (_tkResepDetailNoticeText != null)
			{
				SetTkVisible(_tkResepDetailNoticeText, unlocked);
			}

			int effectivePrice = GetEffectiveMenuPrice(_selectedRecipe);
			bool hasStockGrade = CookingQualitySystem.TryGetAverageStockStarForRecipe(_selectedRecipe, _stock, out float avgStockStar);
			int hppRef;
			string hppText;
			if (hasStockGrade)
			{
				int stockGrade = CookingQualitySystem.RoundDishGrade(avgStockStar);
				hppRef = CalculateRecipeHppForGrade(_selectedRecipe, stockGrade);
				hppText = $"Rp {hppRef:N0} (★{stockGrade})";
			}
			else
			{
				GetRecipeHppRange(_selectedRecipe, out int minHpp, out int maxHpp, out int star1Hpp);
				hppRef = star1Hpp;
				hppText = minHpp == maxHpp
					? $"Rp {minHpp:N0}"
					: $"Rp {minHpp:N0}–{maxHpp:N0}";
			}

			int profit = effectivePrice - hppRef;
			if (_tkResepMarginHpp != null) _tkResepMarginHpp.text = hppText;
			if (_tkResepMarginPrice != null) _tkResepMarginPrice.text = $"Rp {effectivePrice:N0}";
			if (_tkResepMarginProfit != null)
			{
				_tkResepMarginProfit.text = profit >= 0
					? $"+Rp {profit:N0}"
					: $"-Rp {Mathf.Abs(profit):N0}";
				_tkResepMarginProfit.style.color = (Color)(profit >= 0
					? new Color32(79, 138, 91, 255)
					: new Color32(201, 74, 56, 255));
			}

			if (_tkResepMarginTips != null)
			{
				bool needsRice = (ing1 != null && string.Equals(ing1.IngredientId, "nasi_raw", StringComparison.OrdinalIgnoreCase))
					|| (ing2 != null && string.Equals(ing2.IngredientId, "nasi_raw", StringComparison.OrdinalIgnoreCase));
				string stepRice = needsRice ? "1. Masak Beras di Rice Cooker jadi Nasi.\n" : string.Empty;
				string stepPrep = needsRice
					? "2. Gabung bahan di Prep Station.\n"
					: "1. Gabung 2 bahan di Prep Station.\n";
				string stepWok = needsRice
					? $"3. Masak di Kompor Wok ({_selectedRecipe.CookDuration:0.0} dtk, gosong +{_selectedRecipe.BurnGraceDuration:0.0} dtk)."
					: $"2. Masak di Kompor Wok ({_selectedRecipe.CookDuration:0.0} dtk, gosong +{_selectedRecipe.BurnGraceDuration:0.0} dtk).";
				_tkResepMarginTips.text = stepRice + stepPrep + stepWok;
			}
		}

		private void RefreshToolkitStatText()
		{
			GameSessionManager session = GameSessionManager.Instance;
			float ratingVal = _rating != null ? _rating.Rating : (session != null ? session.CurrentData.rating : 0f);
			string ratingStr = ratingVal > 0f ? $"{ratingVal:F1} / 10" : "-";
			int served = _queue != null ? _queue.ServedCount : 0;
			int lost = _queue != null ? _queue.LostCount : 0;
			int money = GetCurrentMoney();
			int day = _dayManager != null ? _dayManager.DayNumber : (session != null ? session.DayNumber : 1);

			if (_tkStatDayValue != null) _tkStatDayValue.text = $"Hari ke-{day}";
			if (_tkStatRatingValue != null) _tkStatRatingValue.text = ratingStr;
			if (_tkStatServedValue != null) _tkStatServedValue.text = $"{served} orang";
			if (_tkStatLostValue != null) _tkStatLostValue.text = $"{lost} orang";
			if (_tkStatMoneyValue != null) _tkStatMoneyValue.text = $"Rp {money:N0}";
			RefreshToolkitEventBanners();
		}

		private void RefreshToolkitEventBanners()
		{
			CustomerFlowEventManager flow = FindAnyObjectByType<CustomerFlowEventManager>();
			int day = _dayManager != null ? _dayManager.DayNumber : (GameSessionManager.Instance != null ? GameSessionManager.Instance.DayNumber : 1);
			BusinessEventDefinition ev = (flow != null && flow.CurrentEvent != null)
				? flow.CurrentEvent
				: BusinessCalendar.ResolveEvent(day);

			string title = ev != null ? ev.displayName : "Hari Biasa";
			string badge = (ev != null && !string.IsNullOrWhiteSpace(ev.badgeText)) ? ev.badgeText : "NORMAL";
			string tip = (ev != null && !string.IsNullOrWhiteSpace(ev.strategyTip))
				? ev.strategyTip
				: (ev != null ? ev.description : "Cek stok Chiller & Pantry sebelum buka kios.");
			Color badgeColor = ev != null ? ev.accentColor : new Color32(227, 155, 59, 255);

			if (_tkHomeEventTitle != null) _tkHomeEventTitle.text = title;
			if (_tkHomeEventBadge != null)
			{
				_tkHomeEventBadge.text = badge;
				_tkHomeEventBadge.style.backgroundColor = badgeColor;
			}
			if (_tkHomeEventTip != null) _tkHomeEventTip.text = tip;

			if (_tkStatEventTitle != null) _tkStatEventTitle.text = title;
			if (_tkStatEventBadge != null)
			{
				_tkStatEventBadge.text = badge;
				_tkStatEventBadge.style.backgroundColor = badgeColor;
			}
			if (_tkStatEventTip != null) _tkStatEventTip.text = tip;
		}

		private void HandleOjolOrdersChanged()
		{
			RefreshOjolBadges();
			if (_usingToolkit && _isToolkitOpen && _currentPage == PhonePage.Ojol)
			{
				RefreshToolkitOjolPage();
			}
		}

		private void RefreshOjolBadges()
		{
			int pending = OjolOrderManager.Instance != null ? OjolOrderManager.Instance.PendingCount : 0;

			if (_tkAppOjolBadge != null)
			{
				_tkAppOjolBadge.text = pending.ToString();
				_tkAppOjolBadge.style.display = pending > 0 ? Uitk.DisplayStyle.Flex : Uitk.DisplayStyle.None;
			}

			EnsureHpButtonBadge();
			if (_hpOjolBadgeGo != null)
			{
				_hpOjolBadgeGo.SetActive(pending > 0);
				if (_hpOjolBadgeText != null) _hpOjolBadgeText.text = pending.ToString();
			}
		}

		private void EnsureHpButtonBadge()
		{
			if (_hpOjolBadgeGo != null || openPhoneButton == null) return;

			Transform existing = openPhoneButton.transform.Find("HpOjolBadge");
			if (existing != null)
			{
				_hpOjolBadgeGo = existing.gameObject;
				_hpOjolBadgeText = existing.GetComponentInChildren<Text>();
				return;
			}

			Image badgeImg = RuntimeUiFactory.CreateImage(openPhoneButton.transform, "HpOjolBadge", new Color32(216, 67, 54, 255), false);
			if (RuntimeUiFactory.CozyCircleSprite != null) badgeImg.sprite = RuntimeUiFactory.CozyCircleSprite;
			RuntimeUiFactory.SetRect(
				badgeImg.rectTransform,
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(0.5f, 0.5f),
				new Vector2(-4f, -4f),
				new Vector2(34f, 34f));

			Text txt = RuntimeUiFactory.CreateText(badgeImg.transform, "Count", "0", 19, Color.white, TextAnchor.MiddleCenter);
			txt.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.Stretch(txt.rectTransform);

			_hpOjolBadgeGo = badgeImg.gameObject;
			_hpOjolBadgeText = txt;
			_hpOjolBadgeGo.SetActive(false);
		}

		private void HandleBuyOjolCounter()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || session.CurrentData == null) return;
			int cost = OjolOrderManager.Instance != null ? OjolOrderManager.Instance.OjolCounterCost : GameSaveData.DefaultOjolCounterCost;
			if (session.HasOjolCounter) return;

			if (session.TryPurchaseOjolCounter(cost))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
				KitchenEditModeController.Instance?.ShowToast("Counter Pickup Ojol terpasang! Order Ojol aktif.", 3.0f);
				Refresh();
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				KitchenEditModeController.Instance?.ShowToast($"Uang tidak cukup (butuh Rp {cost:N0}).", 2.2f);
			}
		}

		private void RefreshOjolCounterUpgradeRow()
		{
			if (_tkOjolCounterInfoText == null && _tkOjolCounterUpgradeBtn == null) return;
			GameSessionManager session = GameSessionManager.Instance;
			bool hasCounter = session != null && session.HasOjolCounter;
			bool unlocked = session != null && session.IsOjolUnlocked;
			int cost = OjolOrderManager.Instance != null ? OjolOrderManager.Instance.OjolCounterCost : GameSaveData.DefaultOjolCounterCost;

			if (_tkOjolCounterInfoText != null)
			{
				_tkOjolCounterInfoText.text = hasCounter
					? "COUNTER PICKUP OJOL\nSudah terpasang (3 slot)"
					: "COUNTER PICKUP OJOL\nMeja khusus ambil driver Ojol";
			}

			if (_tkOjolCounterUpgradeBtn != null)
			{
				if (hasCounter)
				{
					_tkOjolCounterUpgradeBtn.text = "TERPASANG";
					_tkOjolCounterUpgradeBtn.SetEnabled(false);
				}
				else
				{
					_tkOjolCounterUpgradeBtn.text = unlocked ? $"BELI Rp {cost:N0}" : $"BELI Rp {cost:N0}";
					_tkOjolCounterUpgradeBtn.SetEnabled(GetCurrentMoney() >= cost);
				}
			}
		}

		private void RefreshToolkitOjolPage()
		{
			if (_tkOjolScrollView == null) return;
			_tkOjolScrollView.Clear();

			OjolOrderManager mgr = OjolOrderManager.Instance;
			GameSessionManager session = GameSessionManager.Instance;
			float feeRatio = mgr != null ? mgr.AppFeeRatio : 0.20f;
			int feePct = Mathf.RoundToInt(feeRatio * 100f);

			bool isUnlocked = session != null && session.IsOjolUnlocked;
			bool hasCounter = session != null && session.HasOjolCounter;
			bool activeMerchant = isUnlocked && hasCounter;

			if (_tkOjolEmptyText != null)
			{
				_tkOjolEmptyText.style.display = Uitk.DisplayStyle.None;
			}

			if (!activeMerchant)
			{
				if (_tkOjolHeaderInfo != null) _tkOjolHeaderInfo.text = "Merchant Ojol • Belum Aktif";

				float curRating = 0.5f;
				int unlockedMenus = 1;
				int curDay = 1;
				if (mgr != null) mgr.AreStoryRequirementsMet(out curRating, out unlockedMenus, out curDay);
				else if (session != null && session.CurrentData != null)
				{
					curRating = session.CurrentData.rating;
					curDay = session.CurrentData.dayNumber;
				}
				float minRating = mgr != null ? mgr.MinRatingToUnlock : 4.8f;
				int minMenus = mgr != null ? mgr.MinUnlockedMenusToUnlock : 3;
				int minDay = mgr != null ? mgr.MinDayToUnlock : 3;
				int counterCost = mgr != null ? mgr.OjolCounterCost : GameSaveData.DefaultOjolCounterCost;

				var lockCard = new Uitk.VisualElement();
				lockCard.AddToClassList("merchant-lock-card");

				var stamp = new Uitk.Label("BELUM TERBUKA");
				stamp.AddToClassList("merchant-lock-stamp");
				lockCard.Add(stamp);

				var h = new Uitk.Label("Syarat Daftar Merchant Ojol");
				h.AddToClassList("merchant-lock-title");
				lockCard.Add(h);

				var desc = new Uitk.Label("Penuhi syarat berikut & pasang Counter Pickup Ojol untuk menerima order online:");
				desc.AddToClassList("merchant-lock-desc");
				lockCard.Add(desc);

				AddOjolReqRow(lockCard, $"Rating Warung min. {minRating:0.0}", $"{curRating:0.0} / {minRating:0.0}", curRating >= minRating || isUnlocked);
				AddOjolReqRow(lockCard, $"Menu terbuka min. {minMenus} menu", $"{unlockedMenus} / {minMenus}", unlockedMenus >= minMenus || isUnlocked);
				AddOjolReqRow(lockCard, $"Minimal Hari ke-{minDay}", $"Hari {curDay} / {minDay}", curDay >= minDay || isUnlocked);
				AddOjolReqRow(lockCard, "Pasang Counter Pickup Ojol", hasCounter ? "Terpasang" : "Belum", hasCounter);

				if (!hasCounter)
				{
					var buyBtn = new Uitk.Button(HandleBuyOjolCounter) { text = $"Beli Counter Ojol (Rp {counterCost:N0})" };
					buyBtn.focusable = false;
					buyBtn.AddToClassList("tactile-btn-sm");
					buyBtn.AddToClassList("btn-matcha");
					buyBtn.style.height = 42f;
					buyBtn.style.marginTop = 8f;
					buyBtn.SetEnabled(GetCurrentMoney() >= counterCost);
					lockCard.Add(buyBtn);
				}

				_tkOjolScrollView.Add(lockCard);
				return;
			}

			// === ACTIVE MERCHANT OJOL VIEW (OPSI 1) ===
			IReadOnlyList<OjolOrder> orders = mgr != null ? mgr.ActiveOrders : null;
			int orderCount = orders != null ? orders.Count : 0;

			RecipeDefinition[] allRecipes = GetAllRecipes();
			int unlockedCount = 0;
			int enabledCount = 0;
			if (allRecipes != null)
			{
				for (int i = 0; i < allRecipes.Length; i++)
				{
					if (allRecipes[i] == null || !IsRecipeUnlockedSafe(allRecipes[i])) continue;
					unlockedCount++;
					if (session == null || session.IsOjolMenuEnabled(allRecipes[i].RecipeId)) enabledCount++;
				}
			}

			if (_tkOjolHeaderInfo != null)
			{
				_tkOjolHeaderInfo.text = $"Merchant Ojol • Aktif ({orderCount} order)";
			}

			var banner = new Uitk.VisualElement();
			banner.AddToClassList("merchant-fee-banner");
			banner.Add(new Uitk.Label($"Menu Aktif: {enabledCount} / {unlockedCount}") { name = "OjolMenuActiveLbl" });
			banner.ElementAt(0).AddToClassList("merchant-fee-txt");
			var feeLbl = new Uitk.Label($"Potongan App: {feePct}%");
			feeLbl.AddToClassList("merchant-fee-txt");
			banner.Add(feeLbl);
			_tkOjolScrollView.Add(banner);

			// 1) Active incoming / cooking / waiting orders
			if (orders != null && orderCount > 0)
			{
				var secOrder = new Uitk.Label("ORDERAN AKTIF");
				secOrder.AddToClassList("merchant-section-lbl");
				_tkOjolScrollView.Add(secOrder);

				for (int i = 0; i < orderCount; i++)
				{
					OjolOrder order = orders[i];
					if (order == null || order.Recipe == null) continue;

					var card = new Uitk.VisualElement();
					card.AddToClassList("ojol-card");

					var top = new Uitk.VisualElement();
					top.AddToClassList("ojol-card-top");

					var title = new Uitk.Label($"#OJ-{order.OrderId} • {order.Recipe.DisplayName}");
					title.AddToClassList("ojol-card-title");

					string pillText = order.Status == OjolOrderStatus.Pending ? "BARU"
						: (order.Status == OjolOrderStatus.Accepted ? "MASAK"
						: (order.Status == OjolOrderStatus.WaitingForDriver ? "TUNGGU DRIVER" : "DRIVER OTW"));
					var pill = new Uitk.Label(pillText);
					pill.AddToClassList("ojol-status-pill");
					if (order.Status != OjolOrderStatus.Pending) pill.AddToClassList("ojol-status-pill--accepted");

					top.Add(title);
					top.Add(pill);
					card.Add(top);

					var pay = new Uitk.Label($"Terima Bersih: Rp {order.NetPay:N0} (Pot. {feePct}%: -Rp {order.AppFeeAmount:N0})");
					pay.AddToClassList("ojol-meta");
					card.Add(pay);

					if (order.Status == OjolOrderStatus.Pending)
					{
						int capturedId = order.OrderId;
						var btnRow = new Uitk.VisualElement();
						btnRow.AddToClassList("ojol-btn-row");

						var acceptBtn = new Uitk.Button(() => mgr.AcceptOrder(capturedId)) { text = "TERIMA" };
						acceptBtn.focusable = false;
						acceptBtn.AddToClassList("tactile-btn-sm");
						acceptBtn.AddToClassList("ojol-btn-accept");

						var rejectBtn = new Uitk.Button(() => mgr.RejectOrder(capturedId)) { text = "TOLAK" };
						rejectBtn.focusable = false;
						rejectBtn.AddToClassList("tactile-btn-sm");
						rejectBtn.AddToClassList("ojol-btn-reject");

						btnRow.Add(acceptBtn);
						btnRow.Add(rejectBtn);
						card.Add(btnRow);
					}
					else
					{
						string hint = order.Status == OjolOrderStatus.Accepted
							? "Masak menu lalu taruh di Counter Pickup Ojol."
							: "Paket sudah siap di counter! Driver segera menjemput.";
						var waitStrip = new Uitk.Label(hint);
						waitStrip.AddToClassList("ojol-waiting-strip");
						card.Add(waitStrip);
					}

					_tkOjolScrollView.Add(card);
				}
			}

			// 2) Per-menu Ojol Toggle & Special Price Ledger
			var secMenu = new Uitk.Label("ATUR MENU & HARGA OJOL");
			secMenu.AddToClassList("merchant-section-lbl");
			_tkOjolScrollView.Add(secMenu);

			if (allRecipes == null) return;
			for (int i = 0; i < allRecipes.Length; i++)
			{
				RecipeDefinition recipe = allRecipes[i];
				if (recipe == null || !IsRecipeUnlockedSafe(recipe)) continue;

				bool enabled = session == null || session.IsOjolMenuEnabled(recipe.RecipeId);
				int ojolPrice = session != null
					? session.GetOjolMenuPrice(recipe.RecipeId, recipe.SellPrice)
					: Mathf.RoundToInt((recipe.SellPrice * 1.25f) / 1000f) * 1000;
				int appFee = Mathf.RoundToInt(ojolPrice * feeRatio);
				int netReceive = ojolPrice - appFee;
				GetRecipeHppRange(recipe, out _, out _, out int hpp);
				int profit = netReceive - hpp;

				var card = new Uitk.VisualElement();
				card.AddToClassList("merchant-dish-card");
				if (!enabled) card.AddToClassList("merchant-dish-card--off");

				var top = new Uitk.VisualElement();
				top.AddToClassList("merchant-dish-top");

				var left = new Uitk.VisualElement();
				left.AddToClassList("merchant-dish-left");

				var iconBox = new Uitk.VisualElement();
				iconBox.AddToClassList("merchant-dish-iconbox");
				var iconImg = new Uitk.VisualElement();
				iconImg.AddToClassList("merchant-dish-icon");
				ApplySpriteOrColor(iconImg, recipe.Icon, recipe.DishColor);
				iconBox.Add(iconImg);
				left.Add(iconBox);

				var textCol = new Uitk.VisualElement();
				var nameLbl = new Uitk.Label(recipe.DisplayName);
				nameLbl.AddToClassList("merchant-dish-name");
				var hppLbl = new Uitk.Label($"HPP Bahan: Rp {hpp:N0}");
				hppLbl.AddToClassList("merchant-dish-hpp");
				textCol.Add(nameLbl);
				textCol.Add(hppLbl);
				left.Add(textCol);
				top.Add(left);

				RecipeDefinition capturedRecipe = recipe;
				var toggleBtn = new Uitk.Button(() =>
				{
					if (session == null) return;
					bool cur = session.IsOjolMenuEnabled(capturedRecipe.RecipeId);
					session.SetOjolMenuEnabled(capturedRecipe.RecipeId, !cur, capturedRecipe.SellPrice);
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.7f);
					RefreshToolkitOjolPage();
				})
				{ text = enabled ? "ON" : "OFF" };
				toggleBtn.focusable = false;
				toggleBtn.AddToClassList("merchant-toggle-btn");
				if (!enabled) toggleBtn.AddToClassList("merchant-toggle-btn--off");
				top.Add(toggleBtn);
				card.Add(top);

				// Price stepper
				var priceRow = new Uitk.VisualElement();
				priceRow.AddToClassList("merchant-price-row");
				var pLbl = new Uitk.Label("Harga Ojol");
				pLbl.AddToClassList("merchant-dish-hpp");
				priceRow.Add(pLbl);

				var stepper = new Uitk.VisualElement();
				stepper.AddToClassList("merchant-stepper");
				var minusBtn = new Uitk.Button(() => AdjustOjolPrice(capturedRecipe, -1000)) { text = "−" };
				minusBtn.focusable = false;
				minusBtn.AddToClassList("merchant-step-btn");
				var valLbl = new Uitk.Label($"Rp {ojolPrice:N0}");
				valLbl.AddToClassList("merchant-step-val");
				var plusBtn = new Uitk.Button(() => AdjustOjolPrice(capturedRecipe, 1000)) { text = "+" };
				plusBtn.focusable = false;
				plusBtn.AddToClassList("merchant-step-btn");
				stepper.Add(minusBtn);
				stepper.Add(valLbl);
				stepper.Add(plusBtn);
				priceRow.Add(stepper);
				card.Add(priceRow);

				// 3-column transparent breakdown ledger
				var ledger = new Uitk.VisualElement();
				ledger.AddToClassList("merchant-ledger");
				AddLedgerCol(ledger, $"Pot. App {feePct}%", $"-Rp {appFee:N0}", "merchant-ledger-val--fee");
				AddLedgerCol(ledger, "Terima Bersih", $"Rp {netReceive:N0}", null);
				AddLedgerCol(ledger, profit >= 0 ? "Untung Bersih" : "RUGI!", profit >= 0 ? $"+Rp {profit:N0}" : $"-Rp {Mathf.Abs(profit):N0}", profit >= 0 ? "merchant-ledger-val--profit" : "merchant-ledger-val--loss");
				card.Add(ledger);

				_tkOjolScrollView.Add(card);
			}
		}

		private void AdjustOjolPrice(RecipeDefinition recipe, int delta)
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || recipe == null) return;
			int cur = session.GetOjolMenuPrice(recipe.RecipeId, recipe.SellPrice);
			session.SetOjolMenuPrice(recipe.RecipeId, cur + delta);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
			RefreshToolkitOjolPage();
		}

		private static void AddOjolReqRow(Uitk.VisualElement parent, string label, string value, bool ok)
		{
			var row = new Uitk.VisualElement();
			row.AddToClassList("merchant-req-row");
			if (ok) row.AddToClassList("merchant-req-row--ok");

			var lbl = new Uitk.Label(label);
			lbl.AddToClassList("merchant-req-name");
			row.Add(lbl);

			var pill = new Uitk.Label(ok ? $"✓ {value}" : value);
			pill.AddToClassList("merchant-req-pill");
			if (ok) pill.AddToClassList("merchant-req-pill--ok");
			row.Add(pill);

			parent.Add(row);
		}

		private static void AddLedgerCol(Uitk.VisualElement ledger, string title, string val, string valClass)
		{
			var col = new Uitk.VisualElement();
			col.AddToClassList("merchant-ledger-col");
			var l = new Uitk.Label(title);
			l.AddToClassList("merchant-ledger-lbl");
			var v = new Uitk.Label(val);
			v.AddToClassList("merchant-ledger-val");
			if (!string.IsNullOrEmpty(valClass)) v.AddToClassList(valClass);
			col.Add(l);
			col.Add(v);
			ledger.Add(col);
		}

		private static void SetTkComboSlot(Uitk.VisualElement iconEl, Uitk.Label lbl, Sprite spr, Color fallbackCol, string text)
		{
			if (iconEl != null) ApplySpriteOrColor(iconEl, spr, fallbackCol);
			if (lbl != null) lbl.text = text;
		}

		private static void ApplySpriteOrColor(Uitk.VisualElement el, Sprite spr, Color fallbackCol)
		{
			if (el == null) return;
			if (spr != null)
			{
				el.style.backgroundImage = new Uitk.StyleBackground(spr);
				el.style.backgroundColor = Color.clear;
				SetAllBorderRadius(el, 0f);
			}
			else
			{
				el.style.backgroundImage = Uitk.StyleKeyword.None;
				el.style.backgroundColor = fallbackCol;
				SetAllBorderRadius(el, 6f);
			}
		}

		private static void SetAllBorderRadius(Uitk.VisualElement el, float r)
		{
			el.style.borderTopLeftRadius = r;
			el.style.borderTopRightRadius = r;
			el.style.borderBottomLeftRadius = r;
			el.style.borderBottomRightRadius = r;
		}
	}
}
