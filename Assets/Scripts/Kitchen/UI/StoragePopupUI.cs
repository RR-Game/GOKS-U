using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Cozy modal UI untuk Chiller & Pantry lengkap dengan progress bar kapasitas,
	/// banner setor tas belanja, serta tombol Ambil, Setor, -1, dan Hapus.
	/// </summary>
	public class StoragePopupUI : MonoBehaviour
	{
		private const float PopInDuration = 0.15f;
		private const int PopupSortingOrder = 220;

		private class RowView
		{
			public IngredientDefinition Ingredient;
			public UnityEngine.UI.Text StockInfoText;
			public GameObject BagPillGo;
			public UnityEngine.UI.Text BagPillText;
			public UnityEngine.UI.Button TakeBtn;
			public UnityEngine.UI.Image TakeImg;
			public UnityEngine.UI.Button DepositBtn;
			public UnityEngine.UI.Button MinusOneBtn;
			public UnityEngine.UI.Image MinusOneImg;
			public UnityEngine.UI.Button RemoveAllBtn;
			public UnityEngine.UI.Image RemoveAllImg;
		}

		[Header("Cozy Sprites (Assets/Art/UI/CozyIcons)")]
		[SerializeField] private Sprite cardSprite;
		[SerializeField] private Sprite barFillSprite;
		[SerializeField] private Sprite barTrackSprite;
		[SerializeField] private Sprite buttonSprite;
		[SerializeField] private Sprite pillSprite;
		[SerializeField] private Font uiFont;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color WoodMuted = new Color32(126, 86, 56, 255);
		private static readonly Color CreamWarm = new Color32(255, 250, 240, 255);
		private static readonly Color CreamCard = new Color32(251, 242, 225, 255);
		private static readonly Color CreamBody = new Color32(246, 236, 217, 255);
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);
		private static readonly Color BlueAction = new Color32(62, 124, 184, 255);
		private static readonly Color OrangeSoft = new Color32(232, 146, 56, 255);
		private static readonly Color CoralRed = new Color32(216, 90, 84, 255);
		private static readonly Color DisabledBg = new Color32(204, 194, 178, 255);

		public static readonly Color ChillerAccent = new Color32(79, 152, 155, 255);
		public static readonly Color PantryAccent = new Color32(156, 107, 63, 255);

		private GameObject _backdropRoot;
		private RectTransform _cardTransform;
		private UnityEngine.UI.Image _headerBarImage;
		private UnityEngine.UI.Image _accentStripImage;
		private UnityEngine.UI.Text _titleText;
		private RectTransform _capacityFillRt;
		private UnityEngine.UI.Image _capacityFillImage;
		private UnityEngine.UI.Text _capacityText;
		private UnityEngine.UI.Button _closeButton;

		private GameObject _depositBannerRoot;
		private UnityEngine.UI.Button _depositAllButton;
		private UnityEngine.UI.Text _depositAllLabel;
		private RectTransform _scrollRectTransform;
		private RectTransform _listContent;
		private UnityEngine.UI.Text _emptyHintText;

		private readonly List<RowView> _rows = new List<RowView>();

		private string _containerId;
		private string _title;
		private Color _accentColor;
		private IngredientDefinition[] _ingredients;
		private KitchenStockManager _stock;
		private PlayerCarryInteractor _player;
		private Func<int> _countMatchingBag;
		private Func<string, int> _getBagCount;
		private Action _onDepositAll;
		private Action<IngredientDefinition> _onDepositSingle;
		private Action<IngredientDefinition> _onTakeOne;

		private float _popTimer = -1f;
		private bool _isBuilt;

		public bool IsOpen => _backdropRoot != null && _backdropRoot.activeSelf;

		public static StoragePopupUI GetOrCreate()
		{
			StoragePopupUI existing = FindAnyObjectByType<StoragePopupUI>(FindObjectsInactive.Include);
			if (existing != null)
			{
				existing.EnsureBuilt();
				return existing;
			}

			Canvas targetCanvas = ResolveStorageOverlayCanvas();

			GameObject root = new GameObject("StoragePopupUI", typeof(RectTransform));
			root.transform.SetParent(targetCanvas.transform, false);
			Stretch(root.GetComponent<RectTransform>());

			StoragePopupUI created = root.AddComponent<StoragePopupUI>();
			created.EnsureBuilt();
			return created;
		}

		private static Canvas ResolveStorageOverlayCanvas()
		{
			GameObject existingGo = GameObject.Find("StoragePopupCanvas");
			if (existingGo != null)
			{
				Canvas existingCanvas = existingGo.GetComponent<Canvas>();
				if (existingCanvas != null)
				{
					existingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
					existingCanvas.sortingOrder = PopupSortingOrder;
					if (existingGo.GetComponent<GraphicRaycaster>() == null)
					{
						existingGo.AddComponent<GraphicRaycaster>();
					}
					return existingCanvas;
				}
			}

			GameObject canvasGo = new GameObject("StoragePopupCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			Canvas targetCanvas = canvasGo.GetComponent<Canvas>();
			targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
			targetCanvas.sortingOrder = PopupSortingOrder;
			CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			scaler.matchWidthOrHeight = 0.5f;
			return targetCanvas;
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
			_cardTransform.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, eased);

			if (t >= 1f)
			{
				_cardTransform.localScale = Vector3.one;
				_popTimer = -1f;
			}
		}

		public void Open(
			string containerId,
			string title,
			Color accentColor,
			IngredientDefinition[] ingredients,
			KitchenStockManager stockManager,
			PlayerCarryInteractor player,
			Func<int> countMatchingBag,
			Func<string, int> getBagCount,
			Action onDepositAll,
			Action<IngredientDefinition> onDepositSingle,
			Action<IngredientDefinition> onTakeOne)
		{
			EnsureBuilt();

			_containerId = containerId;
			_title = title;
			_accentColor = accentColor;
			_ingredients = ingredients;
			_stock = stockManager;
			_player = player;
			_countMatchingBag = countMatchingBag;
			_getBagCount = getBagCount;
			_onDepositAll = onDepositAll;
			_onDepositSingle = onDepositSingle;
			_onTakeOne = onTakeOne;

			ApplyHeaderTheme();
			RebuildRows();
			RefreshState();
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
			EnsureSortingAboveFloatingLabels();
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

		private void EnsureSortingAboveFloatingLabels()
		{
			Canvas rootCanvas = GetComponent<Canvas>();
			if (rootCanvas != null)
			{
				rootCanvas.overrideSorting = true;
				rootCanvas.sortingOrder = PopupSortingOrder;
				if (GetComponent<GraphicRaycaster>() == null)
				{
					gameObject.AddComponent<GraphicRaycaster>();
				}
				return;
			}

			Canvas parentCanvas = GetComponentInParent<Canvas>();
			if (parentCanvas != null && parentCanvas.sortingOrder < PopupSortingOrder)
			{
				Canvas nested = gameObject.AddComponent<Canvas>();
				nested.overrideSorting = true;
				nested.sortingOrder = PopupSortingOrder;
				if (GetComponent<GraphicRaycaster>() == null)
				{
					gameObject.AddComponent<GraphicRaycaster>();
				}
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

			UnityEngine.UI.Image backdrop = CreateImage(transform, "Backdrop", null, new Color(0.10f, 0.07f, 0.05f, 0.60f), true);
			Stretch(backdrop.rectTransform);
			_backdropRoot = backdrop.gameObject;

			UnityEngine.UI.Image border = CreateImage(backdrop.transform, "StorageCardFrame", cardSprite, WoodDark, true);
			border.type = GetSlicedType(cardSprite);
			SetRect(border.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(1180f, 740f));
			_cardTransform = border.rectTransform;

			UnityEngine.UI.Image cardBody = CreateImage(border.transform, "StorageCardBody", cardSprite, CreamWarm, false);
			cardBody.type = GetSlicedType(cardSprite);
			Stretch(cardBody.rectTransform, 6f);

			BuildHeader(cardBody.transform);
			BuildDepositBanner(cardBody.transform);
			BuildScrollList(cardBody.transform);
			BindStaticButtons();

			_isBuilt = true;
		}

		private void BuildHeader(Transform parent)
		{
			_headerBarImage = CreateImage(parent, "HeaderBar", cardSprite, ChillerAccent, false);
			_headerBarImage.type = GetSlicedType(cardSprite);
			SetRect(_headerBarImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 86f));

			_accentStripImage = CreateImage(parent, "HeaderAccentStrip", null, WoodDark, false);
			SetRect(_accentStripImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(0f, 5f));

			_titleText = CreateText(_headerBarImage.transform, "TitleText", "CHILLER", 32, CreamWarm, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(_titleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(360f, 52f));

			// Capacity progress bar on right side of header
			UnityEngine.UI.Image track = CreateImage(_headerBarImage.transform, "CapacityTrack", barTrackSprite, new Color32(236, 224, 200, 255), false);
			track.type = GetSlicedType(barTrackSprite);
			SetRect(track.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-94f, 0f), new Vector2(340f, 38f));
			track.gameObject.AddComponent<RectMask2D>();

			_capacityFillImage = CreateImage(track.transform, "CapacityFill", barFillSprite, MatchaGreen, false);
			_capacityFillImage.type = GetSlicedType(barFillSprite);
			_capacityFillRt = _capacityFillImage.rectTransform;
			_capacityFillRt.anchorMin = Vector2.zero;
			_capacityFillRt.anchorMax = new Vector2(0.5f, 1f);
			_capacityFillRt.offsetMin = new Vector2(3f, 3f);
			_capacityFillRt.offsetMax = new Vector2(-3f, -3f);

			_capacityText = CreateText(track.transform, "CapacityText", "Slot: 0/40", 18, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(_capacityText.rectTransform, 4f);

			_closeButton = CreateCozyButton(_headerBarImage.transform, "CloseButton", "X", CoralRed, CreamWarm, 24, out _);
			SetRect(_closeButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(54f, 50f));
		}

		private void BuildDepositBanner(Transform parent)
		{
			RectTransform bannerRt = CreateRect(parent, "DepositBannerRoot");
			SetRect(bannerRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(-40f, 64f));
			_depositBannerRoot = bannerRt.gameObject;

			_depositAllButton = CreateCozyButton(bannerRt, "DepositAllButton", "Setor Semua dari Tas (+0 item)", MatchaGreen, CreamWarm, 21, out _depositAllLabel);
			Stretch(_depositAllButton.GetComponent<RectTransform>());
		}

		private void BuildScrollList(Transform parent)
		{
			UnityEngine.UI.Image listBg = CreateImage(parent, "ListContainerBg", cardSprite, CreamBody, false);
			listBg.type = GetSlicedType(cardSprite);
			_scrollRectTransform = listBg.rectTransform;
			_scrollRectTransform.anchorMin = Vector2.zero;
			_scrollRectTransform.anchorMax = Vector2.one;
			_scrollRectTransform.offsetMin = new Vector2(20f, 18f);
			_scrollRectTransform.offsetMax = new Vector2(-20f, -178f);

			GameObject scrollGo = new GameObject("StorageScrollView", typeof(RectTransform), typeof(ScrollRect));
			scrollGo.transform.SetParent(listBg.transform, false);
			Stretch(scrollGo.GetComponent<RectTransform>(), 8f);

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
			contentRt.sizeDelta = Vector2.zero;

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
			_listContent = contentRt;

			_emptyHintText = CreateText(listBg.transform, "EmptyHintText", "Daftar bahan belum diisi.", 22, WoodMuted, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(_emptyHintText.rectTransform, 24f);
			_emptyHintText.gameObject.SetActive(false);
		}

		private void BindStaticButtons()
		{
			if (_closeButton != null)
			{
				_closeButton.onClick.RemoveListener(HandleCloseClicked);
				_closeButton.onClick.AddListener(HandleCloseClicked);
			}
			if (_depositAllButton != null)
			{
				_depositAllButton.onClick.RemoveListener(HandleDepositAllClicked);
				_depositAllButton.onClick.AddListener(HandleDepositAllClicked);
			}
		}

		private void ApplyHeaderTheme()
		{
			if (_headerBarImage != null) _headerBarImage.color = _accentColor;
			if (_accentStripImage != null)
			{
				_accentStripImage.color = Color.Lerp(_accentColor, WoodDark, 0.45f);
			}
			if (_titleText != null) _titleText.text = string.IsNullOrEmpty(_title) ? "STORAGE" : _title;
		}

		private void RebuildRows()
		{
			if (_listContent == null) return;

			for (int i = _listContent.childCount - 1; i >= 0; i--)
			{
				Destroy(_listContent.GetChild(i).gameObject);
			}
			_rows.Clear();

			if (_ingredients == null || _ingredients.Length == 0)
			{
				if (_emptyHintText != null) _emptyHintText.gameObject.SetActive(true);
				return;
			}

			int validCount = 0;
			for (int i = 0; i < _ingredients.Length; i++)
			{
				IngredientDefinition ing = _ingredients[i];
				if (ing == null || !string.Equals(ing.PreferredContainerId, _containerId, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				validCount++;
				UnityEngine.UI.Image rowImg = CreateImage(_listContent, $"StorageRow_{ing.IngredientId}", barFillSprite, CreamCard, false);
				rowImg.type = GetSlicedType(barFillSprite);
				LayoutElement le = rowImg.gameObject.AddComponent<LayoutElement>();
				le.minHeight = 90f;
				le.preferredHeight = 90f;

				// Left: Icon
				UnityEngine.UI.Image iconFrame = CreateImage(rowImg.transform, "IconFrame", pillSprite, new Color32(239, 224, 198, 255), false);
				iconFrame.type = GetSlicedType(pillSprite);
				SetRect(iconFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(64f, 64f));

				UnityEngine.UI.Image iconImg = CreateImage(iconFrame.transform, "Icon", ing.Icon, ing.Icon != null ? Color.white : ing.VisualColor, false);
				iconImg.preserveAspect = ing.Icon != null;
				Stretch(iconImg.rectTransform, 9f);

				// Top-left: Name + Di Tas pill
				GameObject topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				topRow.transform.SetParent(rowImg.transform, false);
				RectTransform topRt = topRow.GetComponent<RectTransform>();
				topRt.anchorMin = new Vector2(0f, 1f);
				topRt.anchorMax = new Vector2(1f, 1f);
				topRt.pivot = new Vector2(0f, 1f);
				topRt.offsetMin = new Vector2(92f, -44f);
				topRt.offsetMax = new Vector2(-380f, -10f);

				HorizontalLayoutGroup topHlg = topRow.GetComponent<HorizontalLayoutGroup>();
				topHlg.spacing = 10f;
				topHlg.childAlignment = TextAnchor.MiddleLeft;
				topHlg.childControlWidth = true;
				topHlg.childControlHeight = true;
				topHlg.childForceExpandWidth = false;
				topHlg.childForceExpandHeight = false;

				UnityEngine.UI.Text nameTxt = CreateText(topRow.transform, "NameText", ing.DisplayName, 21, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
				ContentSizeFitter nameFitter = nameTxt.gameObject.AddComponent<ContentSizeFitter>();
				nameFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
				nameFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
				LayoutElement nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
				nameLe.minHeight = 30f;
				nameLe.preferredHeight = 30f;

				UnityEngine.UI.Image bagPill = CreateImage(topRow.transform, "BagPill", pillSprite, new Color32(214, 231, 245, 255), false);
				bagPill.type = GetSlicedType(pillSprite);
				LayoutElement bagLe = bagPill.gameObject.AddComponent<LayoutElement>();
				bagLe.minWidth = 100f;
				bagLe.preferredWidth = 112f;
				bagLe.minHeight = 26f;
				bagLe.preferredHeight = 26f;

				UnityEngine.UI.Text bagTxt = CreateText(bagPill.transform, "BagText", "Di Tas: 0", 14, new Color32(36, 83, 122, 255), FontStyle.Bold, TextAnchor.MiddleCenter);
				Stretch(bagTxt.rectTransform, 2f);
				bagTxt.verticalOverflow = VerticalWrapMode.Overflow;

				// Bottom-left: Stock & Grade info
				UnityEngine.UI.Text infoTxt = CreateText(rowImg.transform, "StockInfoText", "Stok: 0", 17, WoodMuted, FontStyle.Bold, TextAnchor.MiddleLeft);
				infoTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
				infoTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
				infoTxt.rectTransform.offsetMin = new Vector2(92f, 12f);
				infoTxt.rectTransform.offsetMax = new Vector2(-380f, 42f);
				infoTxt.supportRichText = true;

				// Right: Action buttons container
				GameObject actionsGo = new GameObject("ActionButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				actionsGo.transform.SetParent(rowImg.transform, false);
				RectTransform actRt = actionsGo.GetComponent<RectTransform>();
				actRt.anchorMin = new Vector2(1f, 0.5f);
				actRt.anchorMax = new Vector2(1f, 0.5f);
				actRt.pivot = new Vector2(1f, 0.5f);
				actRt.anchoredPosition = new Vector2(-14f, 0f);
				actRt.sizeDelta = new Vector2(360f, 52f);

				HorizontalLayoutGroup actHlg = actionsGo.GetComponent<HorizontalLayoutGroup>();
				actHlg.spacing = 8f;
				actHlg.childAlignment = TextAnchor.MiddleRight;
				actHlg.childControlWidth = false;
				actHlg.childControlHeight = true;
				actHlg.childForceExpandWidth = false;
				actHlg.childForceExpandHeight = false;

				IngredientDefinition captured = ing;
				UnityEngine.UI.Button depositBtn = CreateActionButton(actionsGo.transform, "SetorBtn", "Setor", BlueAction, CreamWarm, 82f, () => HandleDepositSingle(captured));
				UnityEngine.UI.Button takeBtn = CreateActionButton(actionsGo.transform, "AmbilBtn", "Ambil", MatchaGreen, CreamWarm, 88f, () => HandleTakeOne(captured));
				UnityEngine.UI.Button minusOneBtn = CreateActionButton(actionsGo.transform, "MinusOneBtn", "-1", OrangeSoft, CreamWarm, 56f, () => HandleMinusOne(captured));
				UnityEngine.UI.Button removeAllBtn = CreateActionButton(actionsGo.transform, "HapusBtn", "Hapus", CoralRed, CreamWarm, 82f, () => HandleRemoveAll(captured));

				_rows.Add(new RowView
				{
					Ingredient = ing,
					StockInfoText = infoTxt,
					BagPillGo = bagPill.gameObject,
					BagPillText = bagTxt,
					TakeBtn = takeBtn,
					TakeImg = takeBtn.targetGraphic as UnityEngine.UI.Image,
					DepositBtn = depositBtn,
					MinusOneBtn = minusOneBtn,
					MinusOneImg = minusOneBtn.targetGraphic as UnityEngine.UI.Image,
					RemoveAllBtn = removeAllBtn,
					RemoveAllImg = removeAllBtn.targetGraphic as UnityEngine.UI.Image
				});
			}

			if (_emptyHintText != null) _emptyHintText.gameObject.SetActive(validCount == 0);
			LayoutRebuilder.ForceRebuildLayoutImmediate(_listContent);
		}

		public void RefreshState()
		{
			if (_stock == null) return;

			int used = _stock.GetUsedSlots(_containerId);
			int cap = Mathf.Max(1, _stock.GetCapacity(_containerId));
			float ratio = Mathf.Clamp01((float)used / cap);

			if (_capacityFillRt != null)
			{
				_capacityFillRt.anchorMax = new Vector2(ratio, 1f);
			}
			if (_capacityFillImage != null)
			{
				_capacityFillImage.color = ratio >= 0.9f ? CoralRed : MatchaGreen;
			}
			if (_capacityText != null)
			{
				_capacityText.text = $"Slot: {used}/{cap}";
			}

			int bagTotal = _countMatchingBag != null ? _countMatchingBag() : 0;
			bool showBanner = bagTotal > 0;
			if (_depositBannerRoot != null) _depositBannerRoot.SetActive(showBanner);
			if (_depositAllLabel != null && showBanner)
			{
				_depositAllLabel.text = $"Setor Semua dari Tas (+{bagTotal} item)";
			}
			if (_scrollRectTransform != null)
			{
				_scrollRectTransform.offsetMax = new Vector2(-20f, showBanner ? -178f : -106f);
			}

			bool playerHasItem = _player != null && _player.HasItem;

			for (int i = 0; i < _rows.Count; i++)
			{
				RowView row = _rows[i];
				if (row.Ingredient == null) continue;

				string id = row.Ingredient.IngredientId;
				int qty = _stock.GetStock(_containerId, row.Ingredient);
				int inBag = _getBagCount != null ? _getBagCount(id) : 0;

				if (row.BagPillGo != null) row.BagPillGo.SetActive(inBag > 0);
				if (row.BagPillText != null && inBag > 0) row.BagPillText.text = $"Di Tas: {inBag}";

				if (row.StockInfoText != null)
				{
					if (qty > 0)
					{
						string unit = id == "beras_raw" ? " kg" : string.Empty;
						_stock.GetStarCounts(_containerId, id, qty, out int g1, out int g2, out int g3);
						string gradeSummary = FormatGradeSummary(g1, g2, g3);
						row.StockInfoText.text = $"<color=#462A16>Stok: {qty}{unit}</color>  •  {gradeSummary}";
					}
					else
					{
						row.StockInfoText.text = "<color=#B9382C>Habis</color>";
					}
				}

				if (row.DepositBtn != null) row.DepositBtn.gameObject.SetActive(inBag > 0);

				bool canTake = qty > 0 && !playerHasItem;
				SetButtonState(row.TakeBtn, row.TakeImg, MatchaGreen, canTake);

				bool hasStock = qty > 0;
				SetButtonState(row.MinusOneBtn, row.MinusOneImg, OrangeSoft, hasStock);
				SetButtonState(row.RemoveAllBtn, row.RemoveAllImg, CoralRed, hasStock);
			}
		}

		private static string FormatGradeSummary(int g1, int g2, int g3)
		{
			int types = (g1 > 0 ? 1 : 0) + (g2 > 0 ? 1 : 0) + (g3 > 0 ? 1 : 0);
			if (types <= 1)
			{
				if (g3 > 0) return "<color=#B87212>Grade 3 ★★★</color>";
				if (g2 > 0) return "<color=#2E7D32>Grade 2 ★★</color>";
				return "<color=#7E5638>Grade 1 ★</color>";
			}

			List<string> parts = new List<string>(3);
			if (g1 > 0) parts.Add($"★1:{g1}");
			if (g2 > 0) parts.Add($"★2:{g2}");
			if (g3 > 0) parts.Add($"★3:{g3}");
			return $"<color=#2E7D32>{string.Join(" ", parts)}</color>";
		}

		private static void SetButtonState(UnityEngine.UI.Button btn, UnityEngine.UI.Image img, Color activeColor, bool enabled)
		{
			if (btn != null) btn.interactable = enabled;
			if (img != null) img.color = enabled ? activeColor : DisabledBg;
		}

		private void HandleCloseClicked()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			Close();
		}

		private void HandleDepositAllClicked()
		{
			_onDepositAll?.Invoke();
			RefreshState();
		}

		private void HandleDepositSingle(IngredientDefinition ing)
		{
			if (ing == null) return;
			_onDepositSingle?.Invoke(ing);
			RefreshState();
		}

		private void HandleTakeOne(IngredientDefinition ing)
		{
			if (ing == null) return;
			_onTakeOne?.Invoke(ing);
			Close();
		}

		private void HandleMinusOne(IngredientDefinition ing)
		{
			if (ing == null || _stock == null) return;
			if (_stock.TryTake(_containerId, ing, 1))
			{
				_stock.PopStar(_containerId, ing.IngredientId);
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.trashDump);
				RefreshState();
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			}
		}

		private void HandleRemoveAll(IngredientDefinition ing)
		{
			if (ing == null || _stock == null) return;
			if (_stock.TryRemoveAll(_containerId, ing))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.trashDump);
				RefreshState();
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			}
		}

		private UnityEngine.UI.Button CreateActionButton(
			Transform parent,
			string goName,
			string label,
			Color bgColor,
			Color textColor,
			float width,
			Action onClick)
		{
			UnityEngine.UI.Button btn = CreateCozyButton(parent, goName, label, bgColor, textColor, 17, out _);
			btn.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 46f);
			btn.onClick.AddListener(() => onClick?.Invoke());
			return btn;
		}

		private void ResolveCozyAssets()
		{
			if (uiFont == null)
			{
				uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}

			// Cari sprite yang sudah ter-load di scene/canvas aktif (bekerja di Editor & Android Build)
			if (cardSprite == null || barFillSprite == null || barTrackSprite == null || buttonSprite == null || pillSprite == null)
			{
				Sprite[] loaded = Resources.FindObjectsOfTypeAll<Sprite>();
				for (int i = 0; i < loaded.Length; i++)
				{
					Sprite s = loaded[i];
					if (s == null) continue;
					if (cardSprite == null && s.name == "Cozy_CardPanel") cardSprite = s;
					else if (barFillSprite == null && s.name == "Cozy_BarFill") barFillSprite = s;
					else if (barTrackSprite == null && s.name == "Cozy_BarTrack") barTrackSprite = s;
					else if (buttonSprite == null && s.name == "Cozy_Button") buttonSprite = s;
					else if (pillSprite == null && s.name == "Cozy_PillBar") pillSprite = s;
				}
			}

#if UNITY_EDITOR
			if (cardSprite == null) cardSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_CardPanel.png");
			if (barFillSprite == null) barFillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
			if (barTrackSprite == null) barTrackSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarTrack.png");
			if (buttonSprite == null) buttonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Button.png");
			if (pillSprite == null) pillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
#endif
			if (cardSprite == null) cardSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (barFillSprite == null) barFillSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (barTrackSprite == null) barTrackSprite = RuntimeUiFactory.CozyTrackSprite;
			if (buttonSprite == null) buttonSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (pillSprite == null) pillSprite = RuntimeUiFactory.CozyPillSprite;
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
			cb.disabledColor = new Color(1f, 1f, 1f, 0.85f);
			btn.colors = cb;

			labelOut = CreateText(img.transform, "Label", label, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(labelOut.rectTransform, 4f);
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
