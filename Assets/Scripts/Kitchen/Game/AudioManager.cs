using UnityEngine;
using UnityEngine.Audio;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Singleton persistent audio manager for 2D/isometric kitchen & mobile UI SFX.
    /// Uses 2 AudioSources: one for one-shot SFX with subtle pitch jitter + per-clip cooldown,
    /// and one dedicated child source with AudioLowPassFilter for the warm wok burner loop.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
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
        private int _activeWokCount;
        private float _wokDuckTimer;
        private float _wokDuckFactor = 1f;

        private readonly ClipCooldownEntry[] _cooldowns = new ClipCooldownEntry[CooldownPoolCapacity];
        private int _cooldownWriteIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureAudioSources();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_wokLoopSource == null || !_wokLoopSource.isPlaying)
            {
                _wokDuckFactor = 1f;
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (_wokDuckTimer > 0f)
            {
                _wokDuckTimer = Mathf.Max(0f, _wokDuckTimer - dt);
                _wokDuckFactor = Mathf.MoveTowards(_wokDuckFactor, wokDuckScale, dt * 8f);
            }
            else
            {
                _wokDuckFactor = Mathf.MoveTowards(_wokDuckFactor, 1f, dt * 3.5f);
            }

            _wokLoopSource.volume = wokLoopVolume * _wokDuckFactor;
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
        }

        public void ApplyMixerRouting(AudioMixerGroup sfxGroup, AudioMixerGroup wokGroup = null)
        {
            sfxMixerGroup = sfxGroup;
            wokMixerGroup = wokGroup;
            if (_sfxSource != null) _sfxSource.outputAudioMixerGroup = sfxMixerGroup;
            if (_wokLoopSource != null) _wokLoopSource.outputAudioMixerGroup = wokMixerGroup != null ? wokMixerGroup : sfxMixerGroup;
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null) return;
            if (!TryConsumeCooldown(clip)) return;

            EnsureAudioSources();
            MaybeDuckWok(clip);
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Plays an SFX with ascending combo pitch (+0.05 per step, max +0.30).
        /// </summary>
        public void PlayComboSfx(AudioClip clip, int comboStep, float volumeScale = 1f)
        {
            if (clip == null) return;
            if (!TryConsumeCooldown(clip)) return;

            EnsureAudioSources();
            MaybeDuckWok(clip);
            float stepBoost = Mathf.Min(0.30f, Mathf.Max(0, comboStep) * 0.05f);
            _sfxSource.pitch = 1f + stepBoost + Random.Range(-0.01f, 0.01f);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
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
                _wokLoopSource.volume = wokLoopVolume;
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
