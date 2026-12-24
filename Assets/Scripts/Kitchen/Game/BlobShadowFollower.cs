using UnityEngine;
using UnityEngine.Rendering;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Attaches a lightweight unlit radial contact/blob shadow quad beneath a character's feet
    /// (zero real-time shadow cost for 60 FPS Android).
    /// </summary>
    [DisallowMultipleComponent]
    public class BlobShadowFollower : MonoBehaviour
    {
        private const string PrefabResourcePath = "Prefabs/BlobShadow";
        private static GameObject _cachedPrefab;

        [SerializeField] private float diameter = 0.92f;
        [SerializeField] private float groundOffsetY = 0.025f;

        private Transform _shadowInstance;

        public static BlobShadowFollower AttachIfMissing(Transform owner, float shadowDiameter = 0.92f, float offsetY = 0.025f)
        {
            if (owner == null) return null;

            BlobShadowFollower existing = owner.GetComponent<BlobShadowFollower>();
            if (existing != null)
            {
                existing.EnsureShadow();
                return existing;
            }

            BlobShadowFollower added = owner.gameObject.AddComponent<BlobShadowFollower>();
            added.diameter = shadowDiameter;
            added.groundOffsetY = offsetY;
            added.EnsureShadow();
            return added;
        }

        private void Awake()
        {
            EnsureShadow();
        }

        private void OnEnable()
        {
            EnsureShadow();
            if (_shadowInstance != null) _shadowInstance.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (_shadowInstance != null) _shadowInstance.gameObject.SetActive(false);
        }

        public void EnsureShadow()
        {
            if (_shadowInstance != null) return;

            Transform existingChild = transform.Find("BlobShadow");
            if (existingChild != null)
            {
                _shadowInstance = existingChild;
                ApplyTransform();
                return;
            }

            if (_cachedPrefab == null)
            {
                _cachedPrefab = Resources.Load<GameObject>(PrefabResourcePath);
            }

            if (_cachedPrefab != null)
            {
                GameObject go = Instantiate(_cachedPrefab, transform);
                go.name = "BlobShadow";
                _shadowInstance = go.transform;
                ApplyTransform();
                return;
            }

            // Lightweight procedural fallback if prefab not found
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BlobShadow";
            Collider col = quad.GetComponent<Collider>();
            if (col != null) Destroy(col);
            quad.transform.SetParent(transform, false);

            Renderer r = quad.GetComponent<Renderer>();
            if (r != null)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
                if (sh != null)
                {
                    Material m = new Material(sh);
                    m.color = new Color(0.14f, 0.09f, 0.06f, 0.34f);
                    r.sharedMaterial = m;
                }
            }

            _shadowInstance = quad.transform;
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            if (_shadowInstance == null) return;
            _shadowInstance.localPosition = new Vector3(0f, groundOffsetY, 0f);
            _shadowInstance.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _shadowInstance.localScale = new Vector3(diameter, diameter, 1f);
        }
    }
}
