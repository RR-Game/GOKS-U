using UnityEngine;
using UnityEngine.Audio;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Singleton persistent audio manager for 2D/isometric kitchen & mobile UI SFX.
    /// Uses 2 AudioSources: one for one-shot SFX with subtle pitch jitter, and one for
    /// the continuous wok burner loop managed via reference counter (supports 2 stoves).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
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
        [SerializeField, Range(0f, 1f)] private float wokLoopVolume = 0.55f;

        private AudioSource _sfxSource;
        private AudioSource _wokLoopSource;
        private int _activeWokCount;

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

        private void EnsureAudioSources()
        {
            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
                _sfxSource.spatialBlend = 0f;
                _sfxSource.outputAudioMixerGroup = sfxMixerGroup;
            }

            if (_wokLoopSource == null)
            {
                _wokLoopSource = gameObject.AddComponent<AudioSource>();
                _wokLoopSource.playOnAwake = false;
                _wokLoopSource.loop = true;
                _wokLoopSource.spatialBlend = 0f;
                _wokLoopSource.volume = wokLoopVolume;
                _wokLoopSource.outputAudioMixerGroup = wokMixerGroup != null ? wokMixerGroup : sfxMixerGroup;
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
            EnsureAudioSources();
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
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
