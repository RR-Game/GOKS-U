using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Small world-space label that follows either the player (held item)
	/// or a PrepStation (placed dish / assembled ingredients).
	/// </summary>
	public class CarryItemFloatingLabel : MonoBehaviour
	{
		[SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.15f, 0f);

		private PlayerCarryInteractor _interactor;
		private PrepStation _prepStation;
		private Transform _followTarget;
		private Canvas _canvas;
		private Text _label;
		private Camera _camera;
		private float _refreshTimer;

		public static CarryItemFloatingLabel Create(PlayerCarryInteractor interactor)
		{
			return CreateInternal(
				"CarryItemFloatingLabel",
				interactor != null ? interactor.transform : null,
				interactor,
				null,
				new Vector3(0f, 2.5f, 0f),
				new Vector2(280f, 78f));
		}

		public static CarryItemFloatingLabel CreateForPrepStation(PrepStation station)
		{
			return CreateInternal(
				"PrepStationFloatingLabel",
				station != null ? station.transform : null,
				null,
				station,
				new Vector3(0f, 2f, 0f),
				new Vector2(330f, 84f));
		}

		private static CarryItemFloatingLabel CreateInternal(
			string objectName,
			Transform target,
			PlayerCarryInteractor interactor,
			PrepStation station,
			Vector3 offset,
			Vector2 size)
		{
			GameObject root = new GameObject(
				objectName,
				typeof(RectTransform),
				typeof(Canvas));

			Canvas canvas = root.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.sortingOrder = 60;
			canvas.sortingLayerName = "Floating";

			RectTransform rect = root.GetComponent<RectTransform>();
			rect.sizeDelta = size;
			root.transform.localScale = Vector3.one * 0.006f;

			RuntimeUiFactory.CreateImage(
				root.transform,
				"Background",
				new Color(0.05f, 0.06f, 0.08f, 0.84f));

			Text text = RuntimeUiFactory.CreateText(
				root.transform,
				"Label",
				string.Empty,
				26,
				Color.white,
				TextAnchor.MiddleCenter);

			RuntimeUiFactory.Stretch(text.rectTransform, 8f);

			Outline outline = text.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
			outline.effectDistance = new Vector2(2f, -2f);

			CarryItemFloatingLabel label = root.AddComponent<CarryItemFloatingLabel>();
			label.worldOffset = offset;
			label.Configure(target, interactor, station, canvas, text);
			return label;
		}

		private void Configure(
			Transform followTarget,
			PlayerCarryInteractor interactor,
			PrepStation prepStation,
			Canvas canvas,
			Text label)
		{
			_followTarget = followTarget;
			_interactor = interactor;
			_prepStation = prepStation;
			_canvas = canvas;
			_label = label;
			_camera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

			if (_followTarget != null)
			{
				transform.position = _followTarget.position + worldOffset;
			}

			ForceRefresh();
		}

		/// <summary>Memaksa pembaruan teks seketika saat item ditaruh/diambil.</summary>
		public void ForceRefresh()
		{
			_refreshTimer = 0.15f;
			Refresh();
		}

		private void LateUpdate()
		{
			if (_followTarget == null)
			{
				Destroy(gameObject);
				return;
			}

			if (_canvas == null)
			{
				return;
			}

			bool visible = HasContentToDisplay();
			_canvas.enabled = visible;

			if (!visible)
			{
				return;
			}

			transform.position = _followTarget.position + worldOffset;

			if (_camera == null)
			{
				_camera = Camera.main;
			}

			if (_camera != null)
			{
				transform.rotation = _camera.transform.rotation;
			}

			_refreshTimer -= Time.deltaTime;
			if (_refreshTimer <= 0f)
			{
				_refreshTimer = 0.15f;
				Refresh();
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

			if (_interactor != null)
			{
				KitchenItemInstance held = _interactor.HeldItem;
				if (held == null)
				{
					_label.text = string.Empty;
					return;
				}

				_label.text = FormatSingleItem(held);
				return;
			}

			if (_prepStation != null)
			{
				_label.text = _prepStation.GetFloatingLabelText();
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