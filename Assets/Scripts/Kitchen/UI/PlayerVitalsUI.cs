using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Player Energy bar HUD (Hunger/Lapar removed).
    /// Syncs reliably with canonical PersistentPlayer vitals & GameSessionManager.
    /// </summary>
    public class PlayerVitalsUI : MonoBehaviour
    {
        [Header("Manual Canvas Wiring")]
        [SerializeField] private Image energyFill;
        [SerializeField] private Text energyValue;
        [SerializeField, HideInInspector] private Image hungerFill;
        [SerializeField, HideInInspector] private Text hungerValue;

        private PlayerVitals _vitals;
        private Image _energyFill;
        private Text _energyValue;
        private float _refreshTimer;
        private GameSessionManager _subscribedSession;

        private void OnEnable()
        {
            if (energyFill != null && _energyFill == null)
            {
                _energyFill = energyFill;
                _energyValue = energyValue;
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;
            SubscribeSession();
            HideLegacyHungerObjects();
            Refresh();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeSession();
        }

        private void Start()
        {
            if (energyFill != null && _energyFill == null)
            {
                _energyFill = energyFill;
                _energyValue = energyValue;
            }

            SubscribeSession();
            HideLegacyHungerObjects();
            RebindVitals(null);
            Refresh();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SubscribeSession();
            Refresh();
        }

        private void SubscribeSession()
        {
            GameSessionManager gsm = GameSessionManager.Instance;
            if (_subscribedSession == gsm) return;
            UnsubscribeSession();
            if (gsm != null)
            {
                gsm.OnEnergyChanged += HandleEnergyChanged;
                _subscribedSession = gsm;
            }
        }

        private void UnsubscribeSession()
        {
            if (_subscribedSession != null)
            {
                _subscribedSession.OnEnergyChanged -= HandleEnergyChanged;
                _subscribedSession = null;
            }
        }

        private void HandleEnergyChanged(float energy01)
        {
            ApplyEnergyVisual(energy01);
        }

        public void RebindVitals(PlayerVitals vitals)
        {
            if (_vitals != null)
            {
                _vitals.OnVitalsChanged -= Refresh;
            }

            if (energyFill != null && _energyFill == null)
            {
                _energyFill = energyFill;
                _energyValue = energyValue;
            }

            _vitals = vitals != null
                ? vitals
                : (PersistentPlayer.Instance != null
                    ? PersistentPlayer.Instance.GetComponent<PlayerVitals>()
                    : FindAnyObjectByType<PlayerVitals>());

            if (_vitals != null)
            {
                _vitals.OnVitalsChanged -= Refresh;
                _vitals.OnVitalsChanged += Refresh;
            }

            Refresh();
        }

        private void HideLegacyHungerObjects()
        {
            if (hungerFill != null && hungerFill.transform.parent != null)
            {
                hungerFill.transform.parent.gameObject.SetActive(false);
            }
            if (hungerValue != null)
            {
                hungerValue.gameObject.SetActive(false);
            }
            Transform laparLbl = transform.Find("LaparLabel");
            if (laparLbl != null) laparLbl.gameObject.SetActive(false);
            Transform laparBg = transform.Find("LaparBg");
            if (laparBg != null) laparBg.gameObject.SetActive(false);
            Transform laparVal = transform.Find("LaparValue");
            if (laparVal != null) laparVal.gameObject.SetActive(false);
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
                new Vector2(420f, 82f));

            PlayerVitalsUI ui = panel.gameObject.AddComponent<PlayerVitalsUI>();
            ui.Build(vitals);
            return ui;
        }

        private void Build(PlayerVitals vitals)
        {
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

            CreateBar("ENERGI", -38f, new Color(0.30f, 0.82f, 0.45f), out _energyFill, out _energyValue);
            RebindVitals(vitals);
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
            if (_subscribedSession != GameSessionManager.Instance)
            {
                SubscribeSession();
                Refresh();
            }

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.25f;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeSession();
            if (_vitals != null)
            {
                _vitals.OnVitalsChanged -= Refresh;
            }
        }

        private void Refresh()
        {
            float energy = GameSessionManager.Instance != null
                ? GameSessionManager.Instance.PlayerEnergy01
                : (_vitals != null ? _vitals.Energy01 : 1f);

            ApplyEnergyVisual(energy);
        }

        private void ApplyEnergyVisual(float energy01)
        {
            if (_energyFill == null || _energyValue == null)
            {
                return;
            }

            float energy = Mathf.Clamp01(energy01);
            _energyFill.fillAmount = energy;
            _energyFill.color = energy > 0.45f
                ? new Color32(91, 155, 213, 255)   // #5B9BD5
                : energy > 0.20f
                    ? new Color32(227, 155, 59, 255) // #E39B3B
                    : new Color32(201, 74, 56, 255); // #C94A38

            _energyValue.text = $"{Mathf.RoundToInt(energy * 100f)}%";
        }
    }
}
