using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// HUD mobile untuk scene Kota & Toko dengan tema Cozy Pastel-Wood yang seragam
	/// dengan Kios: SafeArea, panel kiri-atas (uang/tas/energi/lapar), pill hari & jam
	/// di tengah-atas, tombol HP di kanan-atas, joystick, dan tombol aksi bulat icon-only.
	/// </summary>
	public class TownHudBootstrap : MonoBehaviour
	{
		[Header("Smartphone Prefab")]
		[SerializeField] private GameObject smartphoneOverlayPrefab;

		[Header("Cozy UI Sprites (Assets/Art/UI/CozyIcons)")]
		[SerializeField] private Sprite cozyCardPanelSprite;
		[SerializeField] private Sprite cozyPillBarSprite;
		[SerializeField] private Sprite cozyButtonSprite;
		[SerializeField] private Sprite cozyBarTrackSprite;
		[SerializeField] private Sprite cozyBarFillSprite;
		[SerializeField] private Sprite cozyCircleSprite;
		[SerializeField] private Sprite iconCoinSprite;
		[SerializeField] private Sprite iconPhoneSprite;
		[SerializeField] private Sprite iconActionSprite;
		[SerializeField] private Sprite iconDoorSprite;

		private PlayerCarryInteractor _interactor;
		private IsometricCharacterController _controller;
		private GameDayManager _dayManager;
		private PlayerVitals _vitals;

		private Transform _safeAreaRoot;
		private Button _actionButton;
		private Image _actionButtonImage;
		private Image _actionIconImage;
		private CanvasGroup _actionCanvasGroup;
		private GameObject _promptPillRoot;
		private Text _promptPillText;

		private Text _moneyText;
		private Text _bagText;
		private Text _clockText;
		private Image _energyFill;
		private Text _energyValueText;
		private Image _satietyFill;
		private Text _satietyValueText;

		private float _clockTickAccum;
		private bool _lastHasAction;
		private Vector3 _targetActionScale = Vector3.one * 0.94f;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color WoodMuted = new Color32(126, 86, 56, 255);
		private static readonly Color CreamLight = new Color32(255, 250, 240, 255);
		private static readonly Color CreamSoft = new Color32(246, 236, 217, 255);
		private static readonly Color DividerTan = new Color32(226, 209, 179, 255);
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);
		private static readonly Color TerracottaRed = new Color32(201, 74, 56, 255);
		private static readonly Color EnergyGold = new Color32(236, 174, 56, 255);
		private static readonly Color SatietyLeaf = new Color32(108, 176, 86, 255);

		public Sprite CozyCardPanelSprite => cozyCardPanelSprite;
		public Sprite CozyBarFillSprite => cozyBarFillSprite;
		public Sprite CozyPillBarSprite => cozyPillBarSprite;
		public Sprite CozyButtonSprite => cozyButtonSprite;
		public Sprite IconCoinSprite => iconCoinSprite;

#if UNITY_EDITOR
		private void OnValidate()
		{
			AutoLoadEditorSprites();
		}

		private void AutoLoadEditorSprites()
		{
			cozyCardPanelSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_CardPanel.png");
			cozyPillBarSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			cozyButtonSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Button.png");
			cozyBarTrackSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarTrack.png");
			cozyBarFillSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
			cozyCircleSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Circle.png");
			iconCoinSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Icon_Coin.png");
			iconPhoneSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Icon_Phone.png");
			iconActionSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Icon_Action.png");
			iconDoorSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Icon_Door.png");
		}
#endif

		private void Start()
		{
#if UNITY_EDITOR
			AutoLoadEditorSprites();
#endif
			Canvas canvas = GetComponent<Canvas>();
			if (canvas == null)
			{
				canvas = GetComponentInParent<Canvas>();
			}

			if (canvas == null)
			{
				Debug.LogWarning("[TownHudBootstrap] Komponen Canvas tidak ditemukan.");
				return;
			}

			EnsureCanvasScaler(canvas);
			_safeAreaRoot = EnsureSafeAreaRoot(canvas.transform);

			_interactor = FindAnyObjectByType<PlayerCarryInteractor>();
			_controller = _interactor != null
				? _interactor.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();
			_dayManager = FindAnyObjectByType<GameDayManager>();

			if (_interactor != null)
			{
				EnsurePlayerVitals();
				EnsureVirtualJoystick(_safeAreaRoot);
				BuildActionButton(_safeAreaRoot);
				BuildHotbarAndCarryLabel(_safeAreaRoot);
				_interactor.OnInteractionStateChanged += RefreshActionButton;
			}
			else
			{
				Debug.LogWarning("[TownHudBootstrap] PlayerCarryInteractor tidak ditemukan di scene; memuat HUD Top & HP.");
			}

			BuildTopLeftCozyCard(_safeAreaRoot);
			BuildTopCenterClockPill(_safeAreaRoot);
			BuildSmartphoneHud(canvas.transform, _safeAreaRoot);
			KitchenDebugMenuUI.Create(canvas.transform);
			EnsureCameraTarget();

			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged += RefreshHudData;
			}
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged += RefreshHudData;
			}

			RefreshActionButton();
			RefreshHudData();
		}

		private void Update()
		{
			if (_actionButton != null)
			{
				Transform btnTr = _actionButton.transform;
				if ((btnTr.localScale - _targetActionScale).sqrMagnitude > 0.0001f)
				{
					btnTr.localScale = Vector3.Lerp(btnTr.localScale, _targetActionScale, Time.unscaledDeltaTime * 14f);
				}
			}

			_clockTickAccum += Time.deltaTime;
			if (_clockTickAccum >= 0.25f)
			{
				_clockTickAccum = 0f;
				RefreshHudData();
			}
		}

		private void OnDestroy()
		{
			if (_interactor != null)
			{
				_interactor.OnInteractionStateChanged -= RefreshActionButton;
			}

			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= RefreshHudData;
			}
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged -= RefreshHudData;
			}
		}

		private static void EnsureCanvasScaler(Canvas canvas)
		{
			CanvasScaler cs = canvas.GetComponent<CanvasScaler>();
			if (cs != null && cs.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
			{
				cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				cs.referenceResolution = new Vector2(1920f, 1080f);
				cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
				cs.matchWidthOrHeight = 0.5f;
			}
		}

		private static Transform EnsureSafeAreaRoot(Transform canvasTransform)
		{
			Transform existing = canvasTransform.Find("SafeAreaRoot");
			if (existing != null)
			{
				if (existing.GetComponent<HudSafeArea>() == null)
				{
					existing.gameObject.AddComponent<HudSafeArea>();
				}
				return existing;
			}

			GameObject go = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(HudSafeArea));
			go.transform.SetParent(canvasTransform, false);
			RectTransform rt = go.GetComponent<RectTransform>();
			RuntimeUiFactory.Stretch(rt);
			return go.transform;
		}

		private void EnsurePlayerVitals()
		{
			if (_interactor == null) return;
			_vitals = _interactor.GetComponent<PlayerVitals>();
			if (_vitals == null)
			{
				_vitals = _interactor.gameObject.AddComponent<PlayerVitals>();
			}
		}

		private void EnsureVirtualJoystick(Transform hudRoot)
		{
			MobileVirtualJoystick existing = FindAnyObjectByType<MobileVirtualJoystick>();
			if (existing != null)
			{
				if (_controller != null && Camera.main != null)
				{
					_controller.ConfigureReferences(existing, Camera.main.transform);
				}
				return;
			}

			Image touchZone = RuntimeUiFactory.CreateImage(
				hudRoot,
				"JoystickTouchZone",
				new Color(0f, 0f, 0f, 0f),
				raycastTarget: true);
			RuntimeUiFactory.SetRect(
				touchZone.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0.24f, 0.38f),
				new Vector2(0f, 0f),
				Vector2.zero,
				Vector2.zero);
			touchZone.rectTransform.offsetMin = Vector2.zero;
			touchZone.rectTransform.offsetMax = Vector2.zero;

			Sprite circleSprite = ResolveSprite(cozyCircleSprite, RuntimeUiFactory.CozyCircleSprite);

			Image bg = RuntimeUiFactory.CreateImage(
				touchZone.transform,
				"JoystickBackground",
				new Color(1f, 0.98f, 0.94f, 0.28f),
				raycastTarget: false);
			bg.sprite = circleSprite;
			RuntimeUiFactory.SetRect(
				bg.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0f, 0f),
				new Vector2(0.5f, 0.5f),
				new Vector2(180f, 180f),
				new Vector2(210f, 210f));

			Image handle = RuntimeUiFactory.CreateImage(
				bg.transform,
				"JoystickHandle",
				new Color(1f, 0.98f, 0.94f, 0.78f),
				raycastTarget: false);
			handle.sprite = circleSprite;
			RuntimeUiFactory.SetRect(
				handle.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(96f, 96f));

			MobileVirtualJoystick joystick = touchZone.gameObject.AddComponent<MobileVirtualJoystick>();
			joystick.ConfigureReferences(bg.rectTransform, handle.rectTransform, floating: true);

			if (_controller != null && Camera.main != null)
			{
				_controller.ConfigureReferences(joystick, Camera.main.transform);
			}
		}

		private void BuildTopLeftCozyCard(Transform hudRoot)
		{
			Sprite cardSpr = ResolveSprite(cozyCardPanelSprite, RuntimeUiFactory.CozyBubbleSprite);
			Sprite pillSpr = ResolveSprite(cozyPillBarSprite, RuntimeUiFactory.CozyPillSprite);
			Sprite coinSpr = ResolveSprite(iconCoinSprite, RuntimeUiFactory.CozyCoinIcon);

			Image border = RuntimeUiFactory.CreateImage(hudRoot, "TopLeftStatusPanel", WoodDark, raycastTarget: false);
			border.sprite = cardSpr;
			border.type = GetSlicedType(cardSpr);
			RuntimeUiFactory.SetRect(
				border.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(24f, -20f),
				new Vector2(452f, 196f));

			Image fill = RuntimeUiFactory.CreateImage(border.transform, "CardBody", CreamLight, raycastTarget: false);
			fill.sprite = cardSpr;
			fill.type = GetSlicedType(cardSpr);
			RuntimeUiFactory.Stretch(fill.rectTransform, 5f);

			// Baris 1: Uang (kiri) & Kapasitas Tas (kanan)
			Image coinImg = RuntimeUiFactory.CreateImage(fill.transform, "CoinIcon", Color.white, raycastTarget: false);
			coinImg.sprite = coinSpr;
			coinImg.preserveAspect = true;
			RuntimeUiFactory.SetRect(
				coinImg.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 0.5f),
				new Vector2(16f, -34f),
				new Vector2(34f, 34f));

			_moneyText = RuntimeUiFactory.CreateText(fill.transform, "MoneyText", "Rp 0", 24, WoodText, TextAnchor.MiddleLeft);
			_moneyText.fontStyle = FontStyle.Bold;
			_moneyText.resizeTextForBestFit = true;
			_moneyText.resizeTextMinSize = 16;
			_moneyText.resizeTextMaxSize = 24;
			RuntimeUiFactory.SetRect(
				_moneyText.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 0.5f),
				new Vector2(58f, -34f),
				new Vector2(236f, 40f));

			Image bagPill = RuntimeUiFactory.CreateImage(fill.transform, "BagPill", CreamSoft, raycastTarget: false);
			bagPill.sprite = pillSpr;
			bagPill.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.SetRect(
				bagPill.rectTransform,
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(1f, 0.5f),
				new Vector2(-14f, -34f),
				new Vector2(138f, 36f));

			_bagText = RuntimeUiFactory.CreateText(bagPill.transform, "BagText", "Tas: 0/10", 17, WoodText, TextAnchor.MiddleCenter);
			_bagText.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.Stretch(_bagText.rectTransform, 6f);

			// Divider tipis
			Image divider = RuntimeUiFactory.CreateImage(fill.transform, "Divider", DividerTan, raycastTarget: false);
			RuntimeUiFactory.SetRect(
				divider.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(1f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0f, -66f),
				new Vector2(-28f, 2f));

			// Baris 2: Energi
			BuildVitalBarRow(fill.transform, "EnergyRow", "Energi", -96f, EnergyGold, out _energyFill, out _energyValueText);

			// Baris 3: Lapar
			BuildVitalBarRow(fill.transform, "SatietyRow", "Lapar", -144f, SatietyLeaf, out _satietyFill, out _satietyValueText);
		}

		private void BuildVitalBarRow(
			Transform parent,
			string rowName,
			string label,
			float yPos,
			Color fillColor,
			out Image fillOut,
			out Text valueTextOut)
		{
			Sprite trackSpr = ResolveSprite(cozyBarTrackSprite, RuntimeUiFactory.CozyTrackSprite);
			Sprite fillSpr = ResolveSprite(cozyBarFillSprite, RuntimeUiFactory.WhiteSprite);

			GameObject row = new GameObject(rowName, typeof(RectTransform));
			row.transform.SetParent(parent, false);
			RectTransform rowRt = row.GetComponent<RectTransform>();
			RuntimeUiFactory.SetRect(rowRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, yPos), new Vector2(-28f, 34f));

			Text title = RuntimeUiFactory.CreateText(row.transform, "Label", label, 18, WoodMuted, TextAnchor.MiddleLeft);
			title.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(76f, 30f));

			Image track = RuntimeUiFactory.CreateImage(row.transform, "Track", CreamSoft, raycastTarget: false);
			track.sprite = trackSpr;
			track.type = GetSlicedType(trackSpr);
			RuntimeUiFactory.SetRect(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(11f, 0f), new Vector2(-146f, 24f));

			fillOut = RuntimeUiFactory.CreateImage(track.transform, "Fill", fillColor, raycastTarget: false);
			fillOut.sprite = fillSpr;
			fillOut.type = Image.Type.Filled;
			fillOut.fillMethod = Image.FillMethod.Horizontal;
			fillOut.fillOrigin = (int)Image.OriginHorizontal.Left;
			fillOut.fillAmount = 1f;
			RuntimeUiFactory.Stretch(fillOut.rectTransform, 3f);

			valueTextOut = RuntimeUiFactory.CreateText(row.transform, "ValueText", "100%", 17, WoodText, TextAnchor.MiddleRight);
			valueTextOut.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(valueTextOut.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(60f, 30f));
		}

		private void BuildTopCenterClockPill(Transform hudRoot)
		{
			Sprite pillSpr = ResolveSprite(cozyPillBarSprite, RuntimeUiFactory.CozyPillSprite);

			Image border = RuntimeUiFactory.CreateImage(hudRoot, "ClockBanner", WoodDark, raycastTarget: false);
			border.sprite = pillSpr;
			border.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.SetRect(
				border.rectTransform,
				new Vector2(0.5f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0f, -20f),
				new Vector2(316f, 62f));

			Image fill = RuntimeUiFactory.CreateImage(border.transform, "Fill", CreamLight, raycastTarget: false);
			fill.sprite = pillSpr;
			fill.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.Stretch(fill.rectTransform, 4f);

			_clockText = RuntimeUiFactory.CreateText(fill.transform, "ClockText", "Hari 1  •  00:00", 21, WoodText, TextAnchor.MiddleCenter);
			_clockText.fontStyle = FontStyle.Bold;
			_clockText.resizeTextForBestFit = true;
			_clockText.resizeTextMinSize = 15;
			_clockText.resizeTextMaxSize = 22;
			RuntimeUiFactory.Stretch(_clockText.rectTransform, 14f);
		}

		private void BuildActionButton(Transform hudRoot)
		{
			Sprite circleSpr = ResolveSprite(cozyCircleSprite, RuntimeUiFactory.CozyCircleSprite);
			Sprite pillSpr = ResolveSprite(cozyPillBarSprite, RuntimeUiFactory.CozyPillSprite);
			Sprite defaultIcon = ResolveSprite(iconActionSprite, RuntimeUiFactory.CozyHandIcon);

			Image pill = RuntimeUiFactory.CreateImage(
				hudRoot,
				"InteractPromptPill",
				CreamLight,
				raycastTarget: false);
			pill.sprite = pillSpr;
			pill.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.SetRect(
				pill.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(0.5f, 0f),
				new Vector2(-144f, 236f),
				new Vector2(256f, 52f));

			_promptPillText = RuntimeUiFactory.CreateText(
				pill.transform,
				"PromptText",
				string.Empty,
				19,
				WoodText,
				TextAnchor.MiddleCenter);
			_promptPillText.fontStyle = FontStyle.Bold;
			_promptPillText.resizeTextForBestFit = true;
			_promptPillText.resizeTextMinSize = 14;
			_promptPillText.resizeTextMaxSize = 20;
			RuntimeUiFactory.Stretch(_promptPillText.rectTransform, 16f);
			_promptPillRoot = pill.gameObject;
			_promptPillRoot.SetActive(false);

			Image ring = RuntimeUiFactory.CreateImage(
				hudRoot,
				"TownActionButton",
				WoodDark,
				raycastTarget: true);
			ring.sprite = circleSpr;
			RuntimeUiFactory.SetRect(
				ring.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(-52f, 38f),
				new Vector2(184f, 184f));

			_actionCanvasGroup = ring.gameObject.AddComponent<CanvasGroup>();
			_actionCanvasGroup.alpha = 0.45f;

			Image inner = RuntimeUiFactory.CreateImage(
				ring.transform,
				"Inner",
				MatchaGreen,
				raycastTarget: false);
			inner.sprite = circleSpr;
			RuntimeUiFactory.Stretch(inner.rectTransform, 6f);
			_actionButtonImage = inner;

			_actionButton = ring.gameObject.AddComponent<Button>();
			_actionButton.targetGraphic = inner;
			ColorBlock cb = _actionButton.colors;
			cb.normalColor = Color.white;
			cb.highlightedColor = new Color(1f, 0.98f, 0.94f, 1f);
			cb.pressedColor = new Color(0.82f, 0.84f, 0.80f, 1f);
			cb.disabledColor = new Color(0.55f, 0.58f, 0.54f, 0.72f);
			_actionButton.colors = cb;
			_actionButton.onClick.AddListener(HandleActionClicked);

			_actionIconImage = RuntimeUiFactory.CreateImage(
				inner.transform,
				"Icon",
				CreamLight,
				raycastTarget: false);
			_actionIconImage.sprite = defaultIcon;
			_actionIconImage.preserveAspect = true;
			RuntimeUiFactory.SetRect(
				_actionIconImage.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(88f, 88f));
		}

		private void BuildHotbarAndCarryLabel(Transform hudRoot)
		{
			if (FindAnyObjectByType<PlayerHotbarUI>() == null)
			{
				PlayerHotbarUI.Create(hudRoot, _interactor, _vitals);
			}

			if (FindAnyObjectByType<CarryItemFloatingLabel>() == null)
			{
				CarryItemFloatingLabel.Create(_interactor);
			}
		}

		private void BuildSmartphoneHud(Transform canvasTransform, Transform hudRoot)
		{
			SmartphoneUI phoneUi = FindAnyObjectByType<SmartphoneUI>(FindObjectsInactive.Include);
			if (phoneUi == null)
			{
				GameObject prefab = smartphoneOverlayPrefab != null
					? smartphoneOverlayPrefab
					: Resources.Load<GameObject>("UI/SmartphoneOverlay");

				if (prefab != null)
				{
					GameObject inst = Instantiate(prefab, canvasTransform, false);
					inst.name = "SmartphoneUI";
					phoneUi = inst.GetComponent<SmartphoneUI>();
				}
				else
				{
					phoneUi = SmartphoneUI.Create(canvasTransform, null, null);
				}
			}

			if (phoneUi != null)
			{
				// Let PhoneOverlay stay above SafeAreaRoot so backdrop covers screen edges.
				phoneUi.transform.SetAsLastSibling();

				Transform oldBtn = phoneUi.transform.Find("OpenPhoneButton");
				if (oldBtn != null)
				{
					oldBtn.gameObject.SetActive(false);
				}

				Button topRightBtn = CreateCozyOpenPhoneButton(hudRoot);
				phoneUi.BindOpenPhoneButton(topRightBtn);
			}
		}

		private Button CreateCozyOpenPhoneButton(Transform hudRoot)
		{
			Transform existing = hudRoot.Find("OpenPhoneButton");
			if (existing != null)
			{
				Button existingBtn = existing.GetComponent<Button>();
				if (existingBtn != null) return existingBtn;
			}

			Sprite btnSpr = ResolveSprite(cozyButtonSprite, RuntimeUiFactory.CozyPillSprite);
			Sprite phoneSpr = ResolveSprite(iconPhoneSprite, RuntimeUiFactory.CozyHandIcon);

			Image bg = RuntimeUiFactory.CreateImage(hudRoot, "OpenPhoneButton", TerracottaRed, raycastTarget: true);
			bg.sprite = btnSpr;
			bg.type = GetSlicedType(btnSpr);
			RuntimeUiFactory.SetRect(
				bg.rectTransform,
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(1f, 1f),
				new Vector2(-24f, -20f),
				new Vector2(102f, 92f));

			Button btn = bg.gameObject.AddComponent<Button>();
			btn.targetGraphic = bg;
			ColorBlock cb = btn.colors;
			cb.normalColor = Color.white;
			cb.highlightedColor = new Color(1f, 0.96f, 0.94f, 1f);
			cb.pressedColor = new Color(0.84f, 0.80f, 0.78f, 1f);
			btn.colors = cb;

			Image iconImg = RuntimeUiFactory.CreateImage(bg.transform, "Icon", CreamLight, raycastTarget: false);
			iconImg.sprite = phoneSpr;
			iconImg.preserveAspect = true;
			RuntimeUiFactory.SetRect(
				iconImg.rectTransform,
				new Vector2(0.5f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0f, -12f),
				new Vector2(40f, 40f));

			Text lbl = RuntimeUiFactory.CreateText(bg.transform, "Label", "HP", 22, CreamLight, TextAnchor.MiddleCenter);
			lbl.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(
				lbl.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(1f, 0f),
				new Vector2(0.5f, 0f),
				new Vector2(0f, 8f),
				new Vector2(-8f, 28f));

			return btn;
		}

		private void EnsureCameraTarget()
		{
			if (_controller == null || Camera.main == null)
			{
				return;
			}

			IsometricCameraFollow camFollow = Camera.main.GetComponent<IsometricCameraFollow>();
			if (camFollow != null)
			{
				camFollow.SetTarget(_controller.transform);
			}
		}

		private void HandleActionClicked()
		{
			if (_interactor != null)
			{
				_interactor.TryInteract();
			}
		}

		private void RefreshActionButton()
		{
			if (_actionButton == null || _actionButtonImage == null)
			{
				return;
			}

			string prompt = _interactor != null ? _interactor.CurrentPrompt : string.Empty;
			bool hasAction = !string.IsNullOrEmpty(prompt);

			_actionButton.interactable = hasAction;
			if (_actionCanvasGroup != null)
			{
				_actionCanvasGroup.alpha = hasAction ? 1f : 0.45f;
			}

			if (hasAction && !_lastHasAction)
			{
				_actionButton.transform.localScale = Vector3.one * 1.12f;
			}
			_lastHasAction = hasAction;
			_targetActionScale = Vector3.one * (hasAction ? 1f : 0.94f);

			if (_promptPillRoot != null)
			{
				_promptPillRoot.SetActive(hasAction);
				if (hasAction && _promptPillText != null)
				{
					string clean = prompt.Replace('\r', ' ').Replace('\n', ' ').Trim();
					while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
					_promptPillText.text = clean;
				}
			}

			if (_actionIconImage != null)
			{
				Sprite next = ResolveSprite(iconActionSprite, RuntimeUiFactory.CozyHandIcon);
				if (hasAction && _interactor != null)
				{
					IInteractable target = _interactor.CurrentTarget;
					if (target is CashierCounterStation || target is ShopCounterStation)
					{
						next = ResolveSprite(iconCoinSprite, RuntimeUiFactory.CozyCoinIcon);
					}
					else if (target is SceneTransitionStation)
					{
						next = ResolveSprite(iconDoorSprite, RuntimeUiFactory.CozyDoorIcon);
					}
				}
				_actionIconImage.sprite = next;
				_actionIconImage.color = next == iconCoinSprite || next == RuntimeUiFactory.CozyCoinIcon
					? Color.white
					: CreamLight;
			}
		}

		private void RefreshHudData()
		{
			GameSessionManager session = GameSessionManager.Instance;
			int money = session != null ? session.Money : 0;
			int bagUsed = session != null ? session.TotalShoppingBagItems : 0;
			int bagCap = session != null ? session.ShoppingBagCapacity : 10;

			if (_moneyText != null)
			{
				_moneyText.text = $"Rp {money:N0}";
			}
			if (_bagText != null)
			{
				_bagText.text = $"Tas: {bagUsed}/{bagCap}";
			}

			int dayNum = _dayManager != null ? _dayManager.DayNumber : (session != null ? session.DayNumber : 1);
			int totalMin = _dayManager != null
				? _dayManager.CurrentClockMinutes
				: (session != null ? Mathf.FloorToInt(session.CurrentData.currentTimeMinutes) : 0);
			totalMin = Mathf.Clamp(totalMin, 0, 1439);
			int hour = totalMin / 60;
			int min = totalMin % 60;

			if (_clockText != null)
			{
				var date = BusinessCalendar.GetDate(dayNum);
				_clockText.text = $"{date.ShortDayName}, {date.DayOfMonth} {date.ShortMonthName}  •  {hour:00}:{min:00}";
			}

			float energy01 = _vitals != null
				? _vitals.Energy01
				: (session != null ? Mathf.Clamp01(session.CurrentData.playerEnergy / 100f) : 1f);
			float satiety01 = _vitals != null
				? _vitals.Satiety01
				: (session != null ? Mathf.Clamp01(session.CurrentData.playerSatiety / 100f) : 1f);

			if (_energyFill != null) _energyFill.fillAmount = energy01;
			if (_energyValueText != null) _energyValueText.text = $"{Mathf.RoundToInt(energy01 * 100f)}%";
			if (_satietyFill != null) _satietyFill.fillAmount = satiety01;
			if (_satietyValueText != null) _satietyValueText.text = $"{Mathf.RoundToInt(satiety01 * 100f)}%";
		}

		private static Sprite ResolveSprite(Sprite primary, Sprite fallback)
		{
			return primary != null ? primary : fallback;
		}

		private static Image.Type GetSlicedType(Sprite sprite)
		{
			return sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
		}
	}
}
