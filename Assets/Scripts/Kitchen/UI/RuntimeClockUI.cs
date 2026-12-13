using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Ensures a readable clock banner exists even in scenes generated before the
    /// clock HUD was added. It updates itself from the day manager.
    /// </summary>
    public class RuntimeClockUI : MonoBehaviour
    {
        [SerializeField] private GameDayManager dayManager;
        [SerializeField] private Text label;

        private GameDayManager _dayManager;
        private Text _label;
        private float _refreshTimer;

        private void Start()
        {
            if (label != null && _label == null)
            {
                _dayManager = dayManager != null ? dayManager : FindAnyObjectByType<GameDayManager>();
                _label = label;
                Refresh();
            }
        }

        public static void Ensure(Transform canvas, GameDayManager dayManager)
        {
            if (FindAnyObjectByType<RuntimeClockUI>() != null)
            {
                return;
            }

            Transform banner = canvas.Find("ClockBanner");
            Text label = banner != null ? banner.GetComponentInChildren<Text>(true) : null;

            if (banner == null)
            {
                Image panel = RuntimeUiFactory.CreateImage(
                    canvas,
                    "ClockBanner",
                    new Color(0.08f, 0.10f, 0.14f, 0.82f));

                RuntimeUiFactory.SetRect(
                    panel.rectTransform,
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, -24f),
                    new Vector2(340f, 84f));

                label = RuntimeUiFactory.CreateText(
                    panel.transform,
                    "ClockBannerText",
                    "JAM --:--",
                    38,
                    new Color(1f, 0.84f, 0.34f));

                RuntimeUiFactory.Stretch(label.rectTransform, 8f);
                banner = panel.transform;
            }
            else if (label == null)
            {
                label = RuntimeUiFactory.CreateText(
                    banner,
                    "ClockBannerText",
                    "JAM --:--",
                    38,
                    new Color(1f, 0.84f, 0.34f));

                RuntimeUiFactory.Stretch(label.rectTransform, 8f);
            }

            RuntimeClockUI ui = banner.gameObject.AddComponent<RuntimeClockUI>();
            ui.Configure(dayManager, label);
        }

        private void Configure(GameDayManager dayManager, Text label)
        {
            _dayManager = dayManager;
            _label = label;
            Refresh();
        }

        private void Update()
        {
            if (_dayManager == null || _label == null)
            {
                return;
            }

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.2f;
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_dayManager == null || _label == null)
            {
                return;
            }

            string clock = _dayManager.ClockLabel;
            bool isTime = clock.Length == 5 && clock[2] == ':';
            _label.text = isTime ? $"JAM {clock}" : clock;
        }
    }
}
