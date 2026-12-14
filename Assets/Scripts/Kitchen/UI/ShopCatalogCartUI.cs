using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Cozy 2-column shop catalog & shopping cart modal UI with automatic
	/// per-store color theming (Kopdes, Minimarket, Sayur 24 Jam, Warung Kelontong).
	/// </summary>
	public class ShopCatalogCartUI : MonoBehaviour
	{
		private const float PopInDuration = 0.15f;

		private struct StoreTheme
		{
			public Color HeaderBg;
			public Color AccentStrip;
			public Color HeaderText;
			public Color BadgeBg;
			public Color BadgeText;
			public string BadgeLabel;
		}

		private class CatalogRowView
		{
			public ShopItemEntry Entry;
			public IngredientStar Star;
			public UnityEngine.UI.Button MinusBtn;
			public UnityEngine.UI.Button PlusBtn;
			public UnityEngine.UI.Image PlusImg;
			public UnityEngine.UI.Image MinusImg;
			public UnityEngine.UI.Text QtyText;
			public UnityEngine.UI.Text SubText;
		}

		[Header("Cozy Sprites (Assets/Art/UI/CozyIcons)")]
		[SerializeField] private Sprite cardSprite;
		[SerializeField] private Sprite barFillSprite;
		[SerializeField] private Sprite pillSprite;
		[SerializeField] private Sprite buttonSprite;
		[SerializeField] private Sprite coinSprite;
		[SerializeField] private Font uiFont;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color WoodMuted = new Color32(126, 86, 56, 255);
		private static readonly Color CreamWarm = new Color32(255, 250, 240, 255);
		private static readonly Color CreamCard = new Color32(251, 242, 225, 255);
		private static readonly Color CreamCart = new Color32(245, 234, 214, 255);
		private static readonly Color TanSecondary = new Color32(229, 210, 181, 255);
		private static readonly Color DividerTan = new Color32(222, 203, 168, 255);
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);
		private static readonly Color CoralRed = new Color32(216, 90, 84, 255);
		private static readonly Color CoralSoft = new Color32(253, 228, 225, 255);
		private static readonly Color CoralTextDark = new Color32(185, 56, 44, 255);

		private static readonly Color Star1Bg = new Color32(228, 221, 210, 255);
		private static readonly Color Star1Text = new Color32(92, 73, 56, 255);
		private static readonly Color Star2Bg = new Color32(215, 238, 221, 255);
		private static readonly Color Star2Text = new Color32(46, 111, 64, 255);
		private static readonly Color Star3Bg = new Color32(251, 230, 174, 255);
		private static readonly Color Star3Text = new Color32(143, 90, 8, 255);

		private GameObject _backdropRoot;
		private RectTransform _cardTransform;
		private UnityEngine.UI.Image _headerBarImage;
		private UnityEngine.UI.Image _accentStripImage;
		private UnityEngine.UI.Text _shopTitleText;
		private UnityEngine.UI.Image _themeBadgeImage;
		private UnityEngine.UI.Text _themeBadgeText;
		private UnityEngine.UI.Image _moneyCoinImage;
		private UnityEngine.UI.Text _moneyText;
		private UnityEngine.UI.Image _bagPillImage;
		private UnityEngine.UI.Text _bagText;
		private UnityEngine.UI.Button _closeButton;

		private GameObject _twoColumnBody;
		private RectTransform _catalogContent;
		private RectTransform _cartContent;
		private UnityEngine.UI.Text _cartEmptyText;
		private UnityEngine.UI.Button _resetCartButton;
		private UnityEngine.UI.Text _totalItemsText;
		private UnityEngine.UI.Text _totalCostText;
		private UnityEngine.UI.Text _feedbackText;
		private UnityEngine.UI.Button _checkoutButton;
		private UnityEngine.UI.Image _checkoutBtnImage;
		private UnityEngine.UI.Text _checkoutBtnLabel;

		private GameObject _kopdesLockPanel;
		private UnityEngine.UI.Text _kopdesLockText;
		private UnityEngine.UI.Button _kopdesLockCloseButton;

		private ShopCatalogDefinition _activeCatalog;
		private readonly List<CatalogRowView> _catalogRows = new List<CatalogRowView>();
		private readonly List<GameObject> _cartRowObjects = new List<GameObject>();
		private readonly Dictionary<int, int> _cartQuantities = new Dictionary<int, int>();

		private float _popTimer = -1f;
		private bool _isBuilt;

		public bool IsOpen => _backdropRoot != null && _backdropRoot.activeSelf;

		public static ShopCatalogCartUI GetOrCreate()
		{
			ShopCatalogCartUI existing = FindAnyObjectByType<ShopCatalogCartUI>(FindObjectsInactive.Include);
			if (existing != null)
			{
				existing.EnsureBuilt();
				return existing;
			}

			Canvas targetCanvas = ResolveTargetCanvas();
			if (targetCanvas == null)
			{
				GameObject canvasGo = new GameObject("ShopCatalogCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
				targetCanvas = canvasGo.GetComponent<Canvas>();
				targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
				targetCanvas.sortingOrder = 115;
				CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(1920f, 1080f);
				scaler.matchWidthOrHeight = 0.5f;
			}
			else if (targetCanvas.GetComponent<GraphicRaycaster>() == null)
			{
				targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
			}

			EnsureEventSystem();

			GameObject root = new GameObject("ShopCatalogCartUI", typeof(RectTransform));
			root.transform.SetParent(targetCanvas.transform, false);
			RectTransform rt = root.GetComponent<RectTransform>();
			Stretch(rt);

			ShopCatalogCartUI created = root.AddComponent<ShopCatalogCartUI>();
			created.EnsureBuilt();
			return created;
		}

		private static Canvas ResolveTargetCanvas()
		{
			TownHudBootstrap townHud = FindAnyObjectByType<TownHudBootstrap>();
			if (townHud != null)
			{
				Canvas c = townHud.GetComponentInParent<Canvas>();
				if (c != null) return c;
			}

			KitchenHudUI kitchenHud = FindAnyObjectByType<KitchenHudUI>();
			if (kitchenHud != null)
			{
				Canvas c = kitchenHud.GetComponentInParent<Canvas>();
				if (c != null) return c;
			}

			return FindAnyObjectByType<Canvas>();
		}

		private static void EnsureEventSystem()
		{
			if (FindAnyObjectByType<EventSystem>() != null)
			{
				return;
			}

			new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
		}

		private void Awake()
		{
			EnsureBuilt();
			HideImmediate();
		}

		private void Update()
		{
			if (_popTimer < 0f || _cardTransform == null)
			{
				return;
			}

			_popTimer += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(_popTimer / PopInDuration);
			float eased = 1f - Mathf.Pow(1f - t, 3f);
			float scale = Mathf.Lerp(0.88f, 1f, eased);
			_cardTransform.localScale = Vector3.one * scale;

			if (t >= 1f)
			{
				_cardTransform.localScale = Vector3.one;
				_popTimer = -1f;
			}
		}

		public void Open(ShopCatalogDefinition catalog)
		{
			if (catalog == null) return;
			EnsureBuilt();

			_activeCatalog = catalog;
			_cartQuantities.Clear();
			SetFeedback(string.Empty, WoodMuted);

			ApplyStoreTheme(catalog);
			RebuildCatalogRows();
			RefreshAll();
			OpenWithPopIn();
		}

		public void Close()
		{
			HideImmediate();
		}

		private void HideImmediate()
		{
			if (_backdropRoot != null)
			{
				_backdropRoot.SetActive(false);
			}
		}

		private void OpenWithPopIn()
		{
			transform.SetAsLastSibling();
			if (_backdropRoot != null)
			{
				_backdropRoot.SetActive(true);
			}

			if (_cardTransform != null)
			{
				_cardTransform.localScale = Vector3.one * 0.88f;
				_popTimer = 0f;
			}
		}

		public void EnsureBuilt()
		{
			ResolveCozyAssets();
			if (_isBuilt && _backdropRoot != null && _cardTransform != null)
			{
				BindStaticButtons();
				return;
			}

			RectTransform selfRt = GetComponent<RectTransform>();
			if (selfRt == null) selfRt = gameObject.AddComponent<RectTransform>();
			Stretch(selfRt);

			// Dark semi-transparent backdrop
			UnityEngine.UI.Image backdrop = CreateImage(transform, "Backdrop", null, new Color(0.10f, 0.07f, 0.05f, 0.62f), true);
			Stretch(backdrop.rectTransform);
			_backdropRoot = backdrop.gameObject;

			// Card outer border (WoodDark) — positioned cleanly below top HUD bar
			UnityEngine.UI.Image border = CreateImage(backdrop.transform, "ShopCardFrame", cardSprite, WoodDark, true);
			border.type = GetSlicedType(cardSprite);
			SetRect(border.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(1460f, 820f));
			_cardTransform = border.rectTransform;

			// Card cream interior
			UnityEngine.UI.Image cardBody = CreateImage(border.transform, "ShopCardBody", cardSprite, CreamWarm, false);
			cardBody.type = GetSlicedType(cardSprite);
			Stretch(cardBody.rectTransform, 6f);

			BuildHeader(cardBody.transform);
			BuildBody(cardBody.transform);
			BuildKopdesLockPanel(cardBody.transform);
			BindStaticButtons();

			_isBuilt = true;
		}

		private void BuildHeader(Transform parent)
		{
			_headerBarImage = CreateImage(parent, "HeaderBar", cardSprite, new Color32(110, 69, 40, 255), false);
			_headerBarImage.type = GetSlicedType(cardSprite);
			SetRect(_headerBarImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 88f));

			_accentStripImage = CreateImage(parent, "AccentStrip", null, new Color32(212, 167, 106, 255), false);
			SetRect(_accentStripImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(0f, 6f));

			// Left: Auto-flowing Store name + theme badge
			GameObject leftTitleGroup = new GameObject("HeaderLeftGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			leftTitleGroup.transform.SetParent(_headerBarImage.transform, false);
			RectTransform leftGroupRt = leftTitleGroup.GetComponent<RectTransform>();
			leftGroupRt.anchorMin = new Vector2(0f, 0f);
			leftGroupRt.anchorMax = new Vector2(0.56f, 1f);
			leftGroupRt.offsetMin = new Vector2(26f, 8f);
			leftGroupRt.offsetMax = new Vector2(-10f, -8f);

			HorizontalLayoutGroup leftHlg = leftTitleGroup.GetComponent<HorizontalLayoutGroup>();
			leftHlg.spacing = 16f;
			leftHlg.childAlignment = TextAnchor.MiddleLeft;
			leftHlg.childControlWidth = true;
			leftHlg.childControlHeight = true;
			leftHlg.childForceExpandWidth = false;
			leftHlg.childForceExpandHeight = false;

			_shopTitleText = CreateText(leftTitleGroup.transform, "ShopTitleText", "Toko Bahan", 31, CreamWarm, FontStyle.Bold, TextAnchor.MiddleLeft);
			ContentSizeFitter titleFitter = _shopTitleText.gameObject.AddComponent<ContentSizeFitter>();
			titleFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			titleFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
			LayoutElement titleLe = _shopTitleText.gameObject.AddComponent<LayoutElement>();
			titleLe.minHeight = 46f;
			titleLe.preferredHeight = 46f;

			_themeBadgeImage = CreateImage(leftTitleGroup.transform, "ThemeBadge", pillSprite, CreamCart, false);
			_themeBadgeImage.type = GetSlicedType(pillSprite);
			SetRect(_themeBadgeImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(186f, 36f));
			LayoutElement badgeLe = _themeBadgeImage.gameObject.AddComponent<LayoutElement>();
			badgeLe.minWidth = 164f;
			badgeLe.preferredWidth = 186f;
			badgeLe.minHeight = 36f;
			badgeLe.preferredHeight = 36f;

			_themeBadgeText = CreateText(_themeBadgeImage.transform, "ThemeBadgeText", "Warung Harian", 17, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(_themeBadgeText.rectTransform, 8f);

			// Right: Money pill + Bag pill + Close X button
			UnityEngine.UI.Image moneyPill = CreateImage(_headerBarImage.transform, "MoneyPill", pillSprite, CreamWarm, false);
			moneyPill.type = GetSlicedType(pillSprite);
			SetRect(moneyPill.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-346f, 0f), new Vector2(250f, 48f));

			_moneyCoinImage = CreateImage(moneyPill.transform, "CoinIcon", coinSprite, Color.white, false);
			_moneyCoinImage.preserveAspect = true;
			SetRect(_moneyCoinImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(28f, 28f));

			_moneyText = CreateText(moneyPill.transform, "MoneyText", "Rp 0", 20, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(_moneyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
			_moneyText.rectTransform.offsetMin = new Vector2(50f, 4f);
			_moneyText.rectTransform.offsetMax = new Vector2(-12f, -4f);

			_bagPillImage = CreateImage(_headerBarImage.transform, "BagPill", pillSprite, CreamWarm, false);
			_bagPillImage.type = GetSlicedType(pillSprite);
			SetRect(_bagPillImage.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-94f, 0f), new Vector2(236f, 48f));

			_bagText = CreateText(_bagPillImage.transform, "BagText", "Tas: 0/10", 20, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(_bagText.rectTransform, 10f);

			_closeButton = CreateCozyButton(_headerBarImage.transform, "CloseButton", "X", CoralRed, CreamWarm, 24, out _);
			SetRect(_closeButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(56f, 52f));
		}

		private void BuildBody(Transform parent)
		{
			RectTransform body = CreateRect(parent, "TwoColumnBody");
			body.anchorMin = Vector2.zero;
			body.anchorMax = Vector2.one;
			body.offsetMin = new Vector2(22f, 20f);
			body.offsetMax = new Vector2(-22f, -108f);
			_twoColumnBody = body.gameObject;

			// Left Column (~60%): Catalog ScrollView
			UnityEngine.UI.Image leftPanel = CreateImage(body, "CatalogColumn", cardSprite, new Color32(246, 236, 217, 255), false);
			leftPanel.type = GetSlicedType(cardSprite);
			leftPanel.rectTransform.anchorMin = new Vector2(0f, 0f);
			leftPanel.rectTransform.anchorMax = new Vector2(0.59f, 1f);
			leftPanel.rectTransform.offsetMin = Vector2.zero;
			leftPanel.rectTransform.offsetMax = Vector2.zero;

			UnityEngine.UI.Text catHeader = CreateText(leftPanel.transform, "CatalogHeader", "Daftar Bahan Tersedia", 22, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(catHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-32f, 36f));

			_catalogContent = CreateVerticalScrollView(leftPanel.transform, "CatalogScrollView", new Vector2(10f, 10f), new Vector2(-10f, -48f));

			// Right Column (~40%): Cart / Receipt Panel
			UnityEngine.UI.Image rightPanel = CreateImage(body, "CartColumn", cardSprite, CreamCart, false);
			rightPanel.type = GetSlicedType(cardSprite);
			rightPanel.rectTransform.anchorMin = new Vector2(0.605f, 0f);
			rightPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
			rightPanel.rectTransform.offsetMin = Vector2.zero;
			rightPanel.rectTransform.offsetMax = Vector2.zero;

			// Cart top bar
			UnityEngine.UI.Text cartTitle = CreateText(rightPanel.transform, "CartTitle", "Keranjang", 24, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(cartTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
			cartTitle.rectTransform.offsetMin = new Vector2(20f, -54f);
			cartTitle.rectTransform.offsetMax = new Vector2(0f, -12f);

			_resetCartButton = CreateCozyButton(rightPanel.transform, "ResetCartButton", "Reset", TanSecondary, WoodText, 18, out _);
			SetRect(_resetCartButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(108f, 40f));

			UnityEngine.UI.Image topDiv = CreateImage(rightPanel.transform, "CartTopDivider", null, DividerTan, false);
			SetRect(topDiv.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(-36f, 2f));

			// Cart ScrollView
			_cartContent = CreateVerticalScrollView(rightPanel.transform, "CartScrollView", new Vector2(14f, 206f), new Vector2(-14f, -70f));

			_cartEmptyText = CreateText(rightPanel.transform, "CartEmptyText", "Belum ada item dipilih", 20, WoodMuted, FontStyle.Italic, TextAnchor.MiddleCenter);
			_cartEmptyText.rectTransform.anchorMin = new Vector2(0f, 0f);
			_cartEmptyText.rectTransform.anchorMax = new Vector2(1f, 1f);
			_cartEmptyText.rectTransform.offsetMin = new Vector2(24f, 214f);
			_cartEmptyText.rectTransform.offsetMax = new Vector2(-24f, -76f);

			// Feedback line
			_feedbackText = CreateText(rightPanel.transform, "FeedbackText", string.Empty, 17, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleCenter);
			SetRect(_feedbackText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 176f), new Vector2(-28f, 28f));

			// Cart Footer
			UnityEngine.UI.Image botDiv = CreateImage(rightPanel.transform, "CartBottomDivider", null, DividerTan, false);
			SetRect(botDiv.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 168f), new Vector2(-36f, 2f));

			UnityEngine.UI.Text totalItemsLabel = CreateText(rightPanel.transform, "TotalItemsLabel", "Total Item", 19, WoodMuted, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(totalItemsLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
			totalItemsLabel.rectTransform.offsetMin = new Vector2(20f, 130f);
			totalItemsLabel.rectTransform.offsetMax = new Vector2(0f, 160f);

			_totalItemsText = CreateText(rightPanel.transform, "TotalItemsValue", "0 item", 19, WoodText, FontStyle.Bold, TextAnchor.MiddleRight);
			SetRect(_totalItemsText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
			_totalItemsText.rectTransform.offsetMin = new Vector2(0f, 130f);
			_totalItemsText.rectTransform.offsetMax = new Vector2(-20f, 160f);

			UnityEngine.UI.Text totalCostLabel = CreateText(rightPanel.transform, "TotalCostLabel", "Total Bayar", 22, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(totalCostLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0.45f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
			totalCostLabel.rectTransform.offsetMin = new Vector2(20f, 92f);
			totalCostLabel.rectTransform.offsetMax = new Vector2(0f, 128f);

			_totalCostText = CreateText(rightPanel.transform, "TotalCostValue", "Rp 0", 26, WoodText, FontStyle.Bold, TextAnchor.MiddleRight);
			SetRect(_totalCostText.rectTransform, new Vector2(0.45f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
			_totalCostText.rectTransform.offsetMin = new Vector2(0f, 92f);
			_totalCostText.rectTransform.offsetMax = new Vector2(-20f, 128f);

			_checkoutButton = CreateCozyButton(rightPanel.transform, "CheckoutButton", "BAYAR / CHECKOUT", MatchaGreen, CreamWarm, 22, out _checkoutBtnLabel);
			_checkoutBtnImage = _checkoutButton.targetGraphic as UnityEngine.UI.Image;
			SetRect(_checkoutButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-36f, 64f));
		}

		private void BuildKopdesLockPanel(Transform parent)
		{
			RectTransform lockRoot = CreateRect(parent, "KopdesLockPanel");
			lockRoot.anchorMin = Vector2.zero;
			lockRoot.anchorMax = Vector2.one;
			lockRoot.offsetMin = new Vector2(24f, 24f);
			lockRoot.offsetMax = new Vector2(-24f, -110f);
			_kopdesLockPanel = lockRoot.gameObject;

			UnityEngine.UI.Image card = CreateImage(lockRoot, "LockCard", cardSprite, CreamCard, false);
			card.type = GetSlicedType(cardSprite);
			SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 300f));

			_kopdesLockText = CreateText(
				card.transform,
				"LockMessage",
				"Butuh Kartu Anggota Kopdes untuk berbelanja di sini",
				25,
				WoodText,
				FontStyle.Bold,
				TextAnchor.MiddleCenter);
			_kopdesLockText.rectTransform.anchorMin = Vector2.zero;
			_kopdesLockText.rectTransform.anchorMax = Vector2.one;
			_kopdesLockText.rectTransform.offsetMin = new Vector2(36f, 96f);
			_kopdesLockText.rectTransform.offsetMax = new Vector2(-36f, -24f);
			_kopdesLockText.lineSpacing = 1.25f;

			_kopdesLockCloseButton = CreateCozyButton(card.transform, "LockCloseButton", "Mengerti", CoralRed, CreamWarm, 22, out _);
			SetRect(_kopdesLockCloseButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 58f));

			_kopdesLockPanel.SetActive(false);
		}

		private RectTransform CreateVerticalScrollView(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax)
		{
			GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
			scrollGo.transform.SetParent(parent, false);
			RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
			scrollRt.anchorMin = Vector2.zero;
			scrollRt.anchorMax = Vector2.one;
			scrollRt.offsetMin = offsetMin;
			scrollRt.offsetMax = offsetMax;

			ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
			scroll.horizontal = false;
			scroll.vertical = true;
			scroll.movementType = ScrollRect.MovementType.Elastic;
			scroll.elasticity = 0.08f;
			scroll.inertia = true;
			scroll.decelerationRate = 0.135f;
			scroll.scrollSensitivity = 28f;

			UnityEngine.UI.Image vpImg = CreateImage(scrollGo.transform, "Viewport", null, new Color(1f, 1f, 1f, 0.004f), true);
			Stretch(vpImg.rectTransform);
			vpImg.gameObject.AddComponent<RectMask2D>();
			scroll.viewport = vpImg.rectTransform;

			RectTransform contentRt = CreateRect(vpImg.transform, "Content");
			contentRt.anchorMin = new Vector2(0f, 1f);
			contentRt.anchorMax = new Vector2(1f, 1f);
			contentRt.pivot = new Vector2(0.5f, 1f);
			contentRt.anchoredPosition = Vector2.zero;
			contentRt.sizeDelta = new Vector2(0f, 0f);

			VerticalLayoutGroup vlg = contentRt.gameObject.AddComponent<VerticalLayoutGroup>();
			vlg.padding = new RectOffset(6, 6, 6, 8);
			vlg.spacing = 10f;
			vlg.childAlignment = TextAnchor.UpperCenter;
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;

			ContentSizeFitter fitter = contentRt.gameObject.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			scroll.content = contentRt;
			return contentRt;
		}

		private void BindStaticButtons()
		{
			if (_closeButton != null)
			{
				_closeButton.onClick.RemoveListener(HandleCloseClicked);
				_closeButton.onClick.AddListener(HandleCloseClicked);
			}
			if (_kopdesLockCloseButton != null)
			{
				_kopdesLockCloseButton.onClick.RemoveListener(HandleCloseClicked);
				_kopdesLockCloseButton.onClick.AddListener(HandleCloseClicked);
			}
			if (_resetCartButton != null)
			{
				_resetCartButton.onClick.RemoveListener(HandleResetCartClicked);
				_resetCartButton.onClick.AddListener(HandleResetCartClicked);
			}
			if (_checkoutButton != null)
			{
				_checkoutButton.onClick.RemoveListener(HandleCheckoutClicked);
				_checkoutButton.onClick.AddListener(HandleCheckoutClicked);
			}
		}

		private void ApplyStoreTheme(ShopCatalogDefinition catalog)
		{
			StoreTheme theme = ResolveStoreTheme(catalog);
			if (_headerBarImage != null) _headerBarImage.color = theme.HeaderBg;
			if (_accentStripImage != null) _accentStripImage.color = theme.AccentStrip;
			if (_shopTitleText != null)
			{
				_shopTitleText.text = string.IsNullOrWhiteSpace(catalog.ShopName) ? "Toko Bahan" : catalog.ShopName;
				_shopTitleText.color = theme.HeaderText;
			}
			if (_themeBadgeImage != null) _themeBadgeImage.color = theme.BadgeBg;
			if (_themeBadgeText != null)
			{
				_themeBadgeText.text = theme.BadgeLabel;
				_themeBadgeText.color = theme.BadgeText;
			}
		}

		private static StoreTheme ResolveStoreTheme(ShopCatalogDefinition catalog)
		{
			string shopName = catalog != null ? (catalog.ShopName ?? string.Empty) : string.Empty;

			if (catalog != null && catalog.IsKopdes)
			{
				return new StoreTheme
				{
					HeaderBg = new Color32(201, 59, 59, 255),
					AccentStrip = new Color32(238, 196, 88, 255),
					HeaderText = new Color32(255, 252, 242, 255),
					BadgeBg = new Color32(238, 196, 88, 255),
					BadgeText = WoodText,
					BadgeLabel = "Subsidi Anggota"
				};
			}

			if (shopName.IndexOf("Minimarket", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return new StoreTheme
				{
					HeaderBg = new Color32(62, 124, 184, 255),
					AccentStrip = new Color32(244, 184, 68, 255),
					HeaderText = CreamWarm,
					BadgeBg = new Color32(244, 184, 68, 255),
					BadgeText = WoodText,
					BadgeLabel = "Swalayan Modern"
				};
			}

			if ((catalog != null && catalog.Is24Hours) || shopName.IndexOf("Sayur", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return new StoreTheme
				{
					HeaderBg = new Color32(78, 143, 91, 255),
					AccentStrip = new Color32(156, 209, 139, 255),
					HeaderText = CreamWarm,
					BadgeBg = new Color32(220, 242, 213, 255),
					BadgeText = new Color32(36, 85, 48, 255),
					BadgeLabel = "Buka 24 Jam"
				};
			}

			return new StoreTheme
			{
				HeaderBg = new Color32(110, 69, 40, 255),
				AccentStrip = new Color32(212, 167, 106, 255),
				HeaderText = CreamWarm,
				BadgeBg = CreamCart,
				BadgeText = WoodDark,
				BadgeLabel = "Warung Harian"
			};
		}

		private void RebuildCatalogRows()
		{
			if (_catalogContent == null) return;

			for (int i = _catalogContent.childCount - 1; i >= 0; i--)
			{
				Destroy(_catalogContent.GetChild(i).gameObject);
			}
			_catalogRows.Clear();

			if (_activeCatalog == null || _activeCatalog.Items == null)
			{
				return;
			}

			ShopItemEntry[] items = _activeCatalog.Items;
			for (int i = 0; i < items.Length; i++)
			{
				ShopItemEntry entry = items[i];
				if (entry == null || entry.ingredient == null)
				{
					continue;
				}

				int rowIndex = i;
				IngredientStar star = (IngredientStar)Mathf.Clamp((int)entry.quality, 1, 3);

				UnityEngine.UI.Image rowImg = CreateImage(_catalogContent, $"CatalogRow_{rowIndex}_{entry.ingredient.IngredientId}", barFillSprite, CreamCard, false);
				rowImg.type = GetSlicedType(barFillSprite);
				LayoutElement le = rowImg.gameObject.AddComponent<LayoutElement>();
				le.minHeight = 96f;
				le.preferredHeight = 96f;

				// Icon Frame
				UnityEngine.UI.Image iconFrame = CreateImage(rowImg.transform, "IconFrame", pillSprite, new Color32(239, 224, 198, 255), false);
				iconFrame.type = GetSlicedType(pillSprite);
				SetRect(iconFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(68f, 68f));

				UnityEngine.UI.Image ingIcon = CreateImage(iconFrame.transform, "Icon", entry.ingredient.Icon, entry.ingredient.Icon != null ? Color.white : entry.ingredient.VisualColor, false);
				ingIcon.preserveAspect = entry.ingredient.Icon != null;
				Stretch(ingIcon.rectTransform, 10f);

				// Top row: Auto-flowing Name + Grade pill
				GameObject topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				topRow.transform.SetParent(rowImg.transform, false);
				RectTransform topRowRt = topRow.GetComponent<RectTransform>();
				topRowRt.anchorMin = new Vector2(0f, 1f);
				topRowRt.anchorMax = new Vector2(1f, 1f);
				topRowRt.pivot = new Vector2(0f, 1f);
				topRowRt.offsetMin = new Vector2(96f, -48f);
				topRowRt.offsetMax = new Vector2(-196f, -12f);

				HorizontalLayoutGroup topHlg = topRow.GetComponent<HorizontalLayoutGroup>();
				topHlg.spacing = 12f;
				topHlg.childAlignment = TextAnchor.MiddleLeft;
				topHlg.childControlWidth = true;
				topHlg.childControlHeight = true;
				topHlg.childForceExpandWidth = false;
				topHlg.childForceExpandHeight = false;

				UnityEngine.UI.Text nameTxt = CreateText(topRow.transform, "NameText", entry.ingredient.DisplayName, 22, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
				ContentSizeFitter nameFitter = nameTxt.gameObject.AddComponent<ContentSizeFitter>();
				nameFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
				nameFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
				LayoutElement nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
				nameLe.minHeight = 32f;
				nameLe.preferredHeight = 32f;

				GetGradeBadgeStyle(star, out Color badgeBg, out Color badgeFg, out string badgeLabel);
				UnityEngine.UI.Image gradePill = CreateImage(topRow.transform, "GradePill", pillSprite, badgeBg, false);
				gradePill.type = GetSlicedType(pillSprite);
				SetRect(gradePill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 30f));
				LayoutElement gradeLe = gradePill.gameObject.AddComponent<LayoutElement>();
				gradeLe.minWidth = 128f;
				gradeLe.preferredWidth = 138f;
				gradeLe.minHeight = 30f;
				gradeLe.preferredHeight = 30f;

				UnityEngine.UI.Text gradeTxt = CreateText(gradePill.transform, "GradeText", badgeLabel, 14, badgeFg, FontStyle.Bold, TextAnchor.MiddleCenter);
				Stretch(gradeTxt.rectTransform, 2f);
				gradeTxt.verticalOverflow = VerticalWrapMode.Overflow;

				// Price + optional quota line
				UnityEngine.UI.Text subTxt = CreateText(rowImg.transform, "PriceQuotaText", $"Rp {entry.price:N0}", 19, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleLeft);
				SetRect(subTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
				subTxt.rectTransform.offsetMin = new Vector2(96f, 12f);
				subTxt.rectTransform.offsetMax = new Vector2(-198f, 44f);
				subTxt.supportRichText = true;

				// Stepper controls on right: [-] [qty] [+]
				UnityEngine.UI.Button minusBtn = CreateCozyButton(rowImg.transform, "MinusBtn", "-", TanSecondary, WoodText, 24, out _);
				SetRect(minusBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-132f, 0f), new Vector2(48f, 48f));

				UnityEngine.UI.Text qtyTxt = CreateText(rowImg.transform, "QtyText", "0", 22, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
				SetRect(qtyTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(48f, 44f));

				UnityEngine.UI.Button plusBtn = CreateCozyButton(rowImg.transform, "PlusBtn", "+", MatchaGreen, CreamWarm, 24, out _);
				SetRect(plusBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(48f, 48f));

				minusBtn.onClick.AddListener(() => AdjustCartItem(rowIndex, -1));
				plusBtn.onClick.AddListener(() => AdjustCartItem(rowIndex, +1));

				_catalogRows.Add(new CatalogRowView
				{
					Entry = entry,
					Star = star,
					MinusBtn = minusBtn,
					PlusBtn = plusBtn,
					MinusImg = minusBtn.targetGraphic as UnityEngine.UI.Image,
					PlusImg = plusBtn.targetGraphic as UnityEngine.UI.Image,
					QtyText = qtyTxt,
					SubText = subTxt
				});
			}

			LayoutRebuilder.ForceRebuildLayoutImmediate(_catalogContent);
		}

		private void AdjustCartItem(int itemIndex, int delta)
		{
			if (_activeCatalog == null || _activeCatalog.Items == null || itemIndex < 0 || itemIndex >= _activeCatalog.Items.Length)
			{
				return;
			}

			ShopItemEntry item = _activeCatalog.Items[itemIndex];
			if (item == null || item.ingredient == null)
			{
				return;
			}

			_cartQuantities.TryGetValue(itemIndex, out int curQty);

			if (delta < 0)
			{
				if (curQty <= 0)
				{
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
					return;
				}

				int next = curQty - 1;
				if (next <= 0) _cartQuantities.Remove(itemIndex);
				else _cartQuantities[itemIndex] = next;

				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				SetFeedback(string.Empty, WoodMuted);
				RefreshAll();
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session == null) return;

			int cartTotal = GetTotalCartItems();
			if (session.TotalShoppingBagItems + cartTotal >= session.ShoppingBagCapacity)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetFeedback("Tas belanja penuh!", CoralTextDark);
				return;
			}

			if (item.dailyQuota > 0)
			{
				string id = item.ingredient.IngredientId;
				int usedToday = session.GetKopdesUsedToday(id);
				int inCartForId = GetCartQuantityForIngredient(id);
				if (usedToday + inCartForId >= item.dailyQuota)
				{
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
					SetFeedback($"Kuota harian {item.ingredient.DisplayName} habis!", CoralTextDark);
					return;
				}
			}

			_cartQuantities[itemIndex] = curQty + 1;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			SetFeedback(string.Empty, WoodMuted);
			RefreshAll();
		}

		private void RefreshAll()
		{
			GameSessionManager session = GameSessionManager.Instance;
			int money = session != null ? session.Money : 0;
			int bagUsed = session != null ? session.TotalShoppingBagItems : 0;
			int bagCap = session != null ? session.ShoppingBagCapacity : 10;

			bool kopdesLocked = _activeCatalog != null
				&& _activeCatalog.IsKopdes
				&& _activeCatalog.RequireKopdesCard
				&& (session == null || !session.CurrentData.hasKopdesCard);

			if (_twoColumnBody != null) _twoColumnBody.SetActive(!kopdesLocked);
			if (_kopdesLockPanel != null) _kopdesLockPanel.SetActive(kopdesLocked);

			int cartQty = GetTotalCartItems();
			int totalCost = GetTotalCartCost();
			int projectedBag = bagUsed + cartQty;
			bool bagFull = projectedBag >= bagCap;

			if (_moneyText != null)
			{
				_moneyText.text = $"Rp {money:N0}";
			}

			if (_bagPillImage != null)
			{
				_bagPillImage.color = bagFull ? CoralSoft : CreamWarm;
			}
			if (_bagText != null)
			{
				_bagText.text = $"Tas: {projectedBag}/{bagCap}";
				_bagText.color = bagFull ? CoralTextDark : WoodText;
			}

			if (kopdesLocked)
			{
				return;
			}

			// Update catalog rows
			for (int i = 0; i < _catalogRows.Count; i++)
			{
				CatalogRowView row = _catalogRows[i];
				ShopItemEntry entry = row.Entry;
				if (entry == null || entry.ingredient == null) continue;

				int rowIdx = Array.IndexOf(_activeCatalog.Items, entry);
				_cartQuantities.TryGetValue(rowIdx, out int rowCartQty);

				if (row.QtyText != null) row.QtyText.text = rowCartQty.ToString();

				string id = entry.ingredient.IngredientId;
				bool quotaBlocked = false;
				if (row.SubText != null)
				{
					string priceStr = $"Rp {entry.price:N0}";
					if (entry.dailyQuota > 0 && session != null)
					{
						int rem = Mathf.Max(0, entry.dailyQuota - session.GetKopdesUsedToday(id) - GetCartQuantityForIngredient(id));
						quotaBlocked = rem <= 0;
						string quotaHex = quotaBlocked ? "#B9382C" : "#7E5638";
						string quotaText = quotaBlocked ? "Kuota habis" : $"Sisa kuota: {rem}";
						row.SubText.text = $"{priceStr}  •  <color={quotaHex}>{quotaText}</color>";
					}
					else
					{
						row.SubText.text = priceStr;
					}
				}

				if (row.MinusImg != null)
				{
					Color c = TanSecondary;
					c.a = rowCartQty > 0 ? 1f : 0.45f;
					row.MinusImg.color = c;
				}
				if (row.PlusImg != null)
				{
					bool canAddMore = !bagFull && !quotaBlocked;
					Color c = MatchaGreen;
					c.a = canAddMore ? 1f : 0.45f;
					row.PlusImg.color = c;
				}
			}

			RefreshCartPanel(money, cartQty, totalCost);
		}

		private void RefreshCartPanel(int money, int cartQty, int totalCost)
		{
			if (_cartContent == null) return;

			for (int i = 0; i < _cartRowObjects.Count; i++)
			{
				if (_cartRowObjects[i] != null) Destroy(_cartRowObjects[i]);
			}
			_cartRowObjects.Clear();

			bool isEmpty = cartQty <= 0;
			if (_cartEmptyText != null)
			{
				_cartEmptyText.gameObject.SetActive(isEmpty);
			}

			if (!isEmpty && _activeCatalog != null && _activeCatalog.Items != null)
			{
				for (int i = 0; i < _activeCatalog.Items.Length; i++)
				{
					if (!_cartQuantities.TryGetValue(i, out int qty) || qty <= 0) continue;
					ShopItemEntry entry = _activeCatalog.Items[i];
					if (entry == null || entry.ingredient == null) continue;

					IngredientStar star = (IngredientStar)Mathf.Clamp((int)entry.quality, 1, 3);
					string stars = new string('★', (int)star);
					int subtotal = entry.price * qty;

					UnityEngine.UI.Image itemBg = CreateImage(_cartContent, $"CartItem_{i}_{entry.ingredient.IngredientId}", barFillSprite, CreamWarm, false);
					itemBg.type = GetSlicedType(barFillSprite);
					GameObject itemRow = itemBg.gameObject;
					LayoutElement le = itemRow.AddComponent<LayoutElement>();
					le.minHeight = 46f;
					le.preferredHeight = 46f;

					UnityEngine.UI.Text leftTxt = CreateText(
						itemRow.transform,
						"ItemLabel",
						$"{entry.ingredient.DisplayName} ({stars}) ×{qty}",
						18,
						WoodText,
						FontStyle.Bold,
						TextAnchor.MiddleLeft);
					leftTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
					leftTxt.rectTransform.anchorMax = new Vector2(0.64f, 1f);
					leftTxt.rectTransform.offsetMin = new Vector2(14f, 0f);
					leftTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

					UnityEngine.UI.Text rightTxt = CreateText(
						itemRow.transform,
						"SubtotalLabel",
						$"Rp {subtotal:N0}",
						18,
						WoodDark,
						FontStyle.Bold,
						TextAnchor.MiddleRight);
					rightTxt.rectTransform.anchorMin = new Vector2(0.64f, 0f);
					rightTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
					rightTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
					rightTxt.rectTransform.offsetMax = new Vector2(-14f, 0f);

					_cartRowObjects.Add(itemRow);
				}

				LayoutRebuilder.ForceRebuildLayoutImmediate(_cartContent);
			}

			bool insufficientMoney = totalCost > money;
			if (_totalItemsText != null) _totalItemsText.text = $"{cartQty} item";
			if (_totalCostText != null)
			{
				_totalCostText.text = $"Rp {totalCost:N0}";
				_totalCostText.color = insufficientMoney ? CoralTextDark : WoodText;
			}

			bool canCheckout = cartQty > 0 && !insufficientMoney;
			if (_checkoutButton != null) _checkoutButton.interactable = canCheckout;
			if (_checkoutBtnImage != null)
			{
				_checkoutBtnImage.color = canCheckout
					? MatchaGreen
					: new Color32(204, 194, 178, 255);
			}
			if (_checkoutBtnLabel != null)
			{
				_checkoutBtnLabel.text = insufficientMoney && cartQty > 0 ? "UANG KURANG" : "BAYAR / CHECKOUT";
				_checkoutBtnLabel.color = canCheckout
					? CreamWarm
					: new Color32(118, 102, 86, 255);
			}
		}

		private void HandleResetCartClicked()
		{
			if (_cartQuantities.Count == 0) return;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			_cartQuantities.Clear();
			SetFeedback(string.Empty, WoodMuted);
			RefreshAll();
		}

		private void HandleCloseClicked()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			Close();
		}

		private void HandleCheckoutClicked()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || _activeCatalog == null || _activeCatalog.Items == null)
			{
				return;
			}

			int cartQty = GetTotalCartItems();
			int totalCost = GetTotalCartCost();
			if (cartQty <= 0)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				return;
			}

			if (session.TotalShoppingBagItems + cartQty > session.ShoppingBagCapacity)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetFeedback("Tas belanja tidak cukup!", CoralTextDark);
				RefreshAll();
				return;
			}

			if (session.Money < totalCost)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetFeedback("Uang tidak cukup!", CoralTextDark);
				RefreshAll();
				return;
			}

			// Re-validate daily quota per ingredientId
			foreach (KeyValuePair<int, int> kv in _cartQuantities)
			{
				if (kv.Value <= 0 || kv.Key < 0 || kv.Key >= _activeCatalog.Items.Length) continue;
				ShopItemEntry entry = _activeCatalog.Items[kv.Key];
				if (entry == null || entry.ingredient == null || entry.dailyQuota <= 0) continue;

				string id = entry.ingredient.IngredientId;
				if (session.GetKopdesUsedToday(id) + GetCartQuantityForIngredient(id) > entry.dailyQuota)
				{
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
					SetFeedback($"Melebihi kuota harian {entry.ingredient.DisplayName}!", CoralTextDark);
					RefreshAll();
					return;
				}
			}

			if (!session.TrySpendMoney(totalCost))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				SetFeedback("Uang tidak cukup!", CoralTextDark);
				RefreshAll();
				return;
			}

			foreach (KeyValuePair<int, int> kv in _cartQuantities)
			{
				int qty = kv.Value;
				if (qty <= 0 || kv.Key < 0 || kv.Key >= _activeCatalog.Items.Length) continue;
				ShopItemEntry entry = _activeCatalog.Items[kv.Key];
				if (entry == null || entry.ingredient == null) continue;

				string id = entry.ingredient.IngredientId;
				IngredientStar star = (IngredientStar)Mathf.Clamp((int)entry.quality, 1, 3);

				session.TryAddToShoppingBag(id, qty);
				for (int q = 0; q < qty; q++)
				{
					CookingQualitySystem.RecordBagStar(id, star);
				}

				if (_activeCatalog.IsKopdes || entry.dailyQuota > 0)
				{
					session.RecordKopdesPurchase(id, qty);
				}
			}

			session.SaveNow();
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.cashRegister);
			_cartQuantities.Clear();
			SetFeedback("Belanja berhasil! Masuk ke tas.", MatchaGreen);
			RefreshAll();
		}

		private int GetTotalCartItems()
		{
			int sum = 0;
			foreach (KeyValuePair<int, int> kv in _cartQuantities)
			{
				if (kv.Value > 0) sum += kv.Value;
			}
			return sum;
		}

		private int GetTotalCartCost()
		{
			if (_activeCatalog == null || _activeCatalog.Items == null) return 0;
			int total = 0;
			foreach (KeyValuePair<int, int> kv in _cartQuantities)
			{
				if (kv.Value <= 0 || kv.Key < 0 || kv.Key >= _activeCatalog.Items.Length) continue;
				ShopItemEntry entry = _activeCatalog.Items[kv.Key];
				if (entry != null) total += entry.price * kv.Value;
			}
			return total;
		}

		private int GetCartQuantityForIngredient(string ingredientId)
		{
			if (_activeCatalog == null || _activeCatalog.Items == null || string.IsNullOrEmpty(ingredientId)) return 0;
			int sum = 0;
			foreach (KeyValuePair<int, int> kv in _cartQuantities)
			{
				if (kv.Value <= 0 || kv.Key < 0 || kv.Key >= _activeCatalog.Items.Length) continue;
				ShopItemEntry entry = _activeCatalog.Items[kv.Key];
				if (entry?.ingredient != null && string.Equals(entry.ingredient.IngredientId, ingredientId, StringComparison.OrdinalIgnoreCase))
				{
					sum += kv.Value;
				}
			}
			return sum;
		}

		private void SetFeedback(string message, Color color)
		{
			if (_feedbackText == null) return;
			_feedbackText.text = message ?? string.Empty;
			_feedbackText.color = color;
		}

		private static void GetGradeBadgeStyle(IngredientStar star, out Color bg, out Color fg, out string label)
		{
			switch (star)
			{
				case IngredientStar.Premium:
					bg = Star3Bg;
					fg = Star3Text;
					label = "★★★ Premium";
					break;
				case IngredientStar.Segar:
					bg = Star2Bg;
					fg = Star2Text;
					label = "★★ Segar";
					break;
				default:
					bg = Star1Bg;
					fg = Star1Text;
					label = "★1 Biasa";
					break;
			}
		}

		private void ResolveCozyAssets()
		{
			if (uiFont == null)
			{
				uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}

			TownHudBootstrap townHud = FindAnyObjectByType<TownHudBootstrap>();
			if (townHud != null)
			{
				if (cardSprite == null) cardSprite = townHud.CozyCardPanelSprite;
				if (barFillSprite == null) barFillSprite = townHud.CozyBarFillSprite;
				if (pillSprite == null) pillSprite = townHud.CozyPillBarSprite;
				if (buttonSprite == null) buttonSprite = townHud.CozyButtonSprite;
				if (coinSprite == null) coinSprite = townHud.IconCoinSprite;
			}

#if UNITY_EDITOR
			if (cardSprite == null) cardSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_CardPanel.png");
			if (barFillSprite == null) barFillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
			if (pillSprite == null) pillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			if (buttonSprite == null) buttonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Button.png");
			if (coinSprite == null) coinSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Icon_Coin.png");
#endif
			if (cardSprite == null) cardSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (barFillSprite == null) barFillSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (pillSprite == null) pillSprite = RuntimeUiFactory.CozyPillSprite;
			if (buttonSprite == null) buttonSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (coinSprite == null) coinSprite = RuntimeUiFactory.CozyCoinIcon;
		}

		private UnityEngine.UI.Button CreateCozyButton(
			Transform parent,
			string goName,
			string label,
			Color bgColor,
			Color textColor,
			int fontSize,
			out UnityEngine.UI.Text labelOut)
		{
			UnityEngine.UI.Image img = CreateImage(parent, goName, buttonSprite, bgColor, true);
			img.type = GetSlicedType(buttonSprite);

			UnityEngine.UI.Button btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
			btn.targetGraphic = img;
			ColorBlock cb = btn.colors;
			cb.normalColor = Color.white;
			cb.highlightedColor = new Color(1f, 0.98f, 0.95f, 1f);
			cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
			cb.disabledColor = new Color(1f, 1f, 1f, 0.8f);
			btn.colors = cb;

			labelOut = CreateText(img.transform, "Label", label, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(labelOut.rectTransform, 6f);
			return btn;
		}

		private UnityEngine.UI.Image CreateImage(Transform parent, string goName, Sprite sprite, Color color, bool raycastTarget)
		{
			GameObject go = new GameObject(goName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
			go.transform.SetParent(parent, false);
			UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
			img.sprite = sprite;
			img.color = color;
			img.raycastTarget = raycastTarget;
			return img;
		}

		private UnityEngine.UI.Text CreateText(
			Transform parent,
			string goName,
			string content,
			int fontSize,
			Color color,
			FontStyle style,
			TextAnchor align)
		{
			GameObject go = new GameObject(goName, typeof(RectTransform), typeof(UnityEngine.UI.Text));
			go.transform.SetParent(parent, false);
			UnityEngine.UI.Text txt = go.GetComponent<UnityEngine.UI.Text>();
			txt.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			txt.text = content;
			txt.fontSize = fontSize;
			txt.color = color;
			txt.fontStyle = style;
			txt.alignment = align;
			txt.raycastTarget = false;
			return txt;
		}

		private static RectTransform CreateRect(Transform parent, string goName)
		{
			GameObject go = new GameObject(goName, typeof(RectTransform));
			go.transform.SetParent(parent, false);
			return go.GetComponent<RectTransform>();
		}

		private static UnityEngine.UI.Image.Type GetSlicedType(Sprite sprite)
		{
			return sprite != null && sprite.border != Vector4.zero
				? UnityEngine.UI.Image.Type.Sliced
				: UnityEngine.UI.Image.Type.Simple;
		}

		private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			rt.anchorMin = anchorMin;
			rt.anchorMax = anchorMax;
			rt.pivot = pivot;
			rt.anchoredPosition = pos;
			rt.sizeDelta = size;
		}

		private static void Stretch(RectTransform rt, float padding = 0f)
		{
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = new Vector2(padding, padding);
			rt.offsetMax = new Vector2(-padding, -padding);
		}
	}
}
