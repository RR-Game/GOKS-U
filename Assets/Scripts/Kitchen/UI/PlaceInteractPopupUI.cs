using System;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Cozy modal popup shown when interacting with doors/entrances
	/// (closed hours notice or open confirmation).
	/// </summary>
	public class PlaceInteractPopupUI : MonoBehaviour
	{
		private const float PopInDuration = 0.15f;

		[Header("Cozy Sprites (Sliced)")]
		[SerializeField] private Sprite cardSprite;
		[SerializeField] private Sprite pillSprite;
		[SerializeField] private Sprite buttonSprite;
		[SerializeField] private Font uiFont;

		[Header("UI References")]
		[SerializeField] private GameObject backdropRoot;
		[SerializeField] private RectTransform cardTransform;
		[SerializeField] private Text titleText;
		[SerializeField] private Image statusBadgeImage;
		[SerializeField] private Text statusBadgeText;
		[SerializeField] private Text bodyText;
		[SerializeField] private Button singleOkButton;
		[SerializeField] private Text singleOkLabel;
		[SerializeField] private GameObject dualButtonRow;
		[SerializeField] private Button cancelButton;
		[SerializeField] private Button enterButton;
		[SerializeField] private Text cancelLabel;
		[SerializeField] private Text enterLabel;

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color CreamWarm = new Color32(255, 250, 240, 255);
		private static readonly Color TanSecondary = new Color32(235, 220, 195, 255);
		private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);
		private static readonly Color CoralRed = new Color32(216, 90, 84, 255);

		private Action _onConfirmEnter;
		private float _popTimer = -1f;

		public static PlaceInteractPopupUI GetOrCreate()
		{
			PlaceInteractPopupUI existing = FindAnyObjectByType<PlaceInteractPopupUI>(FindObjectsInactive.Include);
			if (existing != null)
			{
				existing.EnsureBuilt();
				return existing;
			}

			Canvas targetCanvas = ResolveTargetCanvas();
			if (targetCanvas == null)
			{
				GameObject canvasGo = new GameObject("PlaceInteractCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
				targetCanvas = canvasGo.GetComponent<Canvas>();
				targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
				targetCanvas.sortingOrder = 120;
				CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(1920f, 1080f);
				scaler.matchWidthOrHeight = 0.5f;
			}

			GameObject prefab = Resources.Load<GameObject>("UI/PlaceInteractPopup");
			if (prefab != null)
			{
				GameObject inst = Instantiate(prefab, targetCanvas.transform, false);
				inst.name = "PlaceInteractPopupUI";
				PlaceInteractPopupUI ui = inst.GetComponent<PlaceInteractPopupUI>();
				if (ui != null)
				{
					ui.EnsureBuilt();
					return ui;
				}
			}

			GameObject root = new GameObject("PlaceInteractPopupUI", typeof(RectTransform));
			root.transform.SetParent(targetCanvas.transform, false);
			RectTransform rt = root.GetComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;

			PlaceInteractPopupUI created = root.AddComponent<PlaceInteractPopupUI>();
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

		private void Awake()
		{
			EnsureBuilt();
			HideImmediate();
		}

		private void Update()
		{
			if (_popTimer < 0f || cardTransform == null)
			{
				return;
			}

			_popTimer += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(_popTimer / PopInDuration);
			float eased = 1f - Mathf.Pow(1f - t, 3f);
			float scale = Mathf.Lerp(0.86f, 1f, eased);
			cardTransform.localScale = Vector3.one * scale;

			if (t >= 1f)
			{
				cardTransform.localScale = Vector3.one;
				_popTimer = -1f;
			}
		}

		public void ShowClosed(string placeName, string hoursDetail = "")
		{
			EnsureBuilt();
			_onConfirmEnter = null;

			string safeName = string.IsNullOrWhiteSpace(placeName) ? "Tempat" : placeName;

			if (titleText != null) titleText.text = safeName;
			if (statusBadgeImage != null) statusBadgeImage.color = CoralRed;
			if (statusBadgeText != null)
			{
				statusBadgeText.text = "SEDANG TUTUP";
				statusBadgeText.color = CreamWarm;
			}
			if (bodyText != null)
			{
				if (string.IsNullOrWhiteSpace(hoursDetail))
				{
					bodyText.text = $"{safeName} sedang tutup sekarang.";
				}
				else
				{
					bodyText.text = (hoursDetail.Contains("\n") || hoursDetail.StartsWith(safeName, StringComparison.OrdinalIgnoreCase))
						? hoursDetail
						: $"{safeName} sedang tutup.\n{hoursDetail}";
				}
			}

			if (singleOkButton != null) singleOkButton.gameObject.SetActive(true);
			if (singleOkLabel != null) singleOkLabel.text = "Mengerti";
			if (dualButtonRow != null) dualButtonRow.SetActive(false);

			OpenWithPopIn();
		}

		public void ShowEnterConfirm(string placeName, string hoursText, bool is24Hours, Action onConfirmEnter)
		{
			EnsureBuilt();
			_onConfirmEnter = onConfirmEnter;

			string safeName = string.IsNullOrWhiteSpace(placeName) ? "Tempat" : placeName;
			bool hasShopHours = !string.IsNullOrWhiteSpace(hoursText);

			if (titleText != null) titleText.text = safeName;
			if (statusBadgeImage != null) statusBadgeImage.color = MatchaGreen;
			if (statusBadgeText != null)
			{
				statusBadgeText.text = (is24Hours && hasShopHours) ? "BUKA 24 JAM" : "BUKA";
				statusBadgeText.color = CreamWarm;
			}
			if (bodyText != null)
			{
				bodyText.text = hasShopHours
					? $"Masuk ke {safeName}?\n{hoursText}"
					: $"Masuk ke {safeName}?";
			}

			if (singleOkButton != null) singleOkButton.gameObject.SetActive(false);
			if (dualButtonRow != null) dualButtonRow.SetActive(true);
			if (cancelLabel != null) cancelLabel.text = "Batal";
			if (enterLabel != null) enterLabel.text = "Masuk";

			OpenWithPopIn();
		}

		public void ShowConfirm(string title, string message, string badgeText, string confirmLabel, string cancelText, Action onConfirm)
		{
			EnsureBuilt();
			_onConfirmEnter = onConfirm;

			if (titleText != null) titleText.text = string.IsNullOrWhiteSpace(title) ? "Konfirmasi" : title;
			if (statusBadgeImage != null) statusBadgeImage.color = MatchaGreen;
			if (statusBadgeText != null)
			{
				statusBadgeText.text = string.IsNullOrWhiteSpace(badgeText) ? "ISTIRAHAT" : badgeText;
				statusBadgeText.color = CreamWarm;
			}
			if (bodyText != null) bodyText.text = message ?? string.Empty;

			if (singleOkButton != null) singleOkButton.gameObject.SetActive(false);
			if (dualButtonRow != null) dualButtonRow.SetActive(true);
			if (cancelLabel != null) cancelLabel.text = string.IsNullOrWhiteSpace(cancelText) ? "Batal" : cancelText;
			if (enterLabel != null) enterLabel.text = string.IsNullOrWhiteSpace(confirmLabel) ? "Ya" : confirmLabel;

			OpenWithPopIn();
		}

		public void Close()
		{
			_onConfirmEnter = null;
			_popTimer = -1f;
			if (backdropRoot != null)
			{
				backdropRoot.SetActive(false);
			}
		}

		private void HideImmediate()
		{
			if (backdropRoot != null)
			{
				backdropRoot.SetActive(false);
			}
		}

		private void OpenWithPopIn()
		{
			EnsureSortingAboveFloatingLabels();
			transform.SetAsLastSibling();
			if (backdropRoot != null)
			{
				backdropRoot.SetActive(true);
			}

			if (cardTransform != null)
			{
				cardTransform.localScale = Vector3.one * 0.86f;
				_popTimer = 0f;
			}
		}

		private void EnsureSortingAboveFloatingLabels()
		{
			Canvas rootCanvas = GetComponent<Canvas>();
			if (rootCanvas != null)
			{
				rootCanvas.overrideSorting = true;
				rootCanvas.sortingOrder = Mathf.Max(rootCanvas.sortingOrder, 220);
				if (GetComponent<GraphicRaycaster>() == null)
				{
					gameObject.AddComponent<GraphicRaycaster>();
				}
				return;
			}

			Canvas parentCanvas = GetComponentInParent<Canvas>();
			if (parentCanvas != null && parentCanvas.sortingOrder < 220)
			{
				Canvas nested = gameObject.AddComponent<Canvas>();
				nested.overrideSorting = true;
				nested.sortingOrder = 220;
				if (GetComponent<GraphicRaycaster>() == null)
				{
					gameObject.AddComponent<GraphicRaycaster>();
				}
			}
		}

		private void HandleOkClicked()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			Close();
		}

		private void HandleCancelClicked()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			Close();
		}

		private void HandleEnterClicked()
		{
			Action callback = _onConfirmEnter;
			Close();
			callback?.Invoke();
		}

		public void EnsureBuilt()
		{
			ResolveCozyAssets();

			if (backdropRoot != null && cardTransform != null)
			{
				BindButtons();
				return;
			}

			RectTransform selfRt = GetComponent<RectTransform>();
			if (selfRt == null) selfRt = gameObject.AddComponent<RectTransform>();
			selfRt.anchorMin = Vector2.zero;
			selfRt.anchorMax = Vector2.one;
			selfRt.offsetMin = Vector2.zero;
			selfRt.offsetMax = Vector2.zero;

			// Backdrop dimmer
			Image backdrop = CreateImage(transform, "Backdrop", null, new Color(0.12f, 0.08f, 0.05f, 0.58f), true);
			Stretch(backdrop.rectTransform);
			backdropRoot = backdrop.gameObject;

			// Card Border (WoodDark)
			Image border = CreateImage(backdrop.transform, "CardFrame", cardSprite, WoodDark, true);
			border.type = cardSprite != null && cardSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
			SetRect(border.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 420f));
			cardTransform = border.rectTransform;

			// Card Fill (CreamWarm)
			Image cardFill = CreateImage(border.transform, "CardBody", cardSprite, CreamWarm, false);
			cardFill.type = border.type;
			Stretch(cardFill.rectTransform, 6f);

			// Header Bar (WoodDark)
			Image headerBar = CreateImage(cardFill.transform, "HeaderBar", cardSprite, WoodDark, false);
			headerBar.type = border.type;
			SetRect(headerBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 76f));

			titleText = CreateText(headerBar.transform, "TitleText", "Nama Tempat", 28, CreamWarm, FontStyle.Bold, TextAnchor.MiddleLeft);
			SetRect(titleText.rectTransform, new Vector2(0f, 0f), new Vector2(0.65f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
			titleText.rectTransform.offsetMin = new Vector2(24f, 6f);
			titleText.rectTransform.offsetMax = new Vector2(-10f, -6f);

			// Status Badge Pill
			statusBadgeImage = CreateImage(headerBar.transform, "StatusBadge", pillSprite, MatchaGreen, false);
			statusBadgeImage.type = pillSprite != null && pillSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
			SetRect(statusBadgeImage.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(188f, 42f));

			statusBadgeText = CreateText(statusBadgeImage.transform, "StatusText", "BUKA", 18, CreamWarm, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(statusBadgeText.rectTransform, 8f);

			// Body Message
			bodyText = CreateText(cardFill.transform, "BodyText", string.Empty, 25, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
			SetRect(bodyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
			bodyText.rectTransform.offsetMin = new Vector2(32f, 112f);
			bodyText.rectTransform.offsetMax = new Vector2(-32f, -92f);
			bodyText.lineSpacing = 1.25f;
			bodyText.resizeTextForBestFit = true;
			bodyText.resizeTextMinSize = 18;
			bodyText.resizeTextMaxSize = 25;

			// Single OK Button (Closed mode)
			singleOkButton = CreateCozyButton(cardFill.transform, "OkButton", "Mengerti", MatchaGreen, CreamWarm, out singleOkLabel);
			RectTransform okRt = singleOkButton.GetComponent<RectTransform>();
			SetRect(okRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(260f, 68f));

			// Dual Button Row (Enter confirm mode)
			GameObject rowGo = new GameObject("DualButtonRow", typeof(RectTransform));
			rowGo.transform.SetParent(cardFill.transform, false);
			RectTransform rowRt = rowGo.GetComponent<RectTransform>();
			SetRect(rowRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(-56f, 68f));
			dualButtonRow = rowGo;

			HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
			hlg.spacing = 24f;
			hlg.childControlWidth = true;
			hlg.childControlHeight = true;
			hlg.childForceExpandWidth = true;
			hlg.childForceExpandHeight = true;

			cancelButton = CreateCozyButton(rowGo.transform, "CancelButton", "Batal", TanSecondary, WoodText, out cancelLabel);
			enterButton = CreateCozyButton(rowGo.transform, "EnterButton", "Masuk", MatchaGreen, CreamWarm, out enterLabel);

			BindButtons();
		}

		private void BindButtons()
		{
			if (singleOkButton != null)
			{
				singleOkButton.onClick.RemoveListener(HandleOkClicked);
				singleOkButton.onClick.AddListener(HandleOkClicked);
			}
			if (cancelButton != null)
			{
				cancelButton.onClick.RemoveListener(HandleCancelClicked);
				cancelButton.onClick.AddListener(HandleCancelClicked);
			}
			if (enterButton != null)
			{
				enterButton.onClick.RemoveListener(HandleEnterClicked);
				enterButton.onClick.AddListener(HandleEnterClicked);
			}
		}

		private void ResolveCozyAssets()
		{
			if (uiFont == null)
			{
				uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}

#if UNITY_EDITOR
			if (cardSprite == null)
			{
				cardSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_CardPanel.png");
			}
			if (pillSprite == null)
			{
				pillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			}
			if (buttonSprite == null)
			{
				buttonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Button.png");
			}
#endif
			if (cardSprite == null) cardSprite = RuntimeUiFactory.CozyBubbleSprite;
			if (pillSprite == null) pillSprite = RuntimeUiFactory.CozyPillSprite;
			if (buttonSprite == null) buttonSprite = RuntimeUiFactory.CozyBubbleSprite;
		}

		private Button CreateCozyButton(Transform parent, string goName, string label, Color bgColor, Color textColor, out Text labelOut)
		{
			Image img = CreateImage(parent, goName, buttonSprite, bgColor, true);
			img.type = buttonSprite != null && buttonSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;

			Button btn = img.gameObject.AddComponent<Button>();
			btn.targetGraphic = img;
			ColorBlock cb = btn.colors;
			cb.normalColor = Color.white;
			cb.highlightedColor = new Color(1f, 0.98f, 0.95f, 1f);
			cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
			btn.colors = cb;

			labelOut = CreateText(img.transform, "Label", label, 24, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
			Stretch(labelOut.rectTransform, 8f);
			return btn;
		}

		private Image CreateImage(Transform parent, string goName, Sprite sprite, Color color, bool raycastTarget)
		{
			GameObject go = new GameObject(goName, typeof(RectTransform), typeof(Image));
			go.transform.SetParent(parent, false);
			Image img = go.GetComponent<Image>();
			img.sprite = sprite;
			img.color = color;
			img.raycastTarget = raycastTarget;
			return img;
		}

		private Text CreateText(Transform parent, string goName, string content, int fontSize, Color color, FontStyle style, TextAnchor align)
		{
			GameObject go = new GameObject(goName, typeof(RectTransform), typeof(Text));
			go.transform.SetParent(parent, false);
			Text txt = go.GetComponent<Text>();
			txt.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			txt.text = content;
			txt.fontSize = fontSize;
			txt.color = color;
			txt.fontStyle = style;
			txt.alignment = align;
			txt.raycastTarget = false;
			return txt;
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
