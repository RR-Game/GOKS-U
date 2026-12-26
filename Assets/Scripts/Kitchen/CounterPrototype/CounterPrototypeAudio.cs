using UnityEngine;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Lightweight audio controller for KiosCounterPrototype.
    /// Plays looping BGM_Cozy_Day, controllable wok burner loop, and pooled SFX with slight pitch variation.
    /// </summary>
    public class CounterPrototypeAudio : MonoBehaviour
    {
        [Header("BGM & Loops")]
        public AudioClip bgmCozyDay;
        [Range(0f, 1f)] public float bgmVolume = 0.22f;
        public AudioClip wokBurnerLoop;
        [Range(0f, 1f)] public float burnerVolume = 0.24f;

        [Header("SFX Clips")]
        public AudioClip itemPickup;
        public AudioClip prepCombine;
        public AudioClip wokIgniteWhoosh;
        public AudioClip dishReady;
        public AudioClip cashRegister;
        public AudioClip customerHappy;
        public AudioClip customerBell;
        public AudioClip trashDump;
        public AudioClip riceCookerStart;
        public AudioClip riceCookerDone;
        public AudioClip uiClick;
        public AudioClip uiError;

        private AudioSource _bgmSource;
        private AudioSource _burnerSource;
        private AudioSource[] _sfxPool;
        private int _poolCursor;

        private void Awake()
        {
            _bgmSource = CreateChildSource("BGM_Source", true, bgmVolume);
            _burnerSource = CreateChildSource("Burner_Loop_Source", true, burnerVolume);

            // Small fixed pool (3 channels) for zero-allocation overlapping one-shots
            _sfxPool = new AudioSource[3];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                _sfxPool[i] = CreateChildSource($"SFX_Pool_{i}", false, 0.72f);
            }
        }

        private void Start()
        {
            if (bgmCozyDay != null && _bgmSource != null)
            {
                _bgmSource.clip = bgmCozyDay;
                _bgmSource.volume = bgmVolume;
                _bgmSource.loop = true;
                _bgmSource.Play();
            }
        }

        private void OnDisable()
        {
            StopBurnerLoop();
        }

        private AudioSource CreateChildSource(string name, bool loop, float volume)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D UI/counter mix
            src.loop = loop;
            src.volume = volume;
            return src;
        }

        public void SetBurnerLoopActive(bool active)
        {
            if (_burnerSource == null) return;
            if (active)
            {
                if (wokBurnerLoop != null && !_burnerSource.isPlaying)
                {
                    _burnerSource.clip = wokBurnerLoop;
                    _burnerSource.volume = burnerVolume;
                    _burnerSource.Play();
                }
            }
            else
            {
                StopBurnerLoop();
            }
        }

        public void StopBurnerLoop()
        {
            if (_burnerSource != null && _burnerSource.isPlaying)
            {
                _burnerSource.Stop();
            }
        }

        public void PlayIngredientAdd(bool isFirstIngredient)
        {
            AudioClip clip = isFirstIngredient ? itemPickup : (prepCombine != null ? prepCombine : itemPickup);
            PlayOneShot(clip, 0.72f, Random.Range(0.95f, 1.12f));
        }

        public void PlayRecipeMatched() => PlayOneShot(prepCombine != null ? prepCombine : itemPickup, 0.78f, 1.10f);
        public void PlayCookStart() => PlayOneShot(wokIgniteWhoosh, 0.80f, Random.Range(0.97f, 1.05f));
        public void PlayDishReady() => PlayOneShot(dishReady, 0.82f, 1.0f);

        public void PlayServeSuccess()
        {
            PlayOneShot(cashRegister, 0.78f, Random.Range(0.98f, 1.04f));
            PlayOneShot(customerHappy, 0.68f, Random.Range(0.96f, 1.08f));
        }

        public void PlayCustomerArrived() => PlayOneShot(customerBell, 0.56f, Random.Range(0.97f, 1.05f));
        public void PlayRiceStart() => PlayOneShot(riceCookerStart, 0.70f, 1.0f);
        public void PlayRiceDone() => PlayOneShot(riceCookerDone, 0.76f, 1.0f);
        public void PlayTrash() => PlayOneShot(trashDump, 0.74f, Random.Range(0.94f, 1.06f));
        public void PlayClick() => PlayOneShot(uiClick, 0.55f, Random.Range(0.97f, 1.05f));
        public void PlayError() => PlayOneShot(uiError, 0.68f, 1.0f);

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0) return;
            AudioSource src = _sfxPool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _sfxPool.Length;
            src.pitch = pitch;
            src.volume = volume;
            src.PlayOneShot(clip, 1f);
        }
    }
}
