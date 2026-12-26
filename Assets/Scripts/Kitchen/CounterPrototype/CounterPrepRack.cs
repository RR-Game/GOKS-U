using System;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Holds up to 2 staged cooked dishes on the PrepRack with icon badges and direct 1-tap auto-serve.
    /// </summary>
    public class CounterPrepRack : MonoBehaviour
    {
        public Transform[] slotAnchors = new Transform[2];
        public GameObject[] slotBadges = new GameObject[2];
        public Image[] slotIcons = new Image[2];
        public Text[] slotLabels = new Text[2];
        public Button[] slotButtons = new Button[2];
        public Renderer highlightRingRenderer;
        public Transform visualPivot;

        private readonly RecipeDefinition[] _slots = new RecipeDefinition[2];
        private readonly GameObject[] _visuals = new GameObject[2];
        private int _selectedSlotIndex = -1;
        private MaterialPropertyBlock _ringBlock;
        private Vector3 _basePivotScale = Vector3.one;
        private float _punchTimer;
        private const float PunchDuration = 0.14f;
        private Camera _cachedCam;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public int SelectedSlotIndex => _selectedSlotIndex;
        public bool HasAnyDish => _slots[0] != null || _slots[1] != null;
        public bool HasEmptySlot() => _slots[0] == null || _slots[1] == null;

        public void Initialize(Camera cam, Action<int> onSlotTapped)
        {
            _cachedCam = cam;
            if (visualPivot != null) _basePivotScale = visualPivot.localScale;
            if (slotButtons != null)
            {
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    if (slotButtons[i] == null) continue;
                    int idx = i;
                    slotButtons[i].onClick.RemoveAllListeners();
                    slotButtons[i].onClick.AddListener(() => onSlotTapped?.Invoke(idx));
                }
            }
            ClearAll();
        }

        private void Update()
        {
            if (_punchTimer > 0f && visualPivot != null)
            {
                _punchTimer -= Time.deltaTime;
                visualPivot.localScale = Vector3.Lerp(visualPivot.localScale, _basePivotScale, Mathf.Clamp01(Time.deltaTime * 18f));
                if (_punchTimer <= 0f) visualPivot.localScale = _basePivotScale;
            }
        }

        private void LateUpdate()
        {
            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam == null || slotBadges == null) return;
            for (int i = 0; i < slotBadges.Length; i++)
            {
                if (slotBadges[i] != null && slotBadges[i].activeSelf)
                {
                    slotBadges[i].transform.rotation = _cachedCam.transform.rotation;
                }
            }
        }

        public void TriggerPunch()
        {
            if (visualPivot == null) return;
            _punchTimer = PunchDuration;
            visualPivot.localScale = new Vector3(_basePivotScale.x * 1.10f, _basePivotScale.y * 0.92f, _basePivotScale.z * 1.10f);
        }

        public int StoreDish(RecipeDefinition recipe)
        {
            if (recipe == null) return -1;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null)
                {
                    _slots[i] = recipe;
                    SpawnVisual(i, recipe);
                    TriggerPunch();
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

        public int FindSlotForRecipe(RecipeDefinition recipe)
        {
            if (recipe == null) return -1;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == recipe) return i;
            }
            return -1;
        }

        public int GetFirstOccupiedSlot()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) return i;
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
            TriggerPunch();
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
                if (has)
                {
                    if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
                    {
                        bool hasIcon = _slots[i].Icon != null;
                        slotIcons[i].enabled = hasIcon;
                        if (hasIcon) slotIcons[i].sprite = _slots[i].Icon;
                    }
                    if (slotLabels != null && i < slotLabels.Length && slotLabels[i] != null)
                    {
                        slotLabels[i].text = _slots[i].DisplayName;
                    }
                }
            }

            if (highlightRingRenderer != null)
            {
                if (_ringBlock == null) _ringBlock = new MaterialPropertyBlock();
                Color col = _selectedSlotIndex >= 0
                    ? new Color(1.00f, 0.84f, 0.22f, 0.56f)
                    : (HasAnyDish ? new Color(0.32f, 0.86f, 0.48f, 0.44f) : new Color(1f, 1f, 1f, 0.08f));
                highlightRingRenderer.GetPropertyBlock(_ringBlock);
                _ringBlock.SetColor(BaseColorId, col);
                _ringBlock.SetColor(ColorId, col);
                highlightRingRenderer.SetPropertyBlock(_ringBlock);
            }
        }
    }
}
