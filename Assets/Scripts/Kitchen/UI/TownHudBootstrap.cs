using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// HUD mobile untuk scene Kota/Toko (analog gaya Kios): joystick, tombol aksi,
	/// panel atas (uang/hari/tanggal/jam/tas), vitals, hotbar carry, label carry di atas pemain.
	/// </summary>
	public class TownHudBootstrap : MonoBehaviour
	{
		private PlayerCarryInteractor _interactor;
		private IsometricCharacterController _controller;
		private GameDayManager _dayManager;

		private Button _actionButton;
		private Image _actionButtonImage;
		private Image _actionIconImage;
		private CanvasGroup _actionCanvasGroup;
		private GameObject _promptPillRoot;
		private Text _promptPillText;
		private Text _topInfoText;
		private float _clockTickAccum;
		private bool _lastHasAction;
		private Vector3 _targetActionScale = Vector3.one * 0.94f;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color CreamLight = new Color32(255, 250, 240, 255);
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);

		private void Start()
		{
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

			_interactor = FindAnyObjectByType<PlayerCarryInteractor>();
			_controller = _interactor != null
				? _interactor.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();
			_dayManager = FindAnyObjectByType<GameDayManager>();

			if (_interactor == null)
			{
				Debug.LogWarning("[TownHudBootstrap] PlayerCarryInteractor tidak ditemukan di scene.");
				return;
			}

			EnsureVirtualJoystick(canvas.transform);
			BuildActionButton(canvas.transform);
			BuildTopInfoHud(canvas.transform);
			BuildVitalsAndHotbar(canvas.transform);
			EnsureCameraTarget();

			_interactor.OnInteractionStateChanged += RefreshActionButton;

			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged += RefreshTopInfo;
			}
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged += RefreshTopInfo;
			}

			RefreshActionButton();
			RefreshTopInfo();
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

			if (GameSessionManager.Instance == null)
			{
				return;
			}

			_clockTickAccum += Time.deltaTime;
			if (_clockTickAccum >= 0.25f)
			{
				_clockTickAccum = 0f;
				RefreshTopInfo();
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
				GameSessionManager.Instance.OnSessionDataChanged -= RefreshTopInfo;
			}
			if (_dayManager != null)
			{
				_dayManager.OnStateChanged -= RefreshTopInfo;
			}
		}

		private void EnsureVirtualJoystick(Transform canvasTransform)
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

			// Zona sentuh kiri-bawah (analog Kios)
			Image touchZone = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"JoystickTouchZone",
				new Color(0f, 0f, 0f, 0f),
				raycastTarget: true);
			RuntimeUiFactory.SetRect(
				touchZone.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0.2f, 0.35f),
				new Vector2(0f, 0f),
				Vector2.zero,
				Vector2.zero);
			touchZone.rectTransform.offsetMin = Vector2.zero;
			touchZone.rectTransform.offsetMax = Vector2.zero;

			Sprite circleSprite = CreateCircleSprite(128);

			Image bg = RuntimeUiFactory.CreateImage(
				touchZone.transform,
				"JoystickBackground",
				new Color(1f, 1f, 1f, 0.25f),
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
				new Color(1f, 1f, 1f, 0.72f),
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

		private static Sprite CreateCircleSprite(int size)
		{
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			float r = size * 0.5f;
			float rSq = r * r;
			Color32 clear = new Color32(255, 255, 255, 0);
			Color32 white = new Color32(255, 255, 255, 255);
			Color32[] pixels = new Color32[size * size];

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = x - r + 0.5f;
					float dy = y - r + 0.5f;
					pixels[y * size + x] = (dx * dx + dy * dy <= rSq) ? white : clear;
				}
			}

			tex.SetPixels32(pixels);
			tex.Apply();
			return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
		}

		private void BuildActionButton(Transform canvasTransform)
		{
			Sprite circleSpr = RuntimeUiFactory.CozyCircleSprite;
			Sprite pillSpr = RuntimeUiFactory.CozyPillSprite;

			Image pill = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"InteractPromptPill",
				CreamLight,
				raycastTarget: false);
			pill.sprite = pillSpr;
			pill.type = Image.Type.Sliced;
			RuntimeUiFactory.SetRect(
				pill.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(0.5f, 0f),
				new Vector2(-148f, 242f),
				new Vector2(250f, 52f));

			_promptPillText = RuntimeUiFactory.CreateText(
				pill.transform,
				"PromptText",
				string.Empty,
				19,
				WoodText,
				TextAnchor.MiddleCenter);
			_promptPillText.resizeTextForBestFit = true;
			_promptPillText.resizeTextMinSize = 14;
			_promptPillText.resizeTextMaxSize = 20;
			RuntimeUiFactory.Stretch(_promptPillText.rectTransform, 16f);
			_promptPillRoot = pill.gameObject;
			_promptPillRoot.SetActive(false);

			Image ring = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"TownActionButton",
				WoodDark,
				raycastTarget: true);
			ring.sprite = circleSpr;
			RuntimeUiFactory.SetRect(
				ring.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(-56f, 44f),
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
			_actionIconImage.sprite = RuntimeUiFactory.CozyHandIcon;
			_actionIconImage.preserveAspect = true;
			RuntimeUiFactory.SetRect(
				_actionIconImage.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(88f, 88f));
		}

		private void BuildTopInfoHud(Transform canvasTransform)
		{
			Image panel = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"TownTopHud",
				new Color(0.09f, 0.11f, 0.15f, 0.86f),
				raycastTarget: false);
			RuntimeUiFactory.SetRect(
				panel.rectTransform,
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(0f, 1f),
				new Vector2(24f, -24f),
				new Vector2(760f, 72f));

			_topInfoText = RuntimeUiFactory.CreateText(
				panel.transform,
				"TownInfoText",
				"Rp0  |  ...",
				20,
				Color.white,
				TextAnchor.MiddleLeft);
			RuntimeUiFactory.Stretch(_topInfoText.rectTransform, 16f);
			_topInfoText.fontStyle = FontStyle.Bold;
		}

		private void BuildVitalsAndHotbar(Transform canvasTransform)
		{
			PlayerVitals vitals = _interactor.GetComponent<PlayerVitals>();
			if (vitals == null)
			{
				vitals = _interactor.gameObject.AddComponent<PlayerVitals>();
			}

			float vitalsPanelY = -120f;
			if (FindAnyObjectByType<PlayerVitalsUI>() == null)
			{
				PlayerVitalsUI.Create(canvasTransform, vitals, vitalsPanelY);
			}

			if (FindAnyObjectByType<PlayerHotbarUI>() == null)
			{
				PlayerHotbarUI.Create(canvasTransform, _interactor, vitals);
			}

			if (FindAnyObjectByType<CarryItemFloatingLabel>() == null)
			{
				CarryItemFloatingLabel.Create(_interactor);
			}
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
				Sprite next = RuntimeUiFactory.CozyHandIcon;
				if (hasAction && _interactor != null)
				{
					IInteractable target = _interactor.CurrentTarget;
					if (target is CashierCounterStation || target is ShopCounterStation)
					{
						next = RuntimeUiFactory.CozyCoinIcon;
					}
					else if (target is SceneTransitionStation)
					{
						next = RuntimeUiFactory.CozyDoorIcon;
					}
				}
				_actionIconImage.sprite = next;
				_actionIconImage.color = next == RuntimeUiFactory.CozyCoinIcon ? Color.white : CreamLight;
			}
		}

		private void RefreshTopInfo()
		{
			if (_topInfoText == null)
			{
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			if (session == null)
			{
				_topInfoText.text = "Mode Kota";
				return;
			}

			int dayNum = session.DayNumber;
			int totalMin;
			if (_dayManager != null)
			{
				totalMin = _dayManager.CurrentClockMinutes;
			}
			else
			{
				totalMin = Mathf.FloorToInt(session.CurrentData.currentTimeMinutes);
			}
			int hour = totalMin / 60;
			int min = totalMin % 60;
			var date = BusinessCalendar.GetDate(dayNum);
			string dateStr = $"{date.ShortDayName}, {date.DayOfMonth} {date.ShortMonthName} {date.Year}";

			_topInfoText.text =
				$"Rp{session.Money:N0}   |   {dateStr}   |   {hour:00}:{min:00}   |   Tas {session.TotalShoppingBagItems}/{session.ShoppingBagCapacity}";
		}
	}
}