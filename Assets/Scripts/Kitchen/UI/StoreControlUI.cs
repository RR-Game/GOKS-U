using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Manual store controls: open/close the kiosk whenever the player wants,
    /// then end the business day once the store is closed.
    /// </summary>
    public class StoreControlUI : MonoBehaviour
    {
        private GameDayManager _dayManager;
        private Button _toggleButton;
        private Text _toggleLabel;
        private Image _toggleImage;
        private Button _endDayButton;

        public static StoreControlUI Create(Transform canvas, GameDayManager dayManager)
        {
            Image panel = RuntimeUiFactory.CreateImage(
                canvas,
                "StoreControlPanel",
                new Color(0.08f, 0.10f, 0.14f, 0.78f));

            RuntimeUiFactory.SetRect(
                panel.rectTransform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-36f, -316f),
                new Vector2(470f, 116f));

            StoreControlUI ui = panel.gameObject.AddComponent<StoreControlUI>();
            ui.Build(dayManager);
            return ui;
        }

        private void Build(GameDayManager dayManager)
        {
            _dayManager = dayManager;

            _toggleButton = RuntimeUiFactory.CreateButton(
                transform,
                "ToggleStoreButton",
                "BUKA TOKO",
                new Color(0.20f, 0.62f, 0.34f, 0.95f),
                out _toggleLabel);

            RuntimeUiFactory.SetRect(
                _toggleButton.GetComponent<RectTransform>(),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(14f, 0f),
                new Vector2(220f, 70f));

            _toggleImage = _toggleButton.targetGraphic as Image;
            _toggleButton.onClick.AddListener(HandleToggleClicked);

            _endDayButton = RuntimeUiFactory.CreateButton(
                transform,
                "EndDayButton",
                "AKHIRI HARI",
                new Color(0.72f, 0.36f, 0.18f, 0.95f),
                out _);

            RuntimeUiFactory.SetRect(
                _endDayButton.GetComponent<RectTransform>(),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f),
                new Vector2(210f, 70f));

            _endDayButton.onClick.AddListener(HandleEndDayClicked);

            if (_dayManager != null)
            {
                _dayManager.OnStateChanged += Refresh;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (_dayManager != null)
            {
                _dayManager.OnStateChanged -= Refresh;
            }
        }

        private void HandleToggleClicked()
        {
            _dayManager?.ToggleStore();
        }

        private void HandleEndDayClicked()
        {
            if (_dayManager != null && !_dayManager.IsStoreOpen)
            {
                _dayManager.EndDay();
            }
        }

        private void Refresh()
        {
            if (_dayManager == null || _toggleButton == null || _toggleLabel == null)
            {
                return;
            }

            bool running = _dayManager.State == GameDayState.Running;

            _toggleButton.interactable = running;
            _toggleLabel.text = _dayManager.IsStoreOpen ? "TUTUP TOKO" : "BUKA TOKO";

            if (_toggleImage != null)
            {
                _toggleImage.color = _dayManager.IsStoreOpen
                    ? new Color(0.72f, 0.25f, 0.22f, 0.95f)
                    : new Color(0.20f, 0.62f, 0.34f, 0.95f);
            }

            _endDayButton.interactable = running && !_dayManager.IsStoreOpen;
        }
    }
}
