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
		private Text _actionButtonText;
		private Text _topInfoText;
		private float _clockTickAccum;

		private static readonly Color ActiveBtnColor = new Color(0.18f, 0.72f, 0.36f, 0.95f);
		private static readonly Color IdleBtnColor = new Color(0.22f, 0.25f, 0.30f, 0.65f);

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
			if (GameSessionManager.Instance == null)
			{
				return;
			}

			// Jika tidak ada GameDayManager (scene Town/Toko), tick waktu sederhana agar jam berjalan
			if (_dayManager == null)
			{
				float realSecondsPerGameMinute = 0.125f;
				_clockTickAccum += Time.deltaTime;
				float minutesToAdd = _clockTickAccum / Mathf.Max(0.01f, realSecondsPerGameMinute);
				if (minutesToAdd >= 1f)
				{
					int whole = Mathf.FloorToInt(minutesToAdd);
					_clockTickAccum -= whole * Mathf.Max(0.01f, realSecondsPerGameMinute);
					var data = GameSessionManager.Instance.CurrentData;
					data.currentTimeMinutes = Mathf.Min(data.currentTimeMinutes + whole, 24f * 60f);
					RefreshTopInfo();
				}
			}
			else
			{
				// Ada GameDayManager: refresh berkala supaya menit ikut update
				_clockTickAccum += Time.deltaTime;
				if (_clockTickAccum >= 0.25f)
				{
					_clockTickAccum = 0f;
					RefreshTopInfo();
				}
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
			Image btnBg = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"TownActionButton",
				IdleBtnColor,
				raycastTarget: true);
			RuntimeUiFactory.SetRect(
				btnBg.rectTransform,
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(1f, 0f),
				new Vector2(-42f, 48f),
				new Vector2(190f, 110f));

			_actionButtonImage = btnBg;
			_actionButton = btnBg.gameObject.AddComponent<Button>();
			_actionButton.targetGraphic = btnBg;
			_actionButton.onClick.AddListener(HandleActionClicked);

			_actionButtonText = RuntimeUiFactory.CreateText(
				btnBg.transform,
				"ActionLabel",
				"AKSI",
				22,
				Color.white,
				TextAnchor.MiddleCenter);
			RuntimeUiFactory.Stretch(_actionButtonText.rectTransform, 10f);
			_actionButtonText.fontStyle = FontStyle.Bold;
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
			if (_actionButton == null || _actionButtonText == null || _actionButtonImage == null)
			{
				return;
			}

			string prompt = _interactor != null ? _interactor.CurrentPrompt : string.Empty;
			bool hasAction = !string.IsNullOrEmpty(prompt);

			_actionButton.interactable = hasAction;
			_actionButtonImage.color = hasAction ? ActiveBtnColor : IdleBtnColor;
			_actionButtonText.text = hasAction ? prompt : "DEKATI\nOBJEK";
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