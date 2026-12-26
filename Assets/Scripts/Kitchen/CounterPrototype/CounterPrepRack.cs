using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Holds up to 2 temporarily staged cooked dishes on the counter PrepRack.
    /// </summary>
    public class CounterPrepRack : MonoBehaviour
    {
        public Transform[] slotAnchors = new Transform[2];
        public Text[] slotLabels = new Text[2];
        public GameObject[] slotBadges = new GameObject[2];
        public Renderer highlightRingRenderer;

        private readonly RecipeDefinition[] _slots = new RecipeDefinition[2];
        private readonly GameObject[] _visuals = new GameObject[2];
        private int _selectedSlotIndex = -1;
        private MaterialPropertyBlock _ringBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public int SelectedSlotIndex => _selectedSlotIndex;
        public bool HasAnyDish => _slots[0] != null || _slots[1] != null;

        public bool HasEmptySlot() => _slots[0] == null || _slots[1] == null;

        public int StoreDish(RecipeDefinition recipe)
        {
            if (recipe == null) return -1;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null)
                {
                    _slots[i] = recipe;
                    SpawnVisual(i, recipe);
                    RefreshUI();
                    return i;
                }
            }
            return -1;
        }

        public RecipeDefinition PeekSlot(int index)
        {
            if (index < 0 || index >= _slots.Length) return null;
            return _slots[index];
        }

        public int GetFirstOccupiedSlot()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) return i;
            }
            return -1;
        }

        public int GetNextOccupiedSlot(int afterIndex)
        {
            for (int offset = 1; offset <= _slots.Length; offset++)
            {
                int idx = (afterIndex + offset) % _slots.Length;
                if (_slots[idx] != null) return idx;
            }
            return -1;
        }

        public RecipeDefinition TakeSlot(int index)
        {
            if (index < 0 || index >= _slots.Length || _slots[index] == null) return null;
            RecipeDefinition r = _slots[index];
            _slots[index] = null;
            if (_visuals[index] != null)
            {
                Destroy(_visuals[index]);
                _visuals[index] = null;
            }
            if (_selectedSlotIndex == index) _selectedSlotIndex = -1;
            RefreshUI();
            return r;
        }

        public void SetSelectedSlot(int index)
        {
            _selectedSlotIndex = (index >= 0 && index < _slots.Length && _slots[index] != null) ? index : -1;
            RefreshUI();
        }

        public void ClearAll()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = null;
                if (_visuals[i] != null)
                {
                    Destroy(_visuals[i]);
                    _visuals[i] = null;
                }
            }
            _selectedSlotIndex = -1;
            RefreshUI();
        }

        private void SpawnVisual(int idx, RecipeDefinition recipe)
        {
            if (_visuals[idx] != null) Destroy(_visuals[idx]);
            if (slotAnchors == null || idx >= slotAnchors.Length || slotAnchors[idx] == null) return;

            if (recipe.CookedDishPrefab != null)
            {
                _visuals[idx] = Instantiate(recipe.CookedDishPrefab, slotAnchors[idx]);
                _visuals[idx].transform.localPosition = Vector3.zero;
                _visuals[idx].transform.localRotation = Quaternion.identity;
                _visuals[idx].transform.localScale = Vector3.one * 0.72f;
                foreach (Collider c in _visuals[idx].GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            else
            {
                GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.transform.SetParent(slotAnchors[idx], false);
                disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                disc.transform.localScale = new Vector3(0.28f, 0.03f, 0.28f);
                Destroy(disc.GetComponent<Collider>());
                disc.GetComponent<Renderer>().material.color = recipe.DishColor;
                _visuals[idx] = disc;
            }
        }

        public void RefreshUI()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                bool has = _slots[i] != null;
                if (slotBadges != null && i < slotBadges.Length && slotBadges[i] != null)
                {
                    slotBadges[i].SetActive(has);
                }
                if (slotLabels != null && i < slotLabels.Length && slotLabels[i] != null && has)
                {
                    bool sel = _selectedSlotIndex == i;
                    slotLabels[i].text = sel
                        ? $"<b>[DIPILIH]</b>\n{_slots[i].DisplayName}"
                        : _slots[i].DisplayName;
                }
            }

            if (highlightRingRenderer != null)
            {
                if (_ringBlock == null) _ringBlock = new MaterialPropertyBlock();
                Color col = _selectedSlotIndex >= 0
                    ? new Color(1.00f, 0.84f, 0.22f, 0.90f)
                    : (HasAnyDish ? new Color(0.32f, 0.86f, 0.48f, 0.60f) : new Color(1f, 1f, 1f, 0.14f));
                highlightRingRenderer.GetPropertyBlock(_ringBlock);
                _ringBlock.SetColor(BaseColorId, col);
                _ringBlock.SetColor(ColorId, col);
                highlightRingRenderer.SetPropertyBlock(_ringBlock);
            }
        }
    }
}
