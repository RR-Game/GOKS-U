using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IsometricMobile
{
    /// <summary>
    /// Membuat bangunan / objek penghalang di antara kamera dan player menjadi tembus pandang secara halus
    /// (gaya Project Zomboid). Aman untuk Unity 6 URP + Texture Atlas: saat kembali solid, material
    /// dikembalikan ke sharedMaterials Opaque asli agar SRP Batcher & Static Batching Android tetap optimal.
    /// Pasang komponen ini di Main Camera (bersama IsometricCameraFollow).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsometricOcclusionFader : MonoBehaviour
    {
        [Header("Target Player")]
        [Tooltip("Kosongkan agar otomatis mencari IsometricCharacterController di scene.")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetChestOffset = new Vector3(0f, 0.95f, 0f);

        [Header("Deteksi Penghalang (Orthographic-Safe)")]
        [Tooltip("Pilih Layer bangunan/pohon/prop penghalang (misal layer 'Building' atau 'Occluder'). Jangan centang Default/Ground/Player.")]
        [SerializeField] private LayerMask occluderLayers = ~0;
        [SerializeField, Min(0.1f)] private float castRadius = 0.45f;
        [SerializeField, Min(5f)] private float castDistance = 40f;
        [Tooltip("Jarak toleransi di depan player agar objek tepat di belakang player tidak ikut memudar.")]
        [SerializeField, Min(0f)] private float stopBeforeTargetOffset = 0.35f;
        [SerializeField] private bool fadeEntireRootHierarchy = false;

        [Header("Efek Transparansi (Gaya Project Zomboid)")]
        [SerializeField, Range(0.05f, 0.8f)] private float fadedAlpha = 0.25f;
        [SerializeField, Min(1f)] private float fadeSpeed = 10f;
        [Tooltip("Matikan bayangan saat objek sedang transparan agar bayangan tidak terlihat aneh.")]
        [SerializeField] private bool disableShadowsWhileFaded = false;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int AlphaClipId = Shader.PropertyToID("_AlphaClip");

        private class FadedEntry
        {
            public Renderer Renderer;
            public Material[] OriginalSharedMaterials;
            public Material[] TransparentMaterials;
            public Color[] OriginalColors;
            public ShadowCastingMode OriginalShadowMode;
            public float CurrentAlpha = 1f;
            public bool IsUsingTransparent;
        }

        private readonly Dictionary<Renderer, FadedEntry> _entries = new Dictionary<Renderer, FadedEntry>();
        private readonly HashSet<Renderer> _currentlyHit = new HashSet<Renderer>();
        private readonly List<Renderer> _toRemove = new List<Renderer>();
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[32];

        private void Start()
        {
            ResolveTargetIfNeeded();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ResolveTargetIfNeeded();
                if (target == null) return;
            }

            DetectOccluders();
            UpdateFadeTransitions();
        }

        private void OnDestroy()
        {
            // Bersihkan material instance agar tidak terjadi memory leak saat pindah scene
            foreach (FadedEntry entry in _entries.Values)
            {
                if (entry.Renderer != null && entry.IsUsingTransparent)
                {
                    entry.Renderer.sharedMaterials = entry.OriginalSharedMaterials;
                    entry.Renderer.shadowCastingMode = entry.OriginalShadowMode;
                }

                if (entry.TransparentMaterials != null)
                {
                    for (int i = 0; i < entry.TransparentMaterials.Length; i++)
                    {
                        if (entry.TransparentMaterials[i] != null)
                        {
                            Destroy(entry.TransparentMaterials[i]);
                        }
                    }
                }
            }
            _entries.Clear();
        }

        public void SetTarget(Transform playerTransform)
        {
            target = playerTransform;
        }

        private float _targetRetryTimer;

        private void ResolveTargetIfNeeded()
        {
            if (target != null) return;
            if (IsometricMobile.Kitchen.PersistentPlayer.Instance != null)
            {
                target = IsometricMobile.Kitchen.PersistentPlayer.Instance.transform;
                return;
            }
            _targetRetryTimer -= Time.unscaledDeltaTime;
            if (_targetRetryTimer > 0f) return;
            _targetRetryTimer = 0.75f;
            IsometricCharacterController ctrl = FindAnyObjectByType<IsometricCharacterController>();
            if (ctrl != null)
            {
                target = ctrl.transform;
            }
        }

        private void DetectOccluders()
        {
            _currentlyHit.Clear();

            Vector3 focusPoint = target.position + targetChestOffset;
            Vector3 forward = transform.forward;
            // Untuk kamera Orthographic, ray WAJIB sejajar transform.forward agar akurat di seluruh layar
            Vector3 origin = focusPoint - forward * castDistance;
            float maxDist = Mathf.Max(0.1f, castDistance - stopBeforeTargetOffset);

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                castRadius,
                forward,
                _hitBuffer,
                maxDist,
                occluderLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i].collider;
                if (col == null) continue;
                if (col.transform == target || col.transform.IsChildOf(target)) continue;

                if (fadeEntireRootHierarchy)
                {
                    Transform root = col.transform.root;
                    Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        RegisterHitRenderer(renderers[r]);
                    }
                }
                else
                {
                    Renderer[] renderers = col.GetComponentsInChildren<Renderer>(false);
                    if (renderers.Length == 0)
                    {
                        Renderer parentRenderer = col.GetComponentInParent<Renderer>();
                        if (parentRenderer != null)
                        {
                            RegisterHitRenderer(parentRenderer);
                        }
                    }
                    else
                    {
                        for (int r = 0; r < renderers.Length; r++)
                        {
                            RegisterHitRenderer(renderers[r]);
                        }
                    }
                }
            }
        }

        private void RegisterHitRenderer(Renderer rend)
        {
            if (rend == null || !rend.enabled) return;
            _currentlyHit.Add(rend);

            if (!_entries.ContainsKey(rend))
            {
                _entries[rend] = CreateEntry(rend);
            }
        }

        private void UpdateFadeTransitions()
        {
            _toRemove.Clear();
            float step = fadeSpeed * Time.deltaTime;

            foreach (KeyValuePair<Renderer, FadedEntry> kvp in _entries)
            {
                Renderer rend = kvp.Key;
                FadedEntry entry = kvp.Value;

                if (rend == null)
                {
                    _toRemove.Add(rend);
                    continue;
                }

                bool isBlocked = _currentlyHit.Contains(rend);
                float desiredAlpha = isBlocked ? fadedAlpha : 1f;
                entry.CurrentAlpha = Mathf.MoveTowards(entry.CurrentAlpha, desiredAlpha, step);

                if (entry.CurrentAlpha < 0.995f)
                {
                    if (!entry.IsUsingTransparent)
                    {
                        rend.sharedMaterials = entry.TransparentMaterials;
                        if (disableShadowsWhileFaded)
                        {
                            rend.shadowCastingMode = ShadowCastingMode.Off;
                        }
                        entry.IsUsingTransparent = true;
                    }

                    ApplyAlpha(entry, entry.CurrentAlpha);
                }
                else
                {
                    // Kembali 100% solid -> pulihkan sharedMaterials Opaque asli (optimal untuk Android!)
                    if (entry.IsUsingTransparent)
                    {
                        rend.sharedMaterials = entry.OriginalSharedMaterials;
                        rend.shadowCastingMode = entry.OriginalShadowMode;
                        entry.IsUsingTransparent = false;
                    }
                }
            }

            for (int i = 0; i < _toRemove.Count; i++)
            {
                _entries.Remove(_toRemove[i]);
            }
        }

        private static FadedEntry CreateEntry(Renderer rend)
        {
            Material[] shared = rend.sharedMaterials;
            Material[] transparent = new Material[shared.Length];
            Color[] colors = new Color[shared.Length];

            for (int i = 0; i < shared.Length; i++)
            {
                Material src = shared[i];
                if (src == null)
                {
                    colors[i] = Color.white;
                    continue;
                }

                Material clone = new Material(src);
                ConfigureUrpTransparent(clone);
                transparent[i] = clone;
                colors[i] = GetMaterialColor(src);
            }

            return new FadedEntry
            {
                Renderer = rend,
                OriginalSharedMaterials = shared,
                TransparentMaterials = transparent,
                OriginalColors = colors,
                OriginalShadowMode = rend.shadowCastingMode,
                CurrentAlpha = 1f,
                IsUsingTransparent = false
            };
        }

        private static void ConfigureUrpTransparent(Material mat)
        {
            // Konfigurasi resmi URP Lit & URP Simple Lit ke mode Transparent
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 0);
            if (mat.HasProperty(AlphaClipId)) mat.SetFloat(AlphaClipId, 0f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        private static Color GetMaterialColor(Material mat)
        {
            if (mat.HasProperty(BaseColorId)) return mat.GetColor(BaseColorId);
            if (mat.HasProperty(ColorId)) return mat.GetColor(ColorId);
            return Color.white;
        }

        private static void ApplyAlpha(FadedEntry entry, float alpha)
        {
            for (int i = 0; i < entry.TransparentMaterials.Length; i++)
            {
                Material mat = entry.TransparentMaterials[i];
                if (mat == null) continue;

                Color c = entry.OriginalColors[i];
                c.a = alpha;

                if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
                else if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, c);
            }
        }
    }
}