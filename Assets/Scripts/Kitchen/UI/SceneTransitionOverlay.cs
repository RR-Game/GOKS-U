using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Singleton overlay transisi scene full-screen (DontDestroyOnLoad) bertema Cozy Pastel-Wood.
	/// Menjalankan animasi Fade Out (0.25s) -> LoadSceneAsync + 2 frame rebind -> Fade In (0.30s)
	/// menggunakan Time.unscaledDeltaTime dan Cubic Ease-In-Out tanpa plugin eksternal.
	/// </summary>
	public class SceneTransitionOverlay : MonoBehaviour
	{
		private const float FadeOutDuration = 0.25f;
		private const float FadeInDuration = 0.30f;

		public static SceneTransitionOverlay Instance { get; private set; }

		private static readonly Color BackdropWarmDark = new Color32(43, 27, 18, 255); // #2B1B12
		private static readonly Color WoodBorder = new Color32(107, 66, 38, 255);
		private static readonly Color CreamPill = new Color32(255, 250, 240, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);
		private static readonly Color GoldAccent = new Color32(236, 174, 56, 255);

		private CanvasGroup _canvasGroup;
		private RectTransform _pillTransform;
		private UnityEngine.UI.Text _labelText;
		private UnityEngine.UI.Image _pillBgImage;
		private UnityEngine.UI.Image _accentDotImage;
		private bool _isBuilt;
		private Coroutine _activeRoutine;

		public bool IsTransitioning => _activeRoutine != null;

		public static SceneTransitionOverlay GetOrCreate()
		{
			if (Instance != null)
			{
				Instance.EnsureBuilt();
				return Instance;
			}

			SceneTransitionOverlay existing = FindAnyObjectByType<SceneTransitionOverlay>(FindObjectsInactive.Include);
			if (existing != null)
			{
				Instance = existing;
				existing.EnsureBuilt();
				return existing;
			}

			GameObject go = new GameObject("SceneTransitionOverlay");
			SceneTransitionOverlay created = go.AddComponent<SceneTransitionOverlay>();
			created.EnsureBuilt();
			return created;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			DontDestroyOnLoad(gameObject);
			EnsureBuilt();
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				Instance = null;
			}
		}

		public void TransitionTo(
			string targetSceneName,
			string customDisplayLabel = null,
			Action beforeSceneLoad = null,
			Action afterFadeIn = null)
		{
			EnsureBuilt();
			if (_activeRoutine != null)
			{
				return;
			}

			string label = !string.IsNullOrWhiteSpace(customDisplayLabel)
				? customDisplayLabel
				: ResolveLocationDisplayName(targetSceneName);

			_activeRoutine = StartCoroutine(TransitionRoutine(targetSceneName, label, beforeSceneLoad, afterFadeIn));
		}

		/// <summary>Menjalankan fade gelap hangat tanpa pindah scene (mis. tidur di kasur kosan).</summary>
		public void PlayFadeSequence(
			string displayLabel,
			Action duringBlack,
			Action afterFadeIn = null,
			float holdBlackSeconds = 0.35f)
		{
			EnsureBuilt();
			if (_activeRoutine != null)
			{
				return;
			}

			string label = string.IsNullOrWhiteSpace(displayLabel) ? "Istirahat..." : displayLabel;
			_activeRoutine = StartCoroutine(FadeOnlyRoutine(label, duringBlack, afterFadeIn, holdBlackSeconds));
		}

		private IEnumerator FadeOnlyRoutine(
			string label,
			Action duringBlack,
			Action afterFadeIn,
			float holdBlackSeconds)
		{
			if (_labelText != null)
			{
				_labelText.text = label;
			}

			gameObject.SetActive(true);
			_canvasGroup.blocksRaycasts = true;
			_canvasGroup.interactable = true;

			float timer = 0f;
			const float outDur = 0.30f;
			while (timer < outDur)
			{
				timer += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(timer / outDur);
				float eased = CubicEaseInOut(t);
				_canvasGroup.alpha = eased;
				if (_pillTransform != null)
				{
					float scale = t < 0.72f
						? Mathf.Lerp(0.90f, 1.04f, CubicEaseInOut(t / 0.72f))
						: Mathf.Lerp(1.04f, 1.00f, (t - 0.72f) / 0.28f);
					_pillTransform.localScale = Vector3.one * scale;
				}
				yield return null;
			}

			_canvasGroup.alpha = 1f;
			if (_pillTransform != null) _pillTransform.localScale = Vector3.one;

			duringBlack?.Invoke();

			float hold = Mathf.Max(0.1f, holdBlackSeconds);
			float holdTimer = 0f;
			while (holdTimer < hold)
			{
				holdTimer += Time.unscaledDeltaTime;
				yield return null;
			}

			timer = 0f;
			const float inDur = 0.35f;
			while (timer < inDur)
			{
				timer += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(timer / inDur);
				float eased = CubicEaseInOut(t);
				_canvasGroup.alpha = 1f - eased;
				if (_pillTransform != null)
				{
					_pillTransform.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.94f, eased);
				}
				yield return null;
			}

			_canvasGroup.alpha = 0f;
			_canvasGroup.blocksRaycasts = false;
			_canvasGroup.interactable = false;
			if (_pillTransform != null) _pillTransform.localScale = Vector3.one;

			_activeRoutine = null;
			afterFadeIn?.Invoke();
		}

		private IEnumerator TransitionRoutine(
			string targetSceneName,
			string label,
			Action beforeSceneLoad,
			Action afterFadeIn)
		{
			if (_labelText != null)
			{
				_labelText.text = label;
			}

			gameObject.SetActive(true);
			_canvasGroup.blocksRaycasts = true;
			_canvasGroup.interactable = true;

			// 1. Fade Out (0.25s) + animasi pill overshoot ringan
			float timer = 0f;
			while (timer < FadeOutDuration)
			{
				timer += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(timer / FadeOutDuration);
				float eased = CubicEaseInOut(t);
				_canvasGroup.alpha = eased;

				if (_pillTransform != null)
				{
					// Overshoot ringan 0.90 -> 1.04 -> 1.00
					float scale = t < 0.72f
						? Mathf.Lerp(0.90f, 1.04f, CubicEaseInOut(t / 0.72f))
						: Mathf.Lerp(1.04f, 1.00f, (t - 0.72f) / 0.28f);
					_pillTransform.localScale = Vector3.one * scale;
				}
				yield return null;
			}

			_canvasGroup.alpha = 1f;
			if (_pillTransform != null) _pillTransform.localScale = Vector3.one;

			// 2. Capture & Save tepat saat layar tertutup penuh
			beforeSceneLoad?.Invoke();

			// 3. LoadSceneAsync dan tunggu 2 frame agar teleport & rebind kamera/HUD selesai
			AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName);
			if (loadOp != null)
			{
				while (!loadOp.isDone)
				{
					yield return null;
				}
			}

			yield return null;
			yield return null;

			// 4. Fade In (0.30s)
			timer = 0f;
			while (timer < FadeInDuration)
			{
				timer += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(timer / FadeInDuration);
				float eased = CubicEaseInOut(t);
				_canvasGroup.alpha = 1f - eased;

				if (_pillTransform != null)
				{
					_pillTransform.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.94f, eased);
				}
				yield return null;
			}

			_canvasGroup.alpha = 0f;
			_canvasGroup.blocksRaycasts = false;
			_canvasGroup.interactable = false;
			if (_pillTransform != null) _pillTransform.localScale = Vector3.one;

			_activeRoutine = null;
			afterFadeIn?.Invoke();
		}

		public static string ResolveLocationDisplayName(string sceneName)
		{
			if (string.IsNullOrWhiteSpace(sceneName))
			{
				return "Memuat Lokasi...";
			}

			if (string.Equals(sceneName, "TownStreetScene", StringComparison.OrdinalIgnoreCase))
				return "Menuju Kota...";
			if (string.Equals(sceneName, "Kios", StringComparison.OrdinalIgnoreCase))
				return "Masuk Kios...";
			if (sceneName.IndexOf("Kosan", StringComparison.OrdinalIgnoreCase) >= 0)
				return "Masuk Kosan...";
			if (string.Equals(sceneName, "WarungKelontongScene", StringComparison.OrdinalIgnoreCase))
				return "Masuk Warung Kelontong...";
			if (string.Equals(sceneName, "Sayur24JamScene", StringComparison.OrdinalIgnoreCase))
				return "Masuk Toko Sayur 24 Jam...";
			if (string.Equals(sceneName, "MinimarketScene", StringComparison.OrdinalIgnoreCase))
				return "Masuk Minimarket...";
			if (string.Equals(sceneName, "KopdesScene", StringComparison.OrdinalIgnoreCase))
				return "Masuk Kopdes Merah Putih...";

			return $"Menuju {sceneName}...";
		}

		private void EnsureBuilt()
		{
			if (_isBuilt && _canvasGroup != null)
			{
				return;
			}

			Canvas canvas = GetComponent<Canvas>();
			if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 9999;

			CanvasScaler scaler = GetComponent<CanvasScaler>();
			if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			scaler.matchWidthOrHeight = 0.5f;

			if (GetComponent<GraphicRaycaster>() == null)
			{
				gameObject.AddComponent<GraphicRaycaster>();
			}

			_canvasGroup = GetComponent<CanvasGroup>();
			if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
			_canvasGroup.alpha = 0f;
			_canvasGroup.blocksRaycasts = false;
			_canvasGroup.interactable = false;

			Sprite pillSprite = ResolvePillSprite();
			Sprite circleSprite = ResolveCircleSprite();

			// Fullscreen backdrop (#2B1B12)
			GameObject bgGo = new GameObject("TransitionBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			bgGo.transform.SetParent(transform, false);
			RectTransform bgRt = bgGo.GetComponent<RectTransform>();
			bgRt.anchorMin = Vector2.zero;
			bgRt.anchorMax = Vector2.one;
			bgRt.offsetMin = Vector2.zero;
			bgRt.offsetMax = Vector2.zero;
			UnityEngine.UI.Image bgImg = bgGo.GetComponent<UnityEngine.UI.Image>();
			bgImg.color = BackdropWarmDark;
			bgImg.raycastTarget = true;

			// Center Cozy Pill Frame
			GameObject frameGo = new GameObject("CenterPillFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			frameGo.transform.SetParent(bgGo.transform, false);
			_pillTransform = frameGo.GetComponent<RectTransform>();
			_pillTransform.anchorMin = new Vector2(0.5f, 0.5f);
			_pillTransform.anchorMax = new Vector2(0.5f, 0.5f);
			_pillTransform.pivot = new Vector2(0.5f, 0.5f);
			_pillTransform.anchoredPosition = Vector2.zero;
			_pillTransform.sizeDelta = new Vector2(580f, 88f);

			UnityEngine.UI.Image frameImg = frameGo.GetComponent<UnityEngine.UI.Image>();
			frameImg.sprite = pillSprite;
			frameImg.type = pillSprite != null && pillSprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
			frameImg.color = WoodBorder;
			frameImg.raycastTarget = false;

			// Inner Cream Pill
			GameObject innerGo = new GameObject("CenterPillBody", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			innerGo.transform.SetParent(frameGo.transform, false);
			RectTransform innerRt = innerGo.GetComponent<RectTransform>();
			innerRt.anchorMin = Vector2.zero;
			innerRt.anchorMax = Vector2.one;
			innerRt.offsetMin = new Vector2(5f, 5f);
			innerRt.offsetMax = new Vector2(-5f, -5f);

			_pillBgImage = innerGo.GetComponent<UnityEngine.UI.Image>();
			_pillBgImage.sprite = pillSprite;
			_pillBgImage.type = frameImg.type;
			_pillBgImage.color = CreamPill;
			_pillBgImage.raycastTarget = false;

			// Accent dot/badge on left
			GameObject dotGo = new GameObject("AccentDot", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			dotGo.transform.SetParent(innerGo.transform, false);
			RectTransform dotRt = dotGo.GetComponent<RectTransform>();
			dotRt.anchorMin = new Vector2(0f, 0.5f);
			dotRt.anchorMax = new Vector2(0f, 0.5f);
			dotRt.pivot = new Vector2(0f, 0.5f);
			dotRt.anchoredPosition = new Vector2(24f, 0f);
			dotRt.sizeDelta = new Vector2(20f, 20f);
			_accentDotImage = dotGo.GetComponent<UnityEngine.UI.Image>();
			_accentDotImage.sprite = circleSprite;
			_accentDotImage.color = GoldAccent;
			_accentDotImage.raycastTarget = false;

			// Destination Text
			GameObject txtGo = new GameObject("LocationLabel", typeof(RectTransform), typeof(UnityEngine.UI.Text));
			txtGo.transform.SetParent(innerGo.transform, false);
			RectTransform txtRt = txtGo.GetComponent<RectTransform>();
			txtRt.anchorMin = Vector2.zero;
			txtRt.anchorMax = Vector2.one;
			txtRt.offsetMin = new Vector2(58f, 8f);
			txtRt.offsetMax = new Vector2(-24f, -8f);

			_labelText = txtGo.GetComponent<UnityEngine.UI.Text>();
			_labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			_labelText.text = "Menuju Lokasi...";
			_labelText.fontSize = 28;
			_labelText.fontStyle = FontStyle.Bold;
			_labelText.color = WoodText;
			_labelText.alignment = TextAnchor.MiddleCenter;
			_labelText.resizeTextForBestFit = true;
			_labelText.resizeTextMinSize = 18;
			_labelText.resizeTextMaxSize = 28;
			_labelText.raycastTarget = false;

			_isBuilt = true;
		}

		private static Sprite ResolvePillSprite()
		{
			Sprite[] loaded = Resources.FindObjectsOfTypeAll<Sprite>();
			for (int i = 0; i < loaded.Length; i++)
			{
				if (loaded[i] != null && loaded[i].name == "Cozy_PillBar") return loaded[i];
			}
#if UNITY_EDITOR
			Sprite ed = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			if (ed != null) return ed;
#endif
			return RuntimeUiFactory.CozyPillSprite;
		}

		private static Sprite ResolveCircleSprite()
		{
			Sprite[] loaded = Resources.FindObjectsOfTypeAll<Sprite>();
			for (int i = 0; i < loaded.Length; i++)
			{
				if (loaded[i] != null && loaded[i].name == "Cozy_Circle") return loaded[i];
			}
#if UNITY_EDITOR
			Sprite ed = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_Circle.png");
			if (ed != null) return ed;
#endif
			return RuntimeUiFactory.CozyCircleSprite;
		}

		private static float CubicEaseInOut(float t)
		{
			t = Mathf.Clamp01(t);
			return t < 0.5f
				? 4f * t * t * t
				: 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
		}
	}
}
