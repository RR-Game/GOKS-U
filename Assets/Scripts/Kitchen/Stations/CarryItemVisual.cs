using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Shared visual display for a KitchenItemInstance in player hands or on a station.
    /// </summary>
    public class CarryItemVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Renderer itemRenderer;
        [SerializeField] private GameObject plateVisual;

        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            Refresh(null);
        }

        public void Configure(GameObject root, Renderer foodRenderer, GameObject plate = null)
        {
            visualRoot = root;
            itemRenderer = foodRenderer;
            plateVisual = plate;
            if (_propBlock == null)
            {
                _propBlock = new MaterialPropertyBlock();
            }

            Refresh(null);
        }

        public void Refresh(KitchenItemInstance item)
        {
            bool visible = item != null;
            if (visualRoot != null)
            {
                visualRoot.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (plateVisual != null)
            {
                plateVisual.SetActive(item.State != KitchenItemState.Raw);
            }

            if (itemRenderer != null)
            {
                if (_propBlock == null)
                {
                    _propBlock = new MaterialPropertyBlock();
                }

                Color c = item.DisplayColor;
                itemRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorId, c);
                _propBlock.SetColor(ColorId, c);
                itemRenderer.SetPropertyBlock(_propBlock);
            }
        }
    }
}
