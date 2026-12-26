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
    /// Self-contained wok station for the counter tap-to-cook prototype.
    /// Displays active ring highlight, current ingredients, "Masak" prompt,
    /// radial cooking progress ring, and cooked dish indicator.
    /// </summary>
    public class CounterWokSlot : MonoBehaviour
    {
        public int wokIndex;
        public string labelName = "Wok";
        public Renderer highlightRingRenderer;
        public Transform dishSpawnPoint;

        [Header("World Billboard UI")]
        public Canvas worldCanvas;
        public GameObject statusPanel;
        public Text statusText;
        public Image statusBg;
        public GameObject progressRingRoot;
        public Image progressFillImage;
        public Button cookOverlayButton;

        public CounterWokState State { get; private set; } = CounterWokState.Empty;
        public RecipeDefinition MatchedRecipe { get; private set; }
        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;
        public bool IsSelected { get; private set; }
        public bool IsCarrySourceSelected { get; private set; }

        private readonly List<IngredientDefinition> _ingredients = new List<IngredientDefinition>();
        private float _cookTimer;
        private float _cookDuration = 3.5f;
        private GameObject _dishVisual;
        private Camera _cachedCam;
        private MaterialPropertyBlock _ringBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private System.Action<CounterWokSlot> _onCookButtonClicked;

        public void Initialize(Camera cam, System.Action<CounterWokSlot> onCookButton)
        {
            _cachedCam = cam;
            _onCookButtonClicked = onCookButton;
            _ringBlock = new MaterialPropertyBlock();

            if (cookOverlayButton != null)
            {
                cookOverlayButton.onClick.RemoveAllListeners();
                cookOverlayButton.onClick.AddListener(() => _onCookButtonClicked?.Invoke(this));
            }

            ClearWok();
        }

        private void Update()
        {
            if (State == CounterWokState.Cooking)
            {
                _cookTimer += Time.deltaTime;
                float t = _cookDuration > 0.05f ? Mathf.Clamp01(_cookTimer / _cookDuration) : 1f;
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = t;
                    progressFillImage.color = Color.Lerp(
                        new Color32(242, 183, 73, 255),
                        new Color32(79, 138, 91, 255),
                        t);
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
            _cookDuration = Mathf.Clamp(MatchedRecipe.CookDuration, 2.0f, 5.5f);
            IsCarrySourceSelected = false;
            RefreshVisuals();
            return true;
        }

        private void FinishCooking()
        {
            State = CounterWokState.Cooked;
            _cookTimer = _cookDuration;
            SpawnCookedDishVisual();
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
            return done;
        }

        public void ClearWok()
        {
            _ingredients.Clear();
            MatchedRecipe = null;
            State = CounterWokState.Empty;
            _cookTimer = 0f;
            IsCarrySourceSelected = false;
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

        private void SpawnCookedDishVisual()
        {
            DestroyDishVisual();
            if (dishSpawnPoint == null || MatchedRecipe == null) return;

            if (MatchedRecipe.CookedDishPrefab != null)
            {
                _dishVisual = Instantiate(MatchedRecipe.CookedDishPrefab, dishSpawnPoint);
                _dishVisual.transform.localPosition = Vector3.zero;
                _dishVisual.transform.localRotation = Quaternion.identity;
                _dishVisual.transform.localScale = Vector3.one * 0.85f;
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

            bool showProgress = State == CounterWokState.Cooking;
            if (progressRingRoot != null) progressRingRoot.SetActive(showProgress);

            bool showCookBtn = State == CounterWokState.ReadyToCook && MatchedRecipe != null;
            if (cookOverlayButton != null) cookOverlayButton.gameObject.SetActive(showCookBtn);

            if (statusPanel != null && statusText != null && statusBg != null)
            {
                if (State == CounterWokState.Empty)
                {
                    statusPanel.SetActive(IsSelected);
                    statusBg.color = new Color(0.99f, 0.96f, 0.90f, 0.88f);
                    statusText.color = new Color32(82, 49, 27, 255);
                    statusText.text = $"{labelName}\n(Kosong)";
                }
                else if (State == CounterWokState.Filling)
                {
                    statusPanel.SetActive(true);
                    statusBg.color = new Color(0.99f, 0.95f, 0.84f, 0.94f);
                    statusText.color = new Color32(70, 42, 22, 255);
                    statusText.text = BuildIngredientListText();
                }
                else if (State == CounterWokState.ReadyToCook && MatchedRecipe != null)
                {
                    statusPanel.SetActive(true);
                    statusBg.color = new Color32(232, 246, 226, 245);
                    statusText.color = new Color32(42, 92, 52, 255);
                    statusText.text = $"<b>{MatchedRecipe.DisplayName}</b>\nTap: MASAK!";
                }
                else if (State == CounterWokState.Cooking && MatchedRecipe != null)
                {
                    statusPanel.SetActive(true);
                    statusBg.color = new Color32(255, 240, 198, 245);
                    statusText.color = new Color32(107, 66, 38, 255);
                    statusText.text = $"Memasak...\n{MatchedRecipe.DisplayName}";
                }
                else if (State == CounterWokState.Cooked && MatchedRecipe != null)
                {
                    statusPanel.SetActive(true);
                    statusBg.color = IsCarrySourceSelected
                        ? new Color32(255, 232, 148, 255)
                        : new Color32(79, 138, 91, 245);
                    statusText.color = IsCarrySourceSelected
                        ? new Color32(70, 42, 22, 255)
                        : new Color32(255, 250, 240, 255);
                    statusText.text = IsCarrySourceSelected
                        ? $"DIPILIH: {MatchedRecipe.DisplayName}\nTap Pelanggan / Rack"
                        : $"MATANG!\n{MatchedRecipe.DisplayName}";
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
                col = IsCarrySourceSelected
                    ? new Color(1.00f, 0.84f, 0.22f, 0.58f)
                    : new Color(0.24f, 0.86f, 0.45f, 0.48f);
            }
            else if (State == CounterWokState.Cooking)
            {
                col = new Color(0.95f, 0.72f, 0.24f, 0.46f);
            }
            else if (State == CounterWokState.ReadyToCook)
            {
                col = new Color(0.32f, 0.88f, 0.48f, 0.48f);
            }
            else if (IsSelected)
            {
                col = new Color(0.32f, 0.68f, 0.96f, 0.42f);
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

        private string BuildIngredientListText()
        {
            if (_ingredients.Count == 0) return string.Empty;
            var parts = new string[_ingredients.Count];
            for (int i = 0; i < _ingredients.Count; i++)
            {
                parts[i] = _ingredients[i] != null ? _ingredients[i].DisplayName : "?";
            }
            return string.Join(" + ", parts);
        }
    }
}
