using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// ScreenSpaceOverlay floating label (sortingOrder = 140, raycastTarget = false)
	/// that tracks either the player's carried item or a PrepStation via WorldToScreenPoint
	/// so it never clips behind walls or kitchen furniture.
	/// </summary>
	public class CarryItemFloatingLabel : MonoBehaviour
	{
		private const int OverlaySortingOrder = 140;

		[SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.15f, 0f);

		private static Canvas _sharedOverlayCanvas;
		private static RectTransform _sharedOverlayRect;

		private PlayerCarryInteractor _interactor;
		private PrepStation _prepStation;
		private Transform _followTarget;
		private RectTransform _rectTransform;
		private GameObject _visualRoot;
		private Text _label;
		private Camera _camera;
		private float _refreshTimer;
		private float _cameraRetryTimer;
		private string _lastDisplayedText = string.Empty;

		public static CarryItemFloatingLabel Create(PlayerCarryInteractor interactor)
		{
			return CreateInternal(
				"CarryItemFloatingLabel",
				interactor != null ? interactor.transform : null,
				interactor,
				null,
				new Vector3(0f, 2.5f, 0f),
				new Vector2(210f, 60f));
		}

		public static CarryItemFloatingLabel CreateForPrepStation(PrepStation station)
		{
			return CreateInternal(
				"PrepStationFloatingLabel",
				station != null ? station.transform : null,
				null,
				station,
				new Vector3(0f, 2.0f, 0f),
				new Vector2(240f, 66f));
		}

		private static void EnsureSharedOverlayCanvas()
		{
			if (_sharedOverlayCanvas != null && _sharedOverlayRect != null)
			{
				return;
			}

			GameObject canvasGo = new GameObject(
				"CarryFloatingLabelOverlayCanvas",
				typeof(RectTransform),
				typeof(Canvas),
				typeof(CanvasScaler));

			Canvas canvas = canvasGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = OverlaySortingOrder;
			canvas.pixelPerfect = false;

			CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			scaler.matchWidthOrHeight = 0.5f;

			_sharedOverlayCanvas = canvas;
			_sharedOverlayRect = canvasGo.GetComponent<RectTransform>();
		}

		private static CarryItemFloatingLabel CreateInternal(
			string objectName,
			Transform target,
			PlayerCarryInteractor interactor,
			PrepStation station,
			Vector3 offset,
			Vector2 size)
		{
			EnsureSharedOverlayCanvas();

			GameObject root = new GameObject(objectName, typeof(RectTransform));
			root.transform.SetParent(_sharedOverlayCanvas.transform, false);

			RectTransform rect = root.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0.5f, 0.5f);
			rect.anchorMax = new Vector2(0.5f, 0.5f);
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = size;

			CanvasGroup cg = root.AddComponent<CanvasGroup>();
			cg.interactable = false;
			cg.blocksRaycasts = false;

			GameObject visualRoot = new GameObject("VisualRoot", typeof(RectTransform));
			visualRoot.transform.SetParent(root.transform, false);
			RectTransform visualRt = visualRoot.GetComponent<RectTransform>();
			RuntimeUiFactory.Stretch(visualRt);

			Image bg = RuntimeUiFactory.CreateImage(
				visualRoot.transform,
				"Background",
				new Color32(44, 27, 16, 224),
				raycastTarget: false);
			if (RuntimeUiFactory.CozyPillSprite != null)
			{
				bg.sprite = RuntimeUiFactory.CozyPillSprite;
				bg.type = bg.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
			}
			RuntimeUiFactory.Stretch(bg.rectTransform);

			Text text = RuntimeUiFactory.CreateText(
				visualRoot.transform,
				"Label",
				string.Empty,
				18,
				new Color32(255, 250, 240, 255),
				TextAnchor.MiddleCenter);
			text.fontStyle = FontStyle.Bold;
			text.resizeTextForBestFit = true;
			text.resizeTextMinSize = 12;
			text.resizeTextMaxSize = 19;
			text.raycastTarget = false;
			RuntimeUiFactory.Stretch(text.rectTransform, 8f);

			Outline outline = text.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color32(70, 42, 22, 255); // #462a16
			outline.effectDistance = new Vector2(1.5f, -1.5f);

			CarryItemFloatingLabel label = root.AddComponent<CarryItemFloatingLabel>();
			label.worldOffset = offset;
			label.Configure(target, interactor, station, rect, visualRoot, text);
			return label;
		}

		private void Configure(
			Transform followTarget,
			PlayerCarryInteractor interactor,
			PrepStation prepStation,
			RectTransform rectTransform,
			GameObject visualRoot,
			Text label)
		{
			_followTarget = followTarget;
			_interactor = interactor;
			_prepStation = prepStation;
			_rectTransform = rectTransform;
			_visualRoot = visualRoot;
			_label = label;
			_camera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

			if (_interactor != null)
			{
				_interactor.OnInteractionStateChanged -= ForceRefresh;
				_interactor.OnInteractionStateChanged += ForceRefresh;
			}

			ForceRefresh();
		}

		private void OnDestroy()
		{
			if (_interactor != null)
			{
				_interactor.OnInteractionStateChanged -= ForceRefresh;
			}
		}

		/// <summary>Memaksa pembaruan teks seketika saat item ditaruh/diambil.</summary>
		public void ForceRefresh()
		{
			_refreshTimer = 0.2f;
			Refresh();
		}

		private void LateUpdate()
		{
			if (_followTarget == null)
			{
				Destroy(gameObject);
				return;
			}

			if (_visualRoot == null || _rectTransform == null || _sharedOverlayRect == null)
			{
				return;
			}

			bool visible = HasContentToDisplay();
			if (!visible)
			{
				if (_visualRoot.activeSelf)
				{
					_visualRoot.SetActive(false);
				}
				return;
			}

			if (_camera == null || !_camera.isActiveAndEnabled)
			{
				_cameraRetryTimer -= Time.unscaledDeltaTime;
				if (_cameraRetryTimer <= 0f)
				{
					_cameraRetryTimer = 0.5f;
					_camera = Camera.main;
				}
			}

			if (_camera == null)
			{
				if (_visualRoot.activeSelf)
				{
					_visualRoot.SetActive(false);
				}
				return;
			}

			Vector3 worldPos = _followTarget.position + worldOffset;
			Vector3 screenPos = _camera.WorldToScreenPoint(worldPos);
			if (screenPos.z <= 0f)
			{
				if (_visualRoot.activeSelf)
				{
					_visualRoot.SetActive(false);
				}
				return;
			}

			if (!_visualRoot.activeSelf)
			{
				_visualRoot.SetActive(true);
			}

			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
				_sharedOverlayRect,
				new Vector2(screenPos.x, screenPos.y),
				null,
				out Vector2 localPos))
			{
				_rectTransform.anchoredPosition = localPos;
			}

			if (_prepStation != null || KitchenItemInstance.EnableFreshnessDecay)
			{
				_refreshTimer -= Time.deltaTime;
				if (_refreshTimer <= 0f)
				{
					_refreshTimer = 0.2f;
					Refresh();
				}
			}
		}

		private bool HasContentToDisplay()
		{
			if (_interactor != null)
			{
				return _interactor.HeldItem != null;
			}

			if (_prepStation != null)
			{
				return _prepStation.HasAnyItem;
			}

			return false;
		}

		private void Refresh()
		{
			if (_label == null)
			{
				return;
			}

			string nextText = string.Empty;
			if (_interactor != null)
			{
				KitchenItemInstance held = _interactor.HeldItem;
				if (held != null)
				{
					nextText = FormatSingleItem(held);
				}
			}
			else if (_prepStation != null)
			{
				nextText = _prepStation.GetFloatingLabelText();
			}

			if (!string.Equals(_lastDisplayedText, nextText, System.StringComparison.Ordinal))
			{
				_lastDisplayedText = nextText;
				_label.text = nextText;
			}
		}

		public static string FormatSingleItem(KitchenItemInstance item)
		{
			if (item == null)
			{
				return string.Empty;
			}

			string state;
			if (item.State == KitchenItemState.Raw)
			{
				state = KitchenItemInstance.EnableFreshnessDecay
					? $"★{item.EffectiveStar:0.#}  •  {Mathf.RoundToInt(item.Freshness)}%"
					: $"★{item.EffectiveStar:0.#}";
			}
			else if (item.State == KitchenItemState.Cooked)
			{
				string grade = item.QualityData.Score > 0f ? $" • {item.QualityData.Label}" : "";
				state = $"Matang{grade}";
			}
			else
			{
				state = "Gosong";
			}

			return $"{item.DisplayName}\n{state}";
		}
	}
}
