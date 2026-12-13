using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Lightweight pooled world-space floating text for kitchen & cashier feedback.
	/// </summary>
	public class WorldFloatingText : MonoBehaviour
	{
		private const int InitialPoolSize = 8;
		private const float DefaultDuration = 1.0f;
		private const float RiseHeight = 0.85f;

		private class FloatingEntry
		{
			public GameObject Root;
			public Transform Transform;
			public CanvasGroup CanvasGroup;
			public Text Label;
			public Vector3 StartPosition;
			public float Elapsed;
			public float Duration;
			public bool Active;
		}

		public static WorldFloatingText Instance { get; private set; }

		private readonly List<FloatingEntry> _pool = new List<FloatingEntry>();
		private Camera _mainCamera;
		private Font _font;

		public static void Spawn(Vector3 worldPosition, string message, Color color, float duration = DefaultDuration)
		{
			if (string.IsNullOrEmpty(message)) return;
			EnsureInstance().Show(worldPosition, message, color, duration);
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

		public void Show(Vector3 worldPosition, string message, Color color, float duration = DefaultDuration)
		{
			if (string.IsNullOrEmpty(message)) return;

			FloatingEntry entry = AcquireEntry();
			entry.StartPosition = worldPosition;
			entry.Transform.position = worldPosition;
			entry.Elapsed = 0f;
			entry.Duration = Mathf.Max(0.25f, duration);
			entry.Active = true;
			entry.Label.text = message;
			entry.Label.color = color;
			entry.CanvasGroup.alpha = 1f;
			entry.Root.SetActive(true);

			if (_mainCamera == null) _mainCamera = Camera.main;
			if (_mainCamera != null)
			{
				entry.Transform.rotation = _mainCamera.transform.rotation;
			}
		}

		private void LateUpdate()
		{
			if (_mainCamera == null)
			{
				_mainCamera = Camera.main;
			}

			float dt = Time.deltaTime;
			Quaternion camRot = _mainCamera != null ? _mainCamera.transform.rotation : Quaternion.identity;

			for (int i = 0; i < _pool.Count; i++)
			{
				FloatingEntry entry = _pool[i];
				if (!entry.Active) continue;

				entry.Elapsed += dt;
				float t = Mathf.Clamp01(entry.Elapsed / entry.Duration);
				if (t >= 1f)
				{
					entry.Active = false;
					entry.Root.SetActive(false);
					continue;
				}

				float eased = 1f - (1f - t) * (1f - t);
				entry.Transform.position = entry.StartPosition + Vector3.up * (RiseHeight * eased);
				if (_mainCamera != null)
				{
					entry.Transform.rotation = camRot;
				}

				float alpha = t < 0.35f ? 1f : Mathf.Clamp01(1f - (t - 0.35f) / 0.65f);
				entry.CanvasGroup.alpha = alpha;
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
			GameObject go = new GameObject("FloatingTextItem");
			go.transform.SetParent(transform, false);
			go.transform.localScale = Vector3.one * 0.01f;

			Canvas canvas = go.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.sortingOrder = 50;

			RectTransform rt = go.GetComponent<RectTransform>();
			rt.sizeDelta = new Vector2(360f, 90f);

			CanvasGroup cg = go.AddComponent<CanvasGroup>();
			cg.interactable = false;
			cg.blocksRaycasts = false;

			GameObject textGo = new GameObject("Label");
			textGo.transform.SetParent(go.transform, false);
			RectTransform textRt = textGo.AddComponent<RectTransform>();
			textRt.anchorMin = Vector2.zero;
			textRt.anchorMax = Vector2.one;
			textRt.offsetMin = Vector2.zero;
			textRt.offsetMax = Vector2.zero;

			Text label = textGo.AddComponent<Text>();
			label.font = ResolveFont();
			label.fontSize = 36;
			label.fontStyle = FontStyle.Bold;
			label.alignment = TextAnchor.MiddleCenter;
			label.horizontalOverflow = HorizontalWrapMode.Overflow;
			label.verticalOverflow = VerticalWrapMode.Overflow;
			label.raycastTarget = false;

			Outline outline = textGo.AddComponent<Outline>();
			outline.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.9f);
			outline.effectDistance = new Vector2(2f, -2f);

			go.SetActive(false);

			return new FloatingEntry
			{
				Root = go,
				Transform = go.transform,
				CanvasGroup = cg,
				Label = label,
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
