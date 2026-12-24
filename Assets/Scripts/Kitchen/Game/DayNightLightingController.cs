using UnityEngine;
using UnityEngine.Rendering;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Smooth, zero-GC 24-hour lighting controller driven by GameSessionManager time.
    /// Throttles lighting evaluation to every 0.5 seconds for Android performance.
    /// </summary>
    [DisallowMultipleComponent]
    public class DayNightLightingController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Light References")]
        [SerializeField] private Light directionalLight;
        [SerializeField, Min(0.1f)] private float baseDayIntensity = 1.1f;
        [SerializeField] private bool controlSunRotation = true;
        [SerializeField] private bool forceFlatAmbientAtRuntime = true;

        [Header("Night Lamps & Interior Lights")]
        [SerializeField] private Light[] nightLights = System.Array.Empty<Light>();
        [SerializeField] private float[] nightLightPeakIntensities = System.Array.Empty<float>();
        [SerializeField] private GameObject[] nightObjects = System.Array.Empty<GameObject>();
        [SerializeField] private Renderer[] emissiveRenderers = System.Array.Empty<Renderer>();
        [SerializeField, ColorUsage(true, true)] private Color nightEmissionColor = new Color(1.0f, 0.78f, 0.42f, 1f) * 1.4f;

        [Header("Phase Colors (Directional)")]
        [SerializeField] private Color dawnDirectionalColor = new Color(1.00f, 0.84f, 0.74f, 1f);
        [SerializeField] private Color dayDirectionalColor = new Color(1.00f, 0.96f, 0.89f, 1f);
        [SerializeField] private Color goldenDirectionalColor = new Color(1.00f, 0.67f, 0.39f, 1f);
        [SerializeField] private Color nightDirectionalColor = new Color(0.56f, 0.68f, 0.95f, 1f);

        [Header("Phase Colors (Ambient)")]
        [SerializeField] private Color dawnAmbientColor = new Color(0.68f, 0.66f, 0.76f, 1f);
        [SerializeField] private Color dayAmbientColor = new Color(0.76f, 0.79f, 0.84f, 1f);
        [SerializeField] private Color goldenAmbientColor = new Color(0.72f, 0.56f, 0.52f, 1f);
        // Kept deliberately bright & cozy so dark areas stay legible on mobile screens
        [SerializeField] private Color nightAmbientColor = new Color(0.30f, 0.36f, 0.52f, 1f);

        [Header("Intensity Multipliers (relative to Base Day Intensity)")]
        [SerializeField, Range(0.1f, 1.5f)] private float dawnIntensityMul = 0.82f;
        [SerializeField, Range(0.1f, 1.5f)] private float dayIntensityMul = 1.00f;
        [SerializeField, Range(0.1f, 1.5f)] private float goldenIntensityMul = 0.86f;
        [SerializeField, Range(0.1f, 1.5f)] private float nightIntensityMul = 0.48f;

        [Header("Sun Rotation (Euler X / Y)")]
        [SerializeField] private Vector3 morningEuler = new Vector3(34f, 300f, 0f);
        [SerializeField] private Vector3 noonEuler = new Vector3(54f, 330f, 0f);
        [SerializeField] private Vector3 goldenEuler = new Vector3(28f, 20f, 0f);
        [SerializeField] private Vector3 nightEuler = new Vector3(46f, 345f, 0f);

        [Header("Update Interval")]
        [SerializeField, Range(0.1f, 2.0f)] private float updateIntervalSeconds = 0.5f;

        private float _updateTimer;
        private float _lastAppliedMinutes = -999f;
        private bool _lastNightObjectsActive;
        private bool _initialized;
        private MaterialPropertyBlock _emissionBlock;
        private float[] _runtimePeakIntensities;

        public float CurrentNightFactor { get; private set; }
        public string CurrentPhaseLabel { get; private set; } = "Siang";

        private void Awake()
        {
            InitializeCaches();
        }

        private void OnEnable()
        {
            InitializeCaches();
            if (forceFlatAmbientAtRuntime && Application.isPlaying)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
            }
            ForceRefresh();
        }

        private void Start()
        {
            ForceRefresh();
        }

        private void Update()
        {
            _updateTimer -= Time.unscaledDeltaTime;
            if (_updateTimer > 0f) return;

            _updateTimer = updateIntervalSeconds;
            float minutes = ReadCurrentTimeMinutes();
            if (Mathf.Abs(minutes - _lastAppliedMinutes) >= 0.25f)
            {
                ApplyForMinutes(minutes);
            }
        }

        private void InitializeCaches()
        {
            if (_initialized) return;
            _initialized = true;

            if (directionalLight == null)
            {
                directionalLight = RenderSettings.sun;
                if (directionalLight == null)
                {
                    Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    for (int i = 0; i < allLights.Length; i++)
                    {
                        if (allLights[i] != null && allLights[i].type == LightType.Directional)
                        {
                            directionalLight = allLights[i];
                            break;
                        }
                    }
                }
            }

            if (directionalLight != null && baseDayIntensity <= 0.1f)
            {
                baseDayIntensity = Mathf.Max(0.5f, directionalLight.intensity);
            }

            if (nightLights != null && nightLights.Length > 0)
            {
                _runtimePeakIntensities = new float[nightLights.Length];
                for (int i = 0; i < nightLights.Length; i++)
                {
                    float configured = (nightLightPeakIntensities != null && i < nightLightPeakIntensities.Length)
                        ? nightLightPeakIntensities[i]
                        : 0f;
                    if (configured > 0.01f)
                    {
                        _runtimePeakIntensities[i] = configured;
                    }
                    else if (nightLights[i] != null)
                    {
                        _runtimePeakIntensities[i] = Mathf.Max(1.0f, nightLights[i].intensity);
                    }
                    else
                    {
                        _runtimePeakIntensities[i] = 1.5f;
                    }
                }
            }

            if (emissiveRenderers != null && emissiveRenderers.Length > 0 && _emissionBlock == null)
            {
                _emissionBlock = new MaterialPropertyBlock();
            }
        }

        public void ForceRefresh()
        {
            InitializeCaches();
            _updateTimer = updateIntervalSeconds;
            _lastAppliedMinutes = -999f;
            ApplyForMinutes(ReadCurrentTimeMinutes());
        }

        private float ReadCurrentTimeMinutes()
        {
            if (GameSessionManager.Instance != null && GameSessionManager.Instance.CurrentData != null)
            {
                return WrapMinutes(GameSessionManager.Instance.CurrentData.currentTimeMinutes);
            }

            GameDayManager dayMgr = FindAnyObjectByType<GameDayManager>();
            if (dayMgr != null)
            {
                return WrapMinutes(dayMgr.CurrentTimeMinutes);
            }

            return 8f * 60f;
        }

        private static float WrapMinutes(float minutes)
        {
            float wrapped = minutes % 1440f;
            if (wrapped < 0f) wrapped += 1440f;
            return wrapped;
        }

        /// <summary>
        /// Evaluates and applies directional light, ambient color, and night lamps for a given time in [0..1440).
        /// </summary>
        public void ApplyForMinutes(float rawMinutes)
        {
            InitializeCaches();

            float minutes = WrapMinutes(rawMinutes);
            _lastAppliedMinutes = minutes;
            float hour = minutes / 60f;

            EvaluateLighting(
                hour,
                out Color dirColor,
                out Color ambColor,
                out float intensityMul,
                out float nightFactor,
                out Vector3 sunEuler,
                out string phaseLabel);

            CurrentNightFactor = nightFactor;
            CurrentPhaseLabel = phaseLabel;

            if (directionalLight != null)
            {
                directionalLight.color = dirColor;
                directionalLight.intensity = baseDayIntensity * intensityMul;
                if (controlSunRotation)
                {
                    directionalLight.transform.localEulerAngles = sunEuler;
                }
            }

            if (forceFlatAmbientAtRuntime)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
            }
            RenderSettings.ambientLight = ambColor;

            ApplyNightLamps(nightFactor);
        }

        private void EvaluateLighting(
            float hour,
            out Color dirColor,
            out Color ambColor,
            out float intensityMul,
            out float nightFactor,
            out Vector3 sunEuler,
            out string phaseLabel)
        {
            // Requested phases:
            // Subuh/Pagi:         05:00 - 09:00
            // Siang:              09:00 - 15:30
            // Sore / Golden Hour: 15:30 - 18:30
            // Malam:              18:30 - 05:00
            if (hour >= 5.0f && hour < 9.0f)
            {
                phaseLabel = "Pagi";
                if (hour < 6.5f)
                {
                    float t = Smooth01((hour - 5.0f) / 1.5f);
                    dirColor = Color.Lerp(nightDirectionalColor, dawnDirectionalColor, t);
                    ambColor = Color.Lerp(nightAmbientColor, dawnAmbientColor, t);
                    intensityMul = Mathf.Lerp(nightIntensityMul, dawnIntensityMul, t);
                    sunEuler = LerpEuler(nightEuler, morningEuler, t);
                    nightFactor = Mathf.Lerp(1f, 0.15f, t);
                }
                else
                {
                    float t = Smooth01((hour - 6.5f) / 2.5f);
                    dirColor = Color.Lerp(dawnDirectionalColor, dayDirectionalColor, t);
                    ambColor = Color.Lerp(dawnAmbientColor, dayAmbientColor, t);
                    intensityMul = Mathf.Lerp(dawnIntensityMul, dayIntensityMul, t);
                    sunEuler = LerpEuler(morningEuler, noonEuler, t);
                    nightFactor = Mathf.Lerp(0.15f, 0f, Smooth01(t * 1.4f));
                }
            }
            else if (hour >= 9.0f && hour < 15.5f)
            {
                phaseLabel = "Siang";
                dirColor = dayDirectionalColor;
                ambColor = dayAmbientColor;
                intensityMul = dayIntensityMul;
                sunEuler = noonEuler;
                nightFactor = 0f;
            }
            else if (hour >= 15.5f && hour < 18.5f)
            {
                phaseLabel = "Sore";
                if (hour < 17.25f)
                {
                    float t = Smooth01((hour - 15.5f) / 1.75f);
                    dirColor = Color.Lerp(dayDirectionalColor, goldenDirectionalColor, t);
                    ambColor = Color.Lerp(dayAmbientColor, goldenAmbientColor, t);
                    intensityMul = Mathf.Lerp(dayIntensityMul, goldenIntensityMul, t);
                    sunEuler = LerpEuler(noonEuler, goldenEuler, t);
                    nightFactor = Mathf.Lerp(0f, 0.25f, t);
                }
                else
                {
                    float t = Smooth01((hour - 17.25f) / 1.25f);
                    dirColor = Color.Lerp(goldenDirectionalColor, nightDirectionalColor, t);
                    ambColor = Color.Lerp(goldenAmbientColor, nightAmbientColor, t);
                    intensityMul = Mathf.Lerp(goldenIntensityMul, nightIntensityMul, t);
                    sunEuler = LerpEuler(goldenEuler, nightEuler, t);
                    nightFactor = Mathf.Lerp(0.25f, 1f, t);
                }
            }
            else
            {
                phaseLabel = "Malam";
                dirColor = nightDirectionalColor;
                ambColor = nightAmbientColor;
                intensityMul = nightIntensityMul;
                sunEuler = nightEuler;
                nightFactor = 1f;
            }
        }

        private void ApplyNightLamps(float nightFactor)
        {
            bool lightsOn = nightFactor > 0.04f;
            if (nightLights != null)
            {
                for (int i = 0; i < nightLights.Length; i++)
                {
                    Light l = nightLights[i];
                    if (l == null) continue;

                    float peak = (_runtimePeakIntensities != null && i < _runtimePeakIntensities.Length)
                        ? _runtimePeakIntensities[i]
                        : 1.5f;

                    if (l.enabled != lightsOn)
                    {
                        l.enabled = lightsOn;
                    }
                    if (lightsOn)
                    {
                        l.intensity = peak * nightFactor;
                    }
                }
            }

            bool objectsOn = nightFactor > 0.25f;
            if (nightObjects != null && objectsOn != _lastNightObjectsActive)
            {
                _lastNightObjectsActive = objectsOn;
                for (int i = 0; i < nightObjects.Length; i++)
                {
                    if (nightObjects[i] != null && nightObjects[i].activeSelf != objectsOn)
                    {
                        nightObjects[i].SetActive(objectsOn);
                    }
                }
            }

            if (emissiveRenderers != null && emissiveRenderers.Length > 0)
            {
                if (_emissionBlock == null) _emissionBlock = new MaterialPropertyBlock();
                Color em = nightEmissionColor * nightFactor;
                for (int i = 0; i < emissiveRenderers.Length; i++)
                {
                    Renderer r = emissiveRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_emissionBlock);
                    _emissionBlock.SetColor(EmissionColorId, em);
                    r.SetPropertyBlock(_emissionBlock);
                }
            }
        }

        private static float Smooth01(float x)
        {
            float c = Mathf.Clamp01(x);
            return c * c * (3f - 2f * c);
        }

        private static Vector3 LerpEuler(Vector3 a, Vector3 b, float t)
        {
            return new Vector3(
                Mathf.LerpAngle(a.x, b.x, t),
                Mathf.LerpAngle(a.y, b.y, t),
                Mathf.LerpAngle(a.z, b.z, t));
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor helper to wire references cleanly via SerializedObject.
        /// </summary>
        public void EditorConfigure(
            Light dirLight,
            float dayIntensity,
            Light[] extraNightLights,
            float[] peakIntensities,
            GameObject[] extraNightObjects = null,
            Renderer[] extraEmissiveRenderers = null)
        {
            directionalLight = dirLight;
            baseDayIntensity = Mathf.Max(0.1f, dayIntensity);
            nightLights = extraNightLights ?? System.Array.Empty<Light>();
            nightLightPeakIntensities = peakIntensities ?? System.Array.Empty<float>();
            nightObjects = extraNightObjects ?? System.Array.Empty<GameObject>();
            emissiveRenderers = extraEmissiveRenderers ?? System.Array.Empty<Renderer>();
            _initialized = false;
            _lastAppliedMinutes = -999f;
            _lastNightObjectsActive = false;
        }
#endif
    }
}
