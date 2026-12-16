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
        [Header("Manual Canvas Wiring")]
        [SerializeField] private GameDayManager dayManager;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text toggleLabel;
        [SerializeField] private Image toggleImage;
        [SerializeField] private Button endDayButton;
        [SerializeField] private Text statusBadgeText;
        [SerializeField] private Image statusBadgeImage;

        [Header("End-Day Confirmation Modal")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmCancelButton;

        private GameDayManager _dayManager;
        private Button _toggleButton;
        private Text _toggleLabel;
        private Image _toggleImage;
        private Button _endDayButton;

        private void Start()
        {
            if (toggleButton != null)
            {
                _dayManager = dayManager != null ? dayManager : FindAnyObjectByType<GameDayManager>();
                _toggleButton = toggleButton;
                _toggleLabel = toggleLabel;
                _toggleImage = toggleImage != null ? toggleImage : toggleButton.targetGraphic as Image;
                _endDayButton = endDayButton;

                _toggleButton.onClick.RemoveAllListeners();
                _toggleButton.onClick.AddListener(HandleToggleClicked);
                if (_endDayButton != null)
                {
                    _endDayButton.onClick.RemoveAllListeners();
                    _endDayButton.onClick.AddListener(HandleEndDayClicked);
                }

                if (confirmYesButton != null)
                {
                    confirmYesButton.onClick.RemoveAllListeners();
                    confirmYesButton.onClick.AddListener(HandleConfirmEndDayYes);
                }

                if (confirmCancelButton != null)
                {
                    confirmCancelButton.onClick.RemoveAllListeners();
                    confirmCancelButton.onClick.AddListener(CloseConfirmPanel);
                }

                if (confirmPanel != null)
                {
                    confirmPanel.SetActive(false);
                }

                if (_dayManager != null)
                {
                    _dayManager.OnStateChanged += Refresh;
                }

                Refresh();
            }
        }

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
            if (_dayManager == null || _dayManager.State != GameDayState.Running)
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
                return;
            }

            _dayManager.ToggleStore();
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.storeOpenClose);
            WorldFloatingText.PunchScale(_toggleButton != null ? _toggleButton.transform : transform, 0.12f, 0.14f);
        }

        private void HandleEndDayClicked()
        {
            if (_dayManager == null || _dayManager.IsStoreOpen || _dayManager.State != GameDayState.Running)
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
                return;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
            if (_endDayButton != null)
            {
                WorldFloatingText.PunchScale(_endDayButton.transform, 0.12f, 0.14f);
            }

            if (confirmPanel != null)
            {
                confirmPanel.SetActive(true);
            }
            else
            {
                _dayManager.EndDay();
            }
        }

        private void HandleConfirmEndDayYes()
        {
            CloseConfirmPanel(playClick: false);
            if (_dayManager != null && !_dayManager.IsStoreOpen && _dayManager.State == GameDayState.Running)
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.storeOpenClose);
                _dayManager.EndDay();
            }
        }

        private void CloseConfirmPanel()
        {
            CloseConfirmPanel(playClick: true);
        }

        private void CloseConfirmPanel(bool playClick)
        {
            if (confirmPanel != null)
            {
                if (playClick && confirmPanel.activeSelf)
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
                }
                confirmPanel.SetActive(false);
            }
        }

        private void Refresh()
        {
            if (_dayManager == null || _toggleButton == null || _toggleLabel == null)
            {
                return;
            }

            bool running = _dayManager.State == GameDayState.Running;
            if ((!running || _dayManager.IsStoreOpen) && confirmPanel != null && confirmPanel.activeSelf)
            {
                confirmPanel.SetActive(false);
            }

            _toggleButton.interactable = running;
            _toggleLabel.text = _dayManager.IsStoreOpen ? "TUTUP" : "BUKA";

            if (_toggleImage != null)
            {
                _toggleImage.color = _dayManager.IsStoreOpen
                    ? new Color32(201, 74, 56, 255)
                    : new Color32(79, 138, 91, 255);
            }

            if (statusBadgeText != null)
            {
                statusBadgeText.text = _dayManager.IsStoreOpen ? "BUKA" : "TUTUP";
                statusBadgeText.color = _dayManager.IsStoreOpen
                    ? new Color32(43, 89, 52, 255)
                    : new Color32(143, 46, 32, 255);
            }

            if (statusBadgeImage != null)
            {
                statusBadgeImage.color = _dayManager.IsStoreOpen
                    ? new Color32(214, 240, 219, 255)
                    : new Color32(248, 215, 210, 255);
            }

            if (_endDayButton != null) _endDayButton.interactable = running && !_dayManager.IsStoreOpen;
        }
    }
}
