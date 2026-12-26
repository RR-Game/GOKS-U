using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Lightweight pooled floating text rendered on a shared ScreenSpaceOverlay Canvas
	/// (sortingOrder = 150, non-blocking raycasts) so popups never clip behind 3D models,
	/// plus a pooled squash-and-stretch PunchScale helper for kitchen stations.
	/// </summary>
	public class WorldFloatingText : MonoBehaviour
	{
		private const int InitialPoolSize = 10;
		private const float DefaultDuration = 1.1f;
		private const float RiseHeight = 0.95f;
		private const float PopInTime = 0.18f;
		private const int OverlaySortingOrder = 150;

		private class FloatingEntry
		{
			public GameObject Root;
			public RectTransform RectTransform;
			public CanvasGroup CanvasGroup;
			public Text Label;
			public Vector3 WorldPosition;
			public float ArcOffsetX;
			public float SizeScale;
			public float Elapsed;
			public float Duration;
			public bool Active;
		}

		private class PunchEntry
		{
			public Transform Target;
			public Vector3 BaseScale;
			public float Elapsed;
			public float Duration;
			public float Intensity;
		}

		public static WorldFloatingText Instance { get; private set; }

		private readonly List<FloatingEntry> _pool = new List<FloatingEntry>(InitialPoolSize);
		private readonly List<PunchEntry> _punches = new List<PunchEntry>(8);
		private readonly Stack<PunchEntry> _punchPool = new Stack<PunchEntry>(8);
		private Camera _mainCamera;
		private Canvas _overlayCanvas;
		private RectTransform _overlayRect;
		private Font _font;

		public static void Spawn(
			Vector3 worldPosition,
			string message,
			Color color,
			float duration = DefaultDuration,
			float sizeScale = 1f)
		{
			if (string.IsNullOrEmpty(message)) return;
			EnsureInstance().Show(worldPosition, message, color, duration, sizeScale);
		}

		public static void PunchScale(Transform target, float intensity = 0.20f, float duration = 0.15f)
		{
			if (target == null) return;
			EnsureInstance().TriggerPunch(target, intensity, duration);
		}

		private static WorldFloatingText EnsureInstance()
		{
			if (Instance != null) return Instance;

			WorldFloatingText existing = FindAnyObjectByType<WorldFloatingText>();
			if (existing != null)
			{
				Instance = existing;
				return Instance;
			}

			GameObject go = new GameObject("WorldFloatingTextPool");
			Instance = go.AddComponent<WorldFloatingText>();
			return Instance;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			if (transform.parent == null)
			{
				DontDestroyOnLoad(gameObject);
			}

			EnsureOverlayCanvas();
			_mainCamera = Camera.main;
			ResolveFont();

			for (int i = 0; i < InitialPoolSize; i++)
			{
				_pool.Add(CreateEntry());
			}
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				Instance = null;
			}
		}

		private void EnsureOverlayCanvas()
		{
			if (_overlayCanvas != null && _overlayRect != null)
			{
				return;
			}

			Canvas canvas = GetComponent<Canvas>();
			if (canvas == null)
			{
				canvas = gameObject.AddComponent<Canvas>();
			}
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = OverlaySortingOrder;
			canvas.pixelPerfect = false;

			CanvasScaler scaler = GetComponent<CanvasScaler>();
			if (scaler == null)
			{
				scaler = gameObject.AddComponent<CanvasScaler>();
			}
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			scaler.matchWidthOrHeight = 0.5f;

			GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
			if (raycaster != null)
			{
				raycaster.enabled = false;
			}

			_overlayCanvas = canvas;
			_overlayRect = GetComponent<RectTransform>();
		}

		public void Show(
			Vector3 worldPosition,
			string message,
			Color color,
			float duration = DefaultDuration,
			float sizeScale = 1f)
		{
			if (string.IsNullOrEmpty(message)) return;

			EnsureOverlayCanvas();
			FloatingEntry entry = AcquireEntry();
			entry.WorldPosition = worldPosition;
			entry.ArcOffsetX = Random.Range(-0.18f, 0.18f);
			entry.SizeScale = Mathf.Clamp(sizeScale, 0.7f, 1.8f);
			entry.Elapsed = 0f;
			entry.Duration = Mathf.Max(0.35f, duration);
			entry.Active = true;
			entry.Label.text = message;
			entry.Label.color = color;
			entry.CanvasGroup.alpha = 1f;
			entry.RectTransform.localScale = Vector3.zero;

			UpdateEntryScreenPosition(entry, 0f);
		}

		private void TriggerPunch(Transform target, float intensity, float duration)
		{
			for (int i = 0; i < _punches.Count; i++)
			{
				if (_punches[i].Target == target)
				{
					_punches[i].Elapsed = 0f;
					_punches[i].Intensity = Mathf.Max(0.05f, intensity);
					_punches[i].Duration = Mathf.Max(0.06f, duration);
					return;
				}
			}

			PunchEntry entry = _punchPool.Count > 0 ? _punchPool.Pop() : new PunchEntry();
			entry.Target = target;
			entry.BaseScale = target.localScale;
			entry.Elapsed = 0f;
			entry.Duration = Mathf.Max(0.06f, duration);
			entry.Intensity = Mathf.Max(0.05f, intensity);
			_punches.Add(entry);
		}

		private float _cameraRetryTimer;

		private void LateUpdate()
		{
			if (_mainCamera == null || !_mainCamera.isActiveAndEnabled)
			{
				_cameraRetryTimer -= Time.unscaledDeltaTime;
				if (_cameraRetryTimer <= 0f)
				{
					_cameraRetryTimer = 0.5f;
					_mainCamera = Camera.main;
				}
			}

			float dt = Time.deltaTime;

			for (int i = 0; i < _pool.Count; i++)
			{
				FloatingEntry entry = _pool[i];
				if (!entry.Active) continue;

				entry.Elapsed += dt;
				float t = Mathf.Clamp01(entry.Elapsed / entry.Duration);
				if (t >= 1f)
				{
					entry.Active = false;
					if (entry.Root.activeSelf)
					{
						entry.Root.SetActive(false);
					}
					continue;
				}

				// Pop-in overshoot: 0 -> 1.18 -> 1.0 in first 0.18s
				float popMul;
				if (entry.Elapsed < 0.10f)
				{
					float k = Mathf.Clamp01(entry.Elapsed / 0.10f);
					popMul = Mathf.Lerp(0f, 1.18f, 1f - (1f - k) * (1f - k));
				}
				else if (entry.Elapsed < PopInTime)
				{
					float k = Mathf.Clamp01((entry.Elapsed - 0.10f) / (PopInTime - 0.10f));
					popMul = Mathf.Lerp(1.18f, 1.0f, k);
				}
				else
				{
					popMul = 1.0f;
				}

				float scale = entry.SizeScale * popMul;
				entry.RectTransform.localScale = new Vector3(scale, scale, 1f);

				UpdateEntryScreenPosition(entry, t);

				float alpha = t < 0.48f ? 1f : Mathf.Clamp01(1f - (t - 0.48f) / 0.52f);
				entry.CanvasGroup.alpha = alpha;
			}

			UpdatePunches(dt);
		}

		private void UpdateEntryScreenPosition(FloatingEntry entry, float t)
		{
			if (_mainCamera == null || _overlayRect == null)
			{
				if (entry.Root.activeSelf)
				{
					entry.Root.SetActive(false);
				}
				return;
			}

			float easeUp = 1f - Mathf.Pow(1f - t, 2.4f);
			float swayX = Mathf.Sin(t * Mathf.PI) * entry.ArcOffsetX;
			Vector3 worldPos = entry.WorldPosition + Vector3.up * (RiseHeight * easeUp) + _mainCamera.transform.right * swayX;
			Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);

			if (screenPos.z <= 0f)
			{
				if (entry.Root.activeSelf)
				{
					entry.Root.SetActive(false);
				}
				return;
			}

			if (!entry.Root.activeSelf)
			{
				entry.Root.SetActive(true);
			}

			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
				_overlayRect,
				new Vector2(screenPos.x, screenPos.y),
				null,
				out Vector2 localPos))
			{
				entry.RectTransform.anchoredPosition = localPos;
			}
		}

		private void UpdatePunches(float dt)
		{
			for (int i = _punches.Count - 1; i >= 0; i--)
			{
				PunchEntry p = _punches[i];
				if (p.Target == null)
				{
					_punches.RemoveAt(i);
					_punchPool.Push(p);
					continue;
				}

				p.Elapsed += dt;
				float t = Mathf.Clamp01(p.Elapsed / p.Duration);
				if (t >= 1f)
				{
					p.Target.localScale = p.BaseScale;
					p.Target = null;
					_punches.RemoveAt(i);
					_punchPool.Push(p);
					continue;
				}

				// Squash-stretch impulse: widen XZ while squashing Y, then rebound back to 1
				float wave = Mathf.Sin(t * Mathf.PI);
				float rebound = t > 0.45f ? -Mathf.Sin((t - 0.45f) / 0.55f * Mathf.PI) * 0.35f : 0f;
				float amt = p.Intensity * (wave + rebound);
				Vector3 mult = new Vector3(1f + amt, 1f - amt * 0.65f, 1f + amt);
				p.Target.localScale = Vector3.Scale(p.BaseScale, mult);
			}
		}

		private FloatingEntry AcquireEntry()
		{
			for (int i = 0; i < _pool.Count; i++)
			{
				if (!_pool[i].Active)
				{
					return _pool[i];
				}
			}

			FloatingEntry created = CreateEntry();
			_pool.Add(created);
			return created;
		}

		private FloatingEntry CreateEntry()
		{
			GameObject go = new GameObject("FloatingTextItem", typeof(RectTransform));
			go.transform.SetParent(transform, false);

			RectTransform rt = go.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.sizeDelta = new Vector2(460f, 96f);

			CanvasGroup cg = go.AddComponent<CanvasGroup>();
			cg.interactable = false;
			cg.blocksRaycasts = false;

			GameObject textGo = new GameObject("Label", typeof(RectTransform));
			textGo.transform.SetParent(go.transform, false);
			RectTransform textRt = textGo.GetComponent<RectTransform>();
			textRt.anchorMin = Vector2.zero;
			textRt.anchorMax = Vector2.one;
			textRt.offsetMin = Vector2.zero;
			textRt.offsetMax = Vector2.zero;

			Text label = textGo.AddComponent<Text>();
			label.font = ResolveFont();
			label.fontSize = 32;
			label.fontStyle = FontStyle.Bold;
			label.alignment = TextAnchor.MiddleCenter;
			label.horizontalOverflow = HorizontalWrapMode.Overflow;
			label.verticalOverflow = VerticalWrapMode.Overflow;
			label.raycastTarget = false;

			Outline outline = textGo.AddComponent<Outline>();
			outline.effectColor = new Color32(70, 42, 22, 255); // #462a16
			outline.effectDistance = new Vector2(2.5f, -2.5f);

			go.SetActive(false);

			return new FloatingEntry
			{
				Root = go,
				RectTransform = rt,
				CanvasGroup = cg,
				Label = label,
				SizeScale = 1f,
				Active = false
			};
		}

		private Font ResolveFont()
		{
			if (_font != null) return _font;

			KitchenHudUI hud = FindAnyObjectByType<KitchenHudUI>();
			if (hud != null)
			{
				Text hudText = hud.GetComponentInChildren<Text>(true);
				if (hudText != null && hudText.font != null)
				{
					_font = hudText.font;
					return _font;
				}
			}

			_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			return _font;
		}
	}
}
