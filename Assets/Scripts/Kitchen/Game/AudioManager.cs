using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Singleton persistent audio manager for 2D/isometric kitchen & mobile UI SFX + cozy BGM.
    /// Uses dedicated child sources for wok loop (with low-pass) and dual-source BGM crossfading.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string SfxVolumePrefKey = "GoksU_SfxVolume";
        public const string BgmVolumePrefKey = "GoksU_BgmVolume";

        private const int CooldownPoolCapacity = 32;

        private struct ClipCooldownEntry
        {
            public AudioClip Clip;
            public float LastPlayedTime;
        }

        public static AudioManager Instance { get; private set; }

        [Header("Mixer Routing")]
        [SerializeField] private AudioMixerGroup sfxMixerGroup;
        [SerializeField] private AudioMixerGroup wokMixerGroup;
        [SerializeField] private AudioMixerGroup bgmMixerGroup;

        [Header("Cozy BGM")]
        public AudioClip bgmDay;
        public AudioClip bgmNight;
        [SerializeField, Range(0f, 0.8f)] private float bgmBaseVolume = 0.22f;
        [SerializeField, Range(0.2f, 4f)] private float bgmCrossfadeDuration = 1.6f;
        [SerializeField, Range(0.2f, 1f)] private float bgmDuckScale = 0.65f;
        [SerializeField, Range(0.2f, 2f)] private float bgmSceneCheckInterval = 1.0f;

        [Header("Cooking & Kitchen SFX")]
        public AudioClip wokIgniteWhoosh;
        public AudioClip wokBurnerLoop;
        public AudioClip wokFlareBurst;
        public AudioClip dishReady;
        public AudioClip burnWarning;
        public AudioClip dishBurned;
        public AudioClip prepCombine;
        public AudioClip riceCookerDone;
        public AudioClip storageOpen;
        public AudioClip trashDump;

        [Header("Item, Vitals & Ambience SFX")]
        public AudioClip itemPickup;
        public AudioClip itemPlace;
        public AudioClip eatBite;
        public AudioClip storeOpenClose;
        public AudioClip riceCookerStart;
        public AudioClip footstepSoft;

        [Header("Customer & Economy SFX")]
        public AudioClip customerBell;
        public AudioClip cashRegister;
        public AudioClip customerHappy;
        public AudioClip customerAngry;

        [Header("UI, Edit Mode & Transition SFX")]
        public AudioClip uiClick;
        public AudioClip uiPageFlip;
        public AudioClip uiError;
        public AudioClip upgradeChime;
        public AudioClip editPlace;
        public AudioClip doorTransition;

        [Header("Playback Settings")]
        [SerializeField, Range(0f, 0.1f)] private float pitchJitter = 0.04f;
        [SerializeField, Range(0f, 1f)] private float wokLoopVolume = 0.32f;
        [SerializeField, Range(0.2f, 1f)] private float wokDuckScale = 0.60f;
        [SerializeField, Min(0.1f)] private float wokDuckDuration = 0.40f;
        [SerializeField, Range(0.01f, 0.25f)] private float clipCooldownSeconds = 0.045f;
        [SerializeField, Range(800f, 22000f)] private float wokLowPassCutoff = 6500f;

        private AudioSource _sfxSource;
        private AudioSource _wokLoopSource;
        private AudioLowPassFilter _wokLowPass;
        private AudioSource _bgmSourceA;
        private AudioSource _bgmSourceB;
        private bool _usingBgmA = true;
        private AudioClip _activeBgmClip;
        private float _bgmBlend = 1f;
        private float _bgmMoodScale = 1f;
        private float _bgmDuckFactor = 1f;
        private float _bgmCheckTimer;
        private float _sfxUserVolume = 1f;
        private float _bgmUserVolume = 1f;
        private int _activeWokCount;
        private float _wokDuckTimer;
        private float _wokDuckFactor = 1f;

        private readonly ClipCooldownEntry[] _cooldowns = new ClipCooldownEntry[CooldownPoolCapacity];
        private int _cooldownWriteIndex;

        public float SfxVolume => _sfxUserVolume;
        public float BgmVolume => _bgmUserVolume;

        private float SfxGain => _sfxUserVolume * _sfxUserVolume;
        private float BgmGain => _bgmUserVolume * _bgmUserVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadVolumePrefs();
            EnsureAudioSources();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EvaluateBgmMood(immediate: true);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                Instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _bgmCheckTimer = 0f;
            EvaluateBgmMood(immediate: false);
        }

        private void LoadVolumePrefs()
        {
            _sfxUserVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f));
            _bgmUserVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumePrefKey, 1f));
        }

        public void SetSfxVolume(float normalized01, bool save = true)
        {
            _sfxUserVolume = Mathf.Clamp01(normalized01);
            if (save)
            {
                PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxUserVolume);
                PlayerPrefs.Save();
            }

            if (_wokLoopSource != null && _wokLoopSource.isPlaying)
            {
                _wokLoopSource.volume = wokLoopVolume * _wokDuckFactor * SfxGain;
            }
        }

        public void SetBgmVolume(float normalized01, bool save = true)
        {
            _bgmUserVolume = Mathf.Clamp01(normalized01);
            if (save)
            {
                PlayerPrefs.SetFloat(BgmVolumePrefKey, _bgmUserVolume);
                PlayerPrefs.Save();
            }

            ApplyBgmVolumes();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_wokDuckTimer > 0f)
            {
                _wokDuckTimer = Mathf.Max(0f, _wokDuckTimer - dt);
                _wokDuckFactor = Mathf.MoveTowards(_wokDuckFactor, wokDuckScale, dt * 8f);
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, bgmDuckScale, dt * 6f);
            }
            else
            {
                _wokDuckFactor = Mathf.MoveTowards(_wokDuckFactor, 1f, dt * 3.5f);
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, 1f, dt * 2.2f);
            }

            if (_wokLoopSource != null && _wokLoopSource.isPlaying)
            {
                _wokLoopSource.volume = wokLoopVolume * _wokDuckFactor * SfxGain;
            }

            _bgmCheckTimer -= dt;
            if (_bgmCheckTimer <= 0f)
            {
                _bgmCheckTimer = bgmSceneCheckInterval;
                EvaluateBgmMood(immediate: false);
            }

            if (_bgmBlend < 1f)
            {
                float step = bgmCrossfadeDuration > 0.05f ? dt / bgmCrossfadeDuration : 1f;
                _bgmBlend = Mathf.Min(1f, _bgmBlend + step);
                if (_bgmBlend >= 1f)
                {
                    AudioSource fadingOut = _usingBgmA ? _bgmSourceB : _bgmSourceA;
                    if (fadingOut != null && fadingOut.isPlaying)
                    {
                        fadingOut.Stop();
                    }
                }
            }

            ApplyBgmVolumes();
        }

        private void EvaluateBgmMood(bool immediate)
        {
            if (bgmDay == null && bgmNight == null) return;

            float hour = 10f;
            if (GameSessionManager.Instance != null && GameSessionManager.Instance.CurrentData != null)
            {
                float m = GameSessionManager.Instance.CurrentData.currentTimeMinutes % 1440f;
                if (m < 0f) m += 1440f;
                hour = m / 60f;
            }

            bool isNight = hour >= 18.5f || hour < 5.0f;
            AudioClip desiredClip = isNight
                ? (bgmNight != null ? bgmNight : bgmDay)
                : (bgmDay != null ? bgmDay : bgmNight);

            string sceneName = SceneManager.GetActiveScene().name;
            bool isTown = sceneName.IndexOf("Town", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isKosan = sceneName.IndexOf("Kosan", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isKosan)
            {
                _bgmMoodScale = 0.85f;
            }
            else if (isTown)
            {
                _bgmMoodScale = isNight ? 0.88f : 0.96f;
            }
            else
            {
                _bgmMoodScale = isNight ? 0.92f : 1.0f;
            }

            if (desiredClip == null) return;

            EnsureAudioSources();
            if (_activeBgmClip == desiredClip)
            {
                AudioSource active = _usingBgmA ? _bgmSourceA : _bgmSourceB;
                if (active != null && !active.isPlaying)
                {
                    active.Play();
                }
                return;
            }

            _activeBgmClip = desiredClip;
            if (immediate || (_bgmSourceA != null && !_bgmSourceA.isPlaying && _bgmSourceB != null && !_bgmSourceB.isPlaying))
            {
                _usingBgmA = true;
                _bgmBlend = 1f;
                if (_bgmSourceB != null && _bgmSourceB.isPlaying) _bgmSourceB.Stop();
                if (_bgmSourceA != null)
                {
                    _bgmSourceA.clip = desiredClip;
                    _bgmSourceA.volume = TargetBgmVolume();
                    _bgmSourceA.Play();
                }
                return;
            }

            _usingBgmA = !_usingBgmA;
            _bgmBlend = 0f;
            AudioSource incoming = _usingBgmA ? _bgmSourceA : _bgmSourceB;
            if (incoming != null)
            {
                incoming.clip = desiredClip;
                incoming.volume = 0f;
                incoming.Play();
            }
        }

        private float TargetBgmVolume()
        {
            return bgmBaseVolume * _bgmMoodScale * _bgmDuckFactor * BgmGain;
        }

        private void ApplyBgmVolumes()
        {
            float target = TargetBgmVolume();
            float fadeIn = _bgmBlend;
            float fadeOut = 1f - _bgmBlend;

            if (_bgmSourceA != null && _bgmSourceA.isPlaying)
            {
                _bgmSourceA.volume = target * (_usingBgmA ? fadeIn : fadeOut);
            }
            if (_bgmSourceB != null && _bgmSourceB.isPlaying)
            {
                _bgmSourceB.volume = target * (_usingBgmA ? fadeOut : fadeIn);
            }
        }

        private void EnsureAudioSources()
        {
            if (_sfxSource == null)
            {
                _sfxSource = GetComponent<AudioSource>();
                if (_sfxSource == null)
                {
                    _sfxSource = gameObject.AddComponent<AudioSource>();
                }
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
                _sfxSource.spatialBlend = 0f;
                _sfxSource.outputAudioMixerGroup = sfxMixerGroup;
            }

            if (_wokLoopSource == null)
            {
                Transform wokChild = transform.Find("WokLoopSource");
                if (wokChild == null)
                {
                    GameObject childGo = new GameObject("WokLoopSource");
                    childGo.transform.SetParent(transform, false);
                    wokChild = childGo.transform;
                }

                _wokLoopSource = wokChild.GetComponent<AudioSource>();
                if (_wokLoopSource == null)
                {
                    _wokLoopSource = wokChild.gameObject.AddComponent<AudioSource>();
                }
                _wokLoopSource.playOnAwake = false;
                _wokLoopSource.loop = true;
                _wokLoopSource.spatialBlend = 0f;
                _wokLoopSource.volume = wokLoopVolume;
                _wokLoopSource.outputAudioMixerGroup = wokMixerGroup != null ? wokMixerGroup : sfxMixerGroup;

                _wokLowPass = wokChild.GetComponent<AudioLowPassFilter>();
                if (_wokLowPass == null)
                {
                    _wokLowPass = wokChild.gameObject.AddComponent<AudioLowPassFilter>();
                }
                _wokLowPass.cutoffFrequency = wokLowPassCutoff;
                _wokLowPass.lowpassResonanceQ = 0.8f;
            }

            if (_bgmSourceA == null)
            {
                _bgmSourceA = GetOrCreateChildSource("BgmSourceA", bgmMixerGroup);
            }

            if (_bgmSourceB == null)
            {
                _bgmSourceB = GetOrCreateChildSource("BgmSourceB", bgmMixerGroup);
            }
        }

        private AudioSource GetOrCreateChildSource(string childName, AudioMixerGroup mixerGroup)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                GameObject childGo = new GameObject(childName);
                childGo.transform.SetParent(transform, false);
                child = childGo.transform;
            }

            AudioSource src = child.GetComponent<AudioSource>();
            if (src == null)
            {
                src = child.gameObject.AddComponent<AudioSource>();
            }
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.outputAudioMixerGroup = mixerGroup;
            return src;
        }

        public void ApplyMixerRouting(AudioMixerGroup sfxGroup, AudioMixerGroup wokGroup = null, AudioMixerGroup bgmGroup = null)
        {
            sfxMixerGroup = sfxGroup;
            wokMixerGroup = wokGroup;
            if (bgmGroup != null) bgmMixerGroup = bgmGroup;
            if (_sfxSource != null) _sfxSource.outputAudioMixerGroup = sfxMixerGroup;
            if (_wokLoopSource != null) _wokLoopSource.outputAudioMixerGroup = wokMixerGroup != null ? wokMixerGroup : sfxMixerGroup;
            if (_bgmSourceA != null) _bgmSourceA.outputAudioMixerGroup = bgmMixerGroup;
            if (_bgmSourceB != null) _bgmSourceB.outputAudioMixerGroup = bgmMixerGroup;
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null) return;
            float gain = SfxGain;
            if (gain <= 0.0001f) return;
            if (!TryConsumeCooldown(clip)) return;

            EnsureAudioSources();
            MaybeDuckWok(clip);
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * gain);
        }

        /// <summary>
        /// Plays an SFX with ascending combo pitch (+0.05 per step, max +0.30).
        /// </summary>
        public void PlayComboSfx(AudioClip clip, int comboStep, float volumeScale = 1f)
        {
            if (clip == null) return;
            float gain = SfxGain;
            if (gain <= 0.0001f) return;
            if (!TryConsumeCooldown(clip)) return;

            EnsureAudioSources();
            MaybeDuckWok(clip);
            float stepBoost = Mathf.Min(0.30f, Mathf.Max(0, comboStep) * 0.05f);
            _sfxSource.pitch = 1f + stepBoost + Random.Range(-0.01f, 0.01f);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * gain);
        }

        private bool TryConsumeCooldown(AudioClip clip)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                if (ReferenceEquals(_cooldowns[i].Clip, clip))
                {
                    if (now - _cooldowns[i].LastPlayedTime < clipCooldownSeconds)
                    {
                        return false;
                    }

                    _cooldowns[i].LastPlayedTime = now;
                    return true;
                }
            }

            // Fill an empty slot first before overwriting round-robin
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                if (_cooldowns[i].Clip == null)
                {
                    _cooldowns[i].Clip = clip;
                    _cooldowns[i].LastPlayedTime = now;
                    return true;
                }
            }

            _cooldowns[_cooldownWriteIndex].Clip = clip;
            _cooldowns[_cooldownWriteIndex].LastPlayedTime = now;
            _cooldownWriteIndex = (_cooldownWriteIndex + 1) % _cooldowns.Length;
            return true;
        }

        private void MaybeDuckWok(AudioClip clip)
        {
            if (clip == dishReady || clip == cashRegister || clip == upgradeChime || clip == burnWarning)
            {
                _wokDuckTimer = Mathf.Max(_wokDuckTimer, wokDuckDuration);
            }
        }

        public void StartWokCookingAudio()
        {
            EnsureAudioSources();
            _activeWokCount++;
            PlaySfx(wokIgniteWhoosh, 0.85f);

            if (wokBurnerLoop != null && !_wokLoopSource.isPlaying)
            {
                _wokLoopSource.clip = wokBurnerLoop;
                _wokLoopSource.volume = wokLoopVolume * _wokDuckFactor * SfxGain;
                _wokLoopSource.Play();
            }
        }

        public void StopWokCookingAudio()
        {
            if (_activeWokCount > 0)
            {
                _activeWokCount--;
            }

            if (_activeWokCount <= 0)
            {
                _activeWokCount = 0;
                if (_wokLoopSource != null && _wokLoopSource.isPlaying)
                {
                    _wokLoopSource.Stop();
                }
            }
        }
    }
}
