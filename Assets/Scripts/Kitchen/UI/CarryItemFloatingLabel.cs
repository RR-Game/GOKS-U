using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Small world-space label that follows the player and shows the item in their hands.
    /// </summary>
    public class CarryItemFloatingLabel : MonoBehaviour
    {
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.15f, 0f);

        private PlayerCarryInteractor _interactor;
        private Canvas _canvas;
        private Text _label;
        private Camera _camera;
        private float _refreshTimer;

        public static CarryItemFloatingLabel Create(PlayerCarryInteractor interactor)
        {
            GameObject root = new GameObject(
                "CarryItemFloatingLabel",
                typeof(RectTransform),
                typeof(Canvas));

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 60;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 78f);
            root.transform.localScale = Vector3.one * 0.006f;

            RuntimeUiFactory.CreateImage(
                root.transform,
                "Background",
                new Color(0.05f, 0.06f, 0.08f, 0.84f));

            Text text = RuntimeUiFactory.CreateText(
                root.transform,
                "Label",
                string.Empty,
                28,
                Color.white,
                TextAnchor.MiddleCenter);

            RuntimeUiFactory.Stretch(text.rectTransform, 8f);

            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            CarryItemFloatingLabel label = root.AddComponent<CarryItemFloatingLabel>();
            label.Configure(interactor, canvas, text);
            return label;
        }

        private void Configure(PlayerCarryInteractor interactor, Canvas canvas, Text label)
        {
            _interactor = interactor;
            _canvas = canvas;
            _label = label;
            _camera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

            if (_interactor != null)
            {
                transform.position = _interactor.transform.position + worldOffset;
            }

            Refresh();
        }

        private void LateUpdate()
        {
            if (_interactor == null || _canvas == null)
            {
                return;
            }

            KitchenItemInstance held = _interactor.HeldItem;
            bool visible = held != null;
            _canvas.enabled = visible;

            if (!visible)
            {
                return;
            }

            transform.position = _interactor.transform.position + worldOffset;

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

        private void Refresh()
        {
            if (_label == null || _interactor == null)
            {
                return;
            }

            KitchenItemInstance held = _interactor.HeldItem;
            if (held == null)
            {
                _label.text = string.Empty;
                return;
            }

            string state = held.State == KitchenItemState.Raw
                ? $"{Mathf.RoundToInt(held.Freshness)}%"
                : held.State == KitchenItemState.Cooked ? "Matang" : "Gosong";

            _label.text = $"{held.DisplayName}\n{state}";
        }
    }
}
