using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    public enum CounterWokState
    {
        Empty,
        Filling,
        ReadyToCook,
        Cooking,
        Cooked
    }

    /// <summary>
    /// Hero wok station for the 1-wok Counter prototype.
    /// Shows icon row of added ingredients, big green "MASAK!" pill with Icon_Cook,
    /// radial cooking progress ring (orange -> green), WokDishPrefab/CookedDishPrefab visuals,
    /// stir-shake wobble, lightweight steam/flame particles (<=16), and punch-scale feedback.
    /// </summary>
    public class CounterWokSlot : MonoBehaviour
    {
        public int wokIndex;
        public string labelName = "Wok";
        public Transform visualPivot;
        public Transform wokPanPivot;
        public Renderer highlightRingRenderer;
        public Transform dishSpawnPoint;
        public ParticleSystem cookParticles;

        [Header("World Billboard UI")]
        public Canvas worldCanvas;
        public GameObject fillingStripRoot;
        public Image[] ingredientIconSlots = new Image[4];
        public GameObject progressRingRoot;
        public Image progressFillImage;
        public Button cookOverlayButton;
        public GameObject cookedBadgeRoot;
        public Image cookedRecipeIcon;
        public Text cookedRecipeText;

        public CounterWokState State { get; private set; } = CounterWokState.Empty;
        public RecipeDefinition MatchedRecipe { get; private set; }
        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;
        public bool IsSelected { get; private set; }
        public bool IsCarrySourceSelected { get; private set; }

        private readonly List<IngredientDefinition> _ingredients = new List<IngredientDefinition>(4);
        private float _cookTimer;
        private float _cookDuration = 3.5f;
        private GameObject _dishVisual;
        private Camera _cachedCam;
        private MaterialPropertyBlock _ringBlock;
        private Vector3 _basePivotScale = Vector3.one;
        private Vector3 _basePanLocalPos;
        private Quaternion _basePanLocalRot = Quaternion.identity;
        private float _punchTimer;
        private const float PunchDuration = 0.14f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color CookOrange = new Color32(244, 152, 56, 255);
        private static readonly Color CookGreen = new Color32(72, 168, 92, 255);

        private System.Action<CounterWokSlot> _onCookButtonClicked;

        public void Initialize(Camera cam, System.Action<CounterWokSlot> onCookButton)
        {
            _cachedCam = cam;
            _onCookButtonClicked = onCookButton;
            _ringBlock = new MaterialPropertyBlock();

            if (visualPivot != null) _basePivotScale = visualPivot.localScale;
            if (wokPanPivot != null)
            {
                _basePanLocalPos = wokPanPivot.localPosition;
                _basePanLocalRot = wokPanPivot.localRotation;
            }

            if (cookOverlayButton != null)
            {
                cookOverlayButton.onClick.RemoveAllListeners();
                cookOverlayButton.onClick.AddListener(() => _onCookButtonClicked?.Invoke(this));
            }

            ClearWok();
        }

        public void TriggerPunch(float strength = 0.10f)
        {
            _punchTimer = PunchDuration;
            if (visualPivot != null)
            {
                visualPivot.localScale = new Vector3(
                    _basePivotScale.x * (1f + strength),
                    _basePivotScale.y * (1f - strength * 0.7f),
                    _basePivotScale.z * (1f + strength));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Punch-scale settle
            if (_punchTimer > 0f && visualPivot != null)
            {
                _punchTimer -= dt;
                float u = 1f - Mathf.Clamp01(_punchTimer / PunchDuration);
                float wave = 1f - u;
                visualPivot.localScale = Vector3.Lerp(visualPivot.localScale, _basePivotScale, Mathf.Clamp01(dt * 18f + (1f - wave) * 0.25f));
                if (_punchTimer <= 0f) visualPivot.localScale = _basePivotScale;
            }

            if (State == CounterWokState.Cooking)
            {
                _cookTimer += dt;
                float t = _cookDuration > 0.05f ? Mathf.Clamp01(_cookTimer / _cookDuration) : 1f;
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = t;
                    progressFillImage.color = Color.Lerp(CookOrange, CookGreen, t);
                }

                // Gentle stir-shake wobble on the wok pan while cooking
                if (wokPanPivot != null)
                {
                    float s = Time.time * 24f;
                    wokPanPivot.localPosition = _basePanLocalPos + new Vector3(Mathf.Sin(s) * 0.014f, Mathf.Abs(Mathf.Sin(s * 0.5f)) * 0.012f, 0f);
                    wokPanPivot.localRotation = _basePanLocalRot * Quaternion.Euler(Mathf.Sin(s * 0.8f) * 3.5f, 0f, Mathf.Cos(s) * 4.0f);
                }

                if (_cookTimer >= _cookDuration)
                {
                    FinishCooking();
                }
            }
        }

        private void LateUpdate()
        {
            if (worldCanvas != null && worldCanvas.gameObject.activeSelf)
            {
                if (_cachedCam == null) _cachedCam = Camera.main;
                if (_cachedCam != null)
                {
                    worldCanvas.transform.rotation = _cachedCam.transform.rotation;
                }
            }
        }

        public bool CanAcceptIngredient()
        {
            return State == CounterWokState.Empty || State == CounterWokState.Filling || State == CounterWokState.ReadyToCook;
        }

        public bool TryAddIngredient(IngredientDefinition ing, IReadOnlyList<RecipeDefinition> allRecipes, out bool recipeMatched)
        {
            recipeMatched = false;
            if (ing == null || !CanAcceptIngredient() || _ingredients.Count >= 4)
            {
                return false;
            }

            _ingredients.Add(ing);
            State = CounterWokState.Filling;
            EvaluateRecipes(allRecipes);
            recipeMatched = MatchedRecipe != null;
            TriggerPunch(recipeMatched ? 0.14f : 0.09f);
            RefreshVisuals();
            return true;
        }

        public bool StartCooking()
        {
            if (State != CounterWokState.ReadyToCook || MatchedRecipe == null)
            {
                return false;
            }

            State = CounterWokState.Cooking;
            _cookTimer = 0f;
            _cookDuration = Mathf.Clamp(MatchedRecipe.CookDuration, 2.0f, 4.8f);
            IsCarrySourceSelected = false;

            SpawnDishVisual(MatchedRecipe.WokDishPrefab != null ? MatchedRecipe.WokDishPrefab : MatchedRecipe.CookedDishPrefab, 0.96f);
            SetParticlesPlaying(true);
            TriggerPunch(0.12f);
            RefreshVisuals();
            return true;
        }

        private void FinishCooking()
        {
            State = CounterWokState.Cooked;
            _cookTimer = _cookDuration;
            SetParticlesPlaying(false);
            ResetWokPanTransform();
            SpawnDishVisual(MatchedRecipe != null ? (MatchedRecipe.CookedDishPrefab != null ? MatchedRecipe.CookedDishPrefab : MatchedRecipe.WokDishPrefab) : null, 0.98f);
            TriggerPunch(0.16f);
            RefreshVisuals();
        }

        public RecipeDefinition TakeCookedRecipe()
        {
            if (State != CounterWokState.Cooked || MatchedRecipe == null)
            {
                return null;
            }

            RecipeDefinition done = MatchedRecipe;
            ClearWok();
            TriggerPunch(0.10f);
            return done;
        }

        public void ClearWok()
        {
            _ingredients.Clear();
            MatchedRecipe = null;
            State = CounterWokState.Empty;
            _cookTimer = 0f;
            IsCarrySourceSelected = false;
            SetParticlesPlaying(false);
            ResetWokPanTransform();
            DestroyDishVisual();
            RefreshVisuals();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            UpdateHighlightRing();
        }

        public void SetCarrySourceSelected(bool selected)
        {
            IsCarrySourceSelected = selected;
            UpdateHighlightRing();
        }

        private void ResetWokPanTransform()
        {
            if (wokPanPivot != null)
            {
                wokPanPivot.localPosition = _basePanLocalPos;
                wokPanPivot.localRotation = _basePanLocalRot;
            }
        }

        private void SetParticlesPlaying(bool playing)
        {
            if (cookParticles == null) return;
            if (playing)
            {
                cookParticles.Clear();
                cookParticles.Play();
            }
            else
            {
                cookParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void EvaluateRecipes(IReadOnlyList<RecipeDefinition> allRecipes)
        {
            MatchedRecipe = null;
            if (allRecipes == null) return;

            for (int i = 0; i < allRecipes.Count; i++)
            {
                RecipeDefinition r = allRecipes[i];
                if (r != null && r.Matches(_ingredients))
                {
                    MatchedRecipe = r;
                    State = CounterWokState.ReadyToCook;
                    return;
                }
            }

            State = _ingredients.Count > 0 ? CounterWokState.Filling : CounterWokState.Empty;
        }

        private void SpawnDishVisual(GameObject prefab, float scale)
        {
            DestroyDishVisual();
            if (dishSpawnPoint == null || MatchedRecipe == null) return;

            if (prefab != null)
            {
                _dishVisual = Instantiate(prefab, dishSpawnPoint);
                _dishVisual.transform.localPosition = Vector3.zero;
                _dishVisual.transform.localRotation = Quaternion.identity;
                _dishVisual.transform.localScale = Vector3.one * scale;
                foreach (Collider c in _dishVisual.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            else
            {
                _dishVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _dishVisual.transform.SetParent(dishSpawnPoint, false);
                _dishVisual.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                _dishVisual.transform.localScale = new Vector3(0.32f, 0.04f, 0.32f);
                Destroy(_dishVisual.GetComponent<Collider>());
                Renderer r = _dishVisual.GetComponent<Renderer>();
                if (r != null) r.material.color = MatchedRecipe.DishColor;
            }
        }

        private void DestroyDishVisual()
        {
            if (_dishVisual != null)
            {
                Destroy(_dishVisual);
                _dishVisual = null;
            }
        }

        public void RefreshVisuals()
        {
            UpdateHighlightRing();

            bool showFilling = (State == CounterWokState.Filling || State == CounterWokState.ReadyToCook) && _ingredients.Count > 0;
            if (fillingStripRoot != null) fillingStripRoot.SetActive(showFilling);

            if (showFilling && ingredientIconSlots != null)
            {
                for (int i = 0; i < ingredientIconSlots.Length; i++)
                {
                    Image img = ingredientIconSlots[i];
                    if (img == null) continue;
                    bool has = i < _ingredients.Count && _ingredients[i] != null && _ingredients[i].Icon != null;
                    img.gameObject.SetActive(has);
                    if (has) img.sprite = _ingredients[i].Icon;
                }
            }

            if (cookOverlayButton != null)
            {
                cookOverlayButton.gameObject.SetActive(State == CounterWokState.ReadyToCook && MatchedRecipe != null);
            }

            if (progressRingRoot != null)
            {
                progressRingRoot.SetActive(State == CounterWokState.Cooking);
            }

            bool showCooked = State == CounterWokState.Cooked && MatchedRecipe != null;
            if (cookedBadgeRoot != null) cookedBadgeRoot.SetActive(showCooked);
            if (showCooked)
            {
                if (cookedRecipeIcon != null)
                {
                    bool hasIcon = MatchedRecipe.Icon != null;
                    cookedRecipeIcon.enabled = hasIcon;
                    if (hasIcon) cookedRecipeIcon.sprite = MatchedRecipe.Icon;
                }
                if (cookedRecipeText != null)
                {
                    cookedRecipeText.text = $"<b>{MatchedRecipe.DisplayName}</b>\n<color=#FFF8DC>TAP SAJI!</color>";
                }
            }
        }

        private void UpdateHighlightRing()
        {
            if (highlightRingRenderer == null) return;
            if (_ringBlock == null) _ringBlock = new MaterialPropertyBlock();

            Color col;
            if (State == CounterWokState.Cooked)
            {
                col = new Color(0.24f, 0.86f, 0.45f, 0.56f);
            }
            else if (State == CounterWokState.Cooking)
            {
                col = new Color(0.96f, 0.62f, 0.22f, 0.52f);
            }
            else if (State == CounterWokState.ReadyToCook)
            {
                col = new Color(0.32f, 0.88f, 0.48f, 0.50f);
            }
            else if (IsSelected)
            {
                col = new Color(0.32f, 0.68f, 0.96f, 0.36f);
            }
            else
            {
                col = new Color(1f, 1f, 1f, 0.08f);
            }

            highlightRingRenderer.GetPropertyBlock(_ringBlock);
            _ringBlock.SetColor(BaseColorId, col);
            _ringBlock.SetColor(ColorId, col);
            highlightRingRenderer.SetPropertyBlock(_ringBlock);
        }
    }
}
