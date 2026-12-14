using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Lightweight SafeArea adapter for mobile notches and rounded corners.
	/// </summary>
	[RequireComponent(typeof(RectTransform))]
	public class HudSafeArea : MonoBehaviour
	{
		private RectTransform _rectTransform;
		private Rect _lastSafeArea = Rect.zero;
		private Vector2Int _lastScreenSize = Vector2Int.zero;

		private void Awake()
		{
			_rectTransform = GetComponent<RectTransform>();
			ApplySafeArea();
		}

		private void OnEnable()
		{
			ApplySafeArea();
		}

		private void Update()
		{
			if (Screen.safeArea != _lastSafeArea ||
				Screen.width != _lastScreenSize.x ||
				Screen.height != _lastScreenSize.y)
			{
				ApplySafeArea();
			}
		}

		public void ApplySafeArea()
		{
			if (_rectTransform == null)
			{
				_rectTransform = GetComponent<RectTransform>();
			}

			int w = Screen.width;
			int h = Screen.height;
			if (w <= 0 || h <= 0) return;

			Rect safe = Screen.safeArea;
			if (safe.width <= 0f || safe.height <= 0f)
			{
				safe = new Rect(0f, 0f, w, h);
			}

			_lastSafeArea = safe;
			_lastScreenSize = new Vector2Int(w, h);

			Vector2 anchorMin = safe.position;
			Vector2 anchorMax = safe.position + safe.size;
			anchorMin.x = Mathf.Clamp01(anchorMin.x / w);
			anchorMin.y = Mathf.Clamp01(anchorMin.y / h);
			anchorMax.x = Mathf.Clamp01(anchorMax.x / w);
			anchorMax.y = Mathf.Clamp01(anchorMax.y / h);

			_rectTransform.anchorMin = anchorMin;
			_rectTransform.anchorMax = anchorMax;
			_rectTransform.offsetMin = Vector2.zero;
			_rectTransform.offsetMax = Vector2.zero;
		}
	}
}
