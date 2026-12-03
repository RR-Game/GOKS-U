using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Applies a lightweight highlight tint and optional indicator ring when targeted by the player.
    /// Uses MaterialPropertyBlock to avoid runtime material instantiation.
    /// </summary>
    public class StationHighlightVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] targetRenderers;
        [SerializeField] private GameObject selectionRing;
        [SerializeField] private Color highlightEmission = new Color(0.35f, 0.32f, 0.10f);

        private MaterialPropertyBlock _propBlock;
        private bool _isHighlighted;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                targetRenderers = GetComponentsInChildren<Renderer>();
            }

            SetHighlighted(false);
        }

        public void Configure(Renderer[] renderers, GameObject ring = null)
        {
            targetRenderers = renderers;
            selectionRing = ring;
            if (_propBlock == null)
            {
                _propBlock = new MaterialPropertyBlock();
            }

            SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            _isHighlighted = highlighted;
            if (selectionRing != null)
            {
                selectionRing.SetActive(highlighted);
            }

            if (targetRenderers == null)
            {
                return;
            }

            if (_propBlock == null)
            {
                _propBlock = new MaterialPropertyBlock();
            }

            Color emission = _isHighlighted ? highlightEmission : Color.black;
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer r = targetRenderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(EmissionColorId, emission);
                r.SetPropertyBlock(_propBlock);
            }
        }
    }
}
