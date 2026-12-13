using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Runtime-generated energy and hunger bars for the player.
    /// </summary>
    public class PlayerVitalsUI : MonoBehaviour
    {
        [Header("Manual Canvas Wiring")]
        [SerializeField] private Image energyFill;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Text energyValue;
        [SerializeField] private Text hungerValue;

        private PlayerVitals _vitals;
        private Image _energyFill;
        private Image _hungerFill;
        private Text _energyValue;
        private Text _hungerValue;
        private float _refreshTimer;

        private void Start()
        {
            if (energyFill != null && _energyFill == null)
            {
                _energyFill = energyFill;
                _hungerFill = hungerFill;
                _energyValue = energyValue;
                _hungerValue = hungerValue;
                _vitals = FindAnyObjectByType<PlayerVitals>();
                if (_vitals != null)
                {
                    _vitals.OnVitalsChanged += Refresh;
                }
                Refresh();
            }
        }

        public static PlayerVitalsUI Create(Transform canvas, PlayerVitals vitals, float panelY)
        {
            Image panel = RuntimeUiFactory.CreateImage(
                canvas,
                "PlayerVitalsPanel",
                new Color(0.08f, 0.10f, 0.14f, 0.78f));

            RuntimeUiFactory.SetRect(
                panel.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(36f, panelY),
                new Vector2(420f, 126f));

            PlayerVitalsUI ui = panel.gameObject.AddComponent<PlayerVitalsUI>();
            ui.Build(vitals);
            return ui;
        }

        private void Build(PlayerVitals vitals)
        {
            _vitals = vitals;

            Text title = RuntimeUiFactory.CreateText(
                transform,
                "Title",
                "KONDISI PEMAIN",
                18,
                new Color(0.62f, 0.70f, 0.78f),
                TextAnchor.MiddleLeft);

            RuntimeUiFactory.SetRect(
                title.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(16f, -8f),
                new Vector2(388f, 24f));

            CreateBar("ENERGI", -36f, new Color(0.30f, 0.82f, 0.45f), out _energyFill, out _energyValue);
            CreateBar("LAPAR", -80f, new Color(0.30f, 0.82f, 0.45f), out _hungerFill, out _hungerValue);

            if (_vitals != null)
            {
                _vitals.OnVitalsChanged += Refresh;
            }

            Refresh();
        }

        private void CreateBar(string label, float y, Color fillColor, out Image fill, out Text value)
        {
            Text labelText = RuntimeUiFactory.CreateText(
                transform,
                $"{label}Label",
                label,
                18,
                Color.white,
                TextAnchor.MiddleLeft);

            RuntimeUiFactory.SetRect(
                labelText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(16f, y),
                new Vector2(90f, 22f));

            Image background = RuntimeUiFactory.CreateImage(
                transform,
                $"{label}BarBg",
                new Color(0.16f, 0.18f, 0.22f, 1f));

            RuntimeUiFactory.SetRect(
                background.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(110f, y),
                new Vector2(294f, 22f));

            fill = RuntimeUiFactory.CreateImage(background.transform, $"{label}Fill", fillColor);
            RuntimeUiFactory.Stretch(fill.rectTransform, 2f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            value = RuntimeUiFactory.CreateText(
                background.transform,
                $"{label}Value",
                "100%",
                16,
                Color.white,
                TextAnchor.MiddleRight);

            RuntimeUiFactory.Stretch(value.rectTransform, 8f);
        }

        private void Update()
        {
            if (_vitals == null)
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

        private void OnDestroy()
        {
            if (_vitals != null)
            {
                _vitals.OnVitalsChanged -= Refresh;
            }
        }

        private void Refresh()
        {
            if (_vitals == null)
            {
                return;
            }

            float energy = _vitals.Energy01;
            float hunger = _vitals.Hunger01;

            _energyFill.fillAmount = energy;
            _energyFill.color = energy > 0.50f
                ? new Color(0.30f, 0.82f, 0.45f)
                : energy > 0.20f
                    ? new Color(0.95f, 0.75f, 0.25f)
                    : new Color(0.92f, 0.32f, 0.26f);

            _energyValue.text = $"{Mathf.RoundToInt(energy * 100f)}%";

            _hungerFill.fillAmount = hunger;
            _hungerFill.color = hunger < 0.50f
                ? new Color(0.30f, 0.82f, 0.45f)
                : hunger < 0.80f
                    ? new Color(0.95f, 0.55f, 0.20f)
                    : new Color(0.92f, 0.28f, 0.24f);

            _hungerValue.text = $"{Mathf.RoundToInt(hunger * 100f)}%";
        }
    }
}
