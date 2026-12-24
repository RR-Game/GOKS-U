using UnityEngine;
using UnityEngine.SceneManagement;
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
		[SerializeField] private Sprite cozyJoystickRingSprite;
		[SerializeField] private Sprite cozyJoystickKnobSprite;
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
		private CozyTactileButton _actionTactile;
		private CanvasGroup _actionCanvasGroup;
		private GameObject _promptPillRoot;
		private CanvasGroup _promptPillCanvasGroup;
		private RectTransform _promptPillRect;
		private float _promptPillBaseY;
		private float _promptPillAnim01;
		private Text _promptPillText;

		private Text _moneyText;
		private Text _clockText;
		private Image _energyFill;
		private Text _energyValueText;

		private float _clockTickAccum;
		private bool _lastHasAction;
		private bool _playerControlsBuilt;
		private Vector3 _targetActionScale = Vector3.one * 0.94f;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);      // #52311B
		private static readonly Color WoodBorder = new Color32(107, 66, 38, 255);   // #6B4226
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);      // #462A16
		private static readonly Color WoodMuted = new Color32(117, 79, 52, 255);    // #754F34
		private static readonly Color CreamWood = new Color32(253, 246, 231, 255);  // #FDF6E7
		private static readonly Color CreamLight = new Color32(255, 250, 240, 255); // #FFFAF0
		private static readonly Color CreamSoft = new Color32(230, 213, 184, 255);  // #E6D5B8
		private static readonly Color DividerTan = new Color32(212, 190, 152, 255); // #D4BE98
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);  // #4F8A5B
		private static readonly Color TerracottaRed = new Color32(201, 74, 56, 255);// #C94A38
		private static readonly Color MoneyGreen = new Color32(61, 107, 70, 255);   // #3D6B46
		private static readonly Color GoldWarm = new Color32(242, 183, 73, 255);    // #F2B749
		private static readonly Color PillGoldBg = new Color32(255, 231, 163, 255); // #FFE7A3
		private static readonly Color PillGoldBorder = new Color32(194, 135, 43, 255);// #C2872B
		private static readonly Color EnergySky = new Color32(91, 155, 213, 255);   // #5B9BD5
		private static readonly Color EnergyWarn = new Color32(227, 155, 59, 255);  // #E39B3B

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
			cozyJoystickRingSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_JoystickRing.png");
			cozyJoystickKnobSprite ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_JoystickKnob.png");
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

			_interactor = PersistentPlayer.Instance != null
				? PersistentPlayer.Instance.GetComponent<PlayerCarryInteractor>()
				: FindAnyObjectByType<PlayerCarryInteractor>();
			_controller = _interactor != null
				? _interactor.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();
			_dayManager = FindAnyObjectByType<GameDayManager>();

			if (_interactor != null)
			{
				EnsurePlayerControlsBuilt(_interactor);
			}

			BuildTopLeftCozyCard(_safeAreaRoot);
			BuildSmartphoneHud(canvas.transform, _safeAreaRoot);
			KitchenDebugMenuUI.Create(canvas.transform);
			EnsureCameraTarget();

			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= RefreshHudData;
				GameSessionManager.Instance.OnSessionDataChanged += RefreshHudData;
				GameSessionManager.Instance.OnEnergyChanged -= HandleEnergyChanged;
				GameSessionManager.Instance.OnEnergyChanged += HandleEnergyChanged;
			}
			SceneManager.sceneLoaded -= HandleSceneLoaded;
			SceneManager.sceneLoaded += HandleSceneLoaded;
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged += RefreshHudData;
			}
			if (_vitals != null)
			{
				_vitals.OnVitalsChanged -= RefreshHudData;
				_vitals.OnVitalsChanged += RefreshHudData;
			}

			RefreshActionButton();
			RefreshHudData();
		}

		private void Update()
		{
			if (!_playerControlsBuilt && PersistentPlayer.Instance != null)
			{
				EnsurePlayerControlsBuilt(PersistentPlayer.Instance.GetComponent<PlayerCarryInteractor>());
			}

			if (_actionButton != null && _actionTactile == null)
			{
				Transform btnTr = _actionButton.transform;
				if ((btnTr.localScale - _targetActionScale).sqrMagnitude > 0.0001f)
				{
					btnTr.localScale = Vector3.Lerp(btnTr.localScale, _targetActionScale, Time.unscaledDeltaTime * 14f);
				}
			}

			UpdatePromptPillAnimation();

			_clockTickAccum += Time.deltaTime;
			if (_clockTickAccum >= 0.25f)
			{
				_clockTickAccum = 0f;
				RefreshHudData();
			}
		}

		private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			if (!_playerControlsBuilt && PersistentPlayer.Instance != null)
			{
				EnsurePlayerControlsBuilt(PersistentPlayer.Instance.GetComponent<PlayerCarryInteractor>());
			}
			RefreshHudData();
		}

		private void HandleEnergyChanged(float energy01)
		{
			ApplyEnergyBarVisual(energy01);
		}

		private void UpdatePromptPillAnimation()
		{
			if (_promptPillRoot == null) return;

			float target = _lastHasAction ? 1f : 0f;
			if (Mathf.Abs(_promptPillAnim01 - target) > 0.001f)
			{
				_promptPillAnim01 = Mathf.MoveTowards(_promptPillAnim01, target, Time.unscaledDeltaTime * 8.5f);
				float eased = _promptPillAnim01 * _promptPillAnim01 * (3f - 2f * _promptPillAnim01);
				if (_promptPillCanvasGroup != null) _promptPillCanvasGroup.alpha = eased;
				if (_promptPillRect != null)
				{
					Vector2 p = _promptPillRect.anchoredPosition;
					p.y = _promptPillBaseY - (1f - eased) * 10f;
					_promptPillRect.anchoredPosition = p;
					float s = Mathf.Lerp(0.92f, 1f, eased);
					_promptPillRect.localScale = new Vector3(s, s, 1f);
				}
			}

			if (_promptPillAnim01 <= 0.001f && !_lastHasAction && _promptPillRoot.activeSelf)
			{
				_promptPillRoot.SetActive(false);
			}
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= HandleSceneLoaded;
			if (_interactor != null)
			{
				_interactor.OnInteractionStateChanged -= RefreshActionButton;
			}

			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= RefreshHudData;
				GameSessionManager.Instance.OnEnergyChanged -= HandleEnergyChanged;
			}
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged -= RefreshHudData;
			}
			if (_vitals != null)
			{
				_vitals.OnVitalsChanged -= RefreshHudData;
			}
		}

		public void EnsurePlayerControlsBuilt(PlayerCarryInteractor interactor = null)
		{
			if (interactor == null)
			{
				interactor = PersistentPlayer.Instance != null
					? PersistentPlayer.Instance.GetComponent<PlayerCarryInteractor>()
					: FindAnyObjectByType<PlayerCarryInteractor>();
			}
			if (interactor == null || _safeAreaRoot == null) return;

			if (_interactor != null && _interactor != interactor)
			{
				_interactor.OnInteractionStateChanged -= RefreshActionButton;
			}

			_interactor = interactor;
			_controller = interactor.GetComponent<IsometricCharacterController>();

			if (!_playerControlsBuilt)
			{
				_playerControlsBuilt = true;
				EnsurePlayerVitals();
				EnsureVirtualJoystick(_safeAreaRoot);
				BuildActionButton(_safeAreaRoot);
				BuildHotbarAndCarryLabel(_safeAreaRoot);
			}
			else
			{
				EnsurePlayerVitals();
				MobileVirtualJoystick existingJoy = FindAnyObjectByType<MobileVirtualJoystick>();
				if (existingJoy != null && _controller != null && Camera.main != null)
				{
					_controller.ConfigureReferences(existingJoy, Camera.main.transform);
				}
			}

			_interactor.OnInteractionStateChanged -= RefreshActionButton;
			_interactor.OnInteractionStateChanged += RefreshActionButton;

			if (_vitals != null)
			{
				_vitals.OnVitalsChanged -= RefreshHudData;
				_vitals.OnVitalsChanged += RefreshHudData;
			}

			EnsureCameraTarget();
			RefreshActionButton();
			RefreshHudData();
		}

		public void RebindVitals(PlayerVitals vitals)
		{
			if (_vitals != null)
			{
				_vitals.OnVitalsChanged -= RefreshHudData;
			}

			_vitals = vitals != null
				? vitals
				: (PersistentPlayer.Instance != null
					? PersistentPlayer.Instance.GetComponent<PlayerVitals>()
					: FindAnyObjectByType<PlayerVitals>());

			if (_vitals != null)
			{
				_vitals.OnVitalsChanged -= RefreshHudData;
				_vitals.OnVitalsChanged += RefreshHudData;
				if (!_playerControlsBuilt)
				{
					EnsurePlayerControlsBuilt(_vitals.GetComponent<PlayerCarryInteractor>());
				}
			}

			RefreshHudData();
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
			Sprite ringSprite = cozyJoystickRingSprite;
			Sprite knobSprite = cozyJoystickKnobSprite;

			Image bg = RuntimeUiFactory.CreateImage(
				touchZone.transform,
				"JoystickBackground",
				ringSprite != null ? Color.white : new Color(0.99f, 0.96f, 0.90f, 0.45f),
				raycastTarget: false);
			bg.sprite = ringSprite != null ? ringSprite : circleSprite;
			RuntimeUiFactory.SetRect(
				bg.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0f, 0f),
				new Vector2(0.5f, 0.5f),
				new Vector2(180f, 180f),
				new Vector2(214f, 214f));

			Image handle = RuntimeUiFactory.CreateImage(
				bg.transform,
				"JoystickHandle",
				knobSprite != null ? Color.white : WoodDark,
				raycastTarget: false);
			handle.sprite = knobSprite != null ? knobSprite : circleSprite;
			RuntimeUiFactory.SetRect(
				handle.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(98f, 98f));

			if (knobSprite == null)
			{
				Image knobFill = RuntimeUiFactory.CreateImage(handle.transform, "KnobFill", CreamLight, false);
				knobFill.sprite = circleSprite;
				RuntimeUiFactory.Stretch(knobFill.rectTransform, 5f);

				Image dot = RuntimeUiFactory.CreateImage(knobFill.transform, "CenterDot", new Color32(214, 165, 110, 255), false);
				dot.sprite = circleSprite;
				RuntimeUiFactory.SetRect(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
			}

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
			Sprite circleSpr = ResolveSprite(cozyCircleSprite, RuntimeUiFactory.CozyCircleSprite);

			Image card = RuntimeUiFactory.CreateImage(hudRoot, "TopLeftStatusPanel", CreamWood, raycastTarget: false);
			card.sprite = cardSpr;
			card.type = GetSlicedType(cardSpr);
			RuntimeUiFactory.SetRect(
				card.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(24f, -20f),
				new Vector2(456f, 148f));
			Shadow cardShadow = card.gameObject.AddComponent<Shadow>();
			cardShadow.effectColor = WoodDark;
			cardShadow.effectDistance = new Vector2(0f, -4f);

			// Baris 1: Koin bulat Rp (#f2b749, border #6b4226) + nominal uang (#3d6b46) + Pill Tas (#ffe7a3)
			Image coinRim = RuntimeUiFactory.CreateImage(card.transform, "CoinRim", WoodBorder, raycastTarget: false);
			coinRim.sprite = circleSpr;
			RuntimeUiFactory.SetRect(coinRim.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, -34f), new Vector2(36f, 36f));

			Image coinFill = RuntimeUiFactory.CreateImage(coinRim.transform, "CoinFill", GoldWarm, raycastTarget: false);
			coinFill.sprite = circleSpr;
			RuntimeUiFactory.Stretch(coinFill.rectTransform, 3f);

			Text coinTxt = RuntimeUiFactory.CreateText(coinFill.transform, "RpTxt", "Rp", 14, WoodDark, TextAnchor.MiddleCenter);
			coinTxt.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.Stretch(coinTxt.rectTransform);

			_moneyText = RuntimeUiFactory.CreateText(card.transform, "MoneyText", "Rp 0", 24, MoneyGreen, TextAnchor.MiddleLeft);
			_moneyText.fontStyle = FontStyle.Bold;
			_moneyText.resizeTextForBestFit = true;
			_moneyText.resizeTextMinSize = 16;
			_moneyText.resizeTextMaxSize = 24;
			RuntimeUiFactory.SetRect(
				_moneyText.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(1f, 1f),
				new Vector2(0f, 0.5f),
				new Vector2(62f, -34f),
				new Vector2(-80f, 38f));

			// Baris 2: Hari X · HH:MM
			_clockText = RuntimeUiFactory.CreateText(card.transform, "DayClockText", "Hari 1 · 00:00", 18, WoodMuted, TextAnchor.MiddleLeft);
			_clockText.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(
				_clockText.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(1f, 1f),
				new Vector2(0f, 1f),
				new Vector2(18f, -58f),
				new Vector2(-36f, 28f));

			// Divider tipis
			Image divider = RuntimeUiFactory.CreateImage(card.transform, "Divider", DividerTan, raycastTarget: false);
			RuntimeUiFactory.SetRect(
				divider.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(1f, 1f),
				new Vector2(0.5f, 1f),
				new Vector2(0f, -90f),
				new Vector2(-36f, 2f));

			// Baris 3: 1 Bar Energi full-width (#5b9bd5)
			BuildVitalBarRow(card.transform, "EnergyRow", "Energi", -118f, EnergySky, out _energyFill, out _energyValueText);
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
			RuntimeUiFactory.SetRect(rowRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, yPos), new Vector2(-36f, 34f));

			Text title = RuntimeUiFactory.CreateText(row.transform, "Label", label, 17, WoodBorder, TextAnchor.MiddleLeft);
			title.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(72f, 28f));

			Image track = RuntimeUiFactory.CreateImage(row.transform, "Track", CreamSoft, raycastTarget: false);
			track.sprite = trackSpr;
			track.type = GetSlicedType(trackSpr);
			RuntimeUiFactory.SetRect(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), new Vector2(-140f, 22f));

			fillOut = RuntimeUiFactory.CreateImage(track.transform, "Fill", fillColor, raycastTarget: false);
			fillOut.sprite = fillSpr;
			fillOut.type = Image.Type.Filled;
			fillOut.fillMethod = Image.FillMethod.Horizontal;
			fillOut.fillOrigin = (int)Image.OriginHorizontal.Left;
			fillOut.fillAmount = 1f;
			RuntimeUiFactory.Stretch(fillOut.rectTransform, 3f);

			valueTextOut = RuntimeUiFactory.CreateText(row.transform, "ValueText", "100%", 16, WoodBorder, TextAnchor.MiddleRight);
			valueTextOut.fontStyle = FontStyle.Bold;
			RuntimeUiFactory.SetRect(valueTextOut.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(56f, 28f));
		}

		private void BuildActionButton(Transform hudRoot)
		{
			Sprite circleSpr = ResolveSprite(cozyCircleSprite, RuntimeUiFactory.CozyCircleSprite);
			Sprite pillSpr = ResolveSprite(cozyPillBarSprite, RuntimeUiFactory.CozyPillSprite);
			Sprite defaultIcon = ResolveSprite(iconActionSprite, RuntimeUiFactory.CozyHandIcon);

			Image pillBorder = RuntimeUiFactory.CreateImage(
				hudRoot,
				"InteractPromptPill",
				WoodDark,
				raycastTarget: false);
			pillBorder.sprite = pillSpr;
			pillBorder.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.SetRect(
				pillBorder.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(0.5f, 0f),
				new Vector2(-148f, 240f),
				new Vector2(276f, 54f));
			Shadow pillShadow = pillBorder.gameObject.AddComponent<Shadow>();
			pillShadow.effectColor = WoodDark;
			pillShadow.effectDistance = new Vector2(0f, -3f);
			pillShadow.useGraphicAlpha = true;

			Image pillInner = RuntimeUiFactory.CreateImage(
				pillBorder.transform,
				"Fill",
				CreamWood,
				raycastTarget: false);
			pillInner.sprite = pillSpr;
			pillInner.type = GetSlicedType(pillSpr);
			RuntimeUiFactory.Stretch(pillInner.rectTransform, 3f);

			_promptPillText = RuntimeUiFactory.CreateText(
				pillInner.transform,
				"PromptText",
				string.Empty,
				18,
				WoodText,
				TextAnchor.MiddleCenter);
			_promptPillText.fontStyle = FontStyle.Bold;
			_promptPillText.resizeTextForBestFit = true;
			_promptPillText.resizeTextMinSize = 13;
			_promptPillText.resizeTextMaxSize = 19;
			RuntimeUiFactory.Stretch(_promptPillText.rectTransform, 14f);

			_promptPillRoot = pillBorder.gameObject;
			_promptPillRect = pillBorder.rectTransform;
			_promptPillBaseY = _promptPillRect.anchoredPosition.y;
			_promptPillCanvasGroup = pillBorder.gameObject.AddComponent<CanvasGroup>();
			_promptPillCanvasGroup.alpha = 0f;
			_promptPillCanvasGroup.blocksRaycasts = false;
			_promptPillCanvasGroup.interactable = false;
			_promptPillAnim01 = 0f;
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
				new Vector2(-56f, 42f),
				new Vector2(184f, 184f));

			_actionCanvasGroup = ring.gameObject.AddComponent<CanvasGroup>();
			_actionCanvasGroup.alpha = 0.62f;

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

			Shadow ringShadow = ring.gameObject.AddComponent<Shadow>();
			ringShadow.effectColor = WoodDark;
			ringShadow.effectDistance = new Vector2(0f, -4f);
			ringShadow.useGraphicAlpha = true;

			_actionTactile = ring.gameObject.AddComponent<CozyTactileButton>();
			_actionTactile.Configure(ring.rectTransform, ringShadow, true);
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
			bg.gameObject.AddComponent<CozyTactileButton>();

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
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.55f);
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
				_actionCanvasGroup.alpha = hasAction ? 1f : 0.62f;
			}

			if (_actionTactile != null)
			{
				_actionTactile.SetBaseScale(hasAction ? 1f : 0.94f);
				if (hasAction && !_lastHasAction) _actionTactile.TriggerPop(1.10f);
			}
			else if (hasAction && !_lastHasAction)
			{
				_actionButton.transform.localScale = Vector3.one * 1.12f;
			}
			_lastHasAction = hasAction;
			_targetActionScale = Vector3.one * (hasAction ? 1f : 0.94f);

			if (_promptPillRoot != null)
			{
				if (hasAction)
				{
					_promptPillRoot.SetActive(true);
					if (_promptPillText != null)
					{
						string clean = prompt.Replace('\r', ' ').Replace('\n', ' ').Trim();
						while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
						_promptPillText.text = clean;
					}
				}
				else if (_promptPillAnim01 <= 0.001f)
				{
					_promptPillRoot.SetActive(false);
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

			if (_moneyText != null)
			{
				_moneyText.text = $"Rp {money:N0}";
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
				_clockText.text = $"Hari {Mathf.Max(1, dayNum)} · {hour:00}:{min:00}";
			}

			float energy01 = GameSessionManager.Instance != null
				? GameSessionManager.Instance.PlayerEnergy01
				: (_vitals != null ? _vitals.Energy01 : 1f);

			ApplyEnergyBarVisual(energy01);
		}

		private void ApplyEnergyBarVisual(float energy01)
		{
			float clamped = Mathf.Clamp01(energy01);
			if (_energyFill != null)
			{
				_energyFill.fillAmount = clamped;
				_energyFill.color = clamped > 0.45f
					? EnergySky
					: clamped > 0.20f ? EnergyWarn : TerracottaRed;
			}
			if (_energyValueText != null) _energyValueText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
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
