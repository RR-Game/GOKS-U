using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Standalone MonoBehaviour (own file matching class name so Unity serializes scene references cleanly).
    /// Displays an icon-first order bubble (Recipe Icon + concise name + ingredient icon row + patience bar),
    /// plus slide-in arrival, match highlight bounce, and happy-exit hop animations.
    /// </summary>
    public class CounterCustomerEntry : MonoBehaviour
    {
        public bool isOjol;
        public int windowSlotIndex;
        public RecipeDefinition orderedRecipe;
        public float maxPatience = 55f;
        public float patienceRemaining = 55f;
        public bool isActive;
        public bool isLeavingHappy;

        [Header("Order Bubble UI")]
        public GameObject bubbleRoot;
        public Image bubbleBg;
        public Outline bubbleOutline;
        public Image recipeIconImage;
        public Text recipeNameText;
        public Image[] ingredientIcons = new Image[4];
        public Image patienceFill;

        [Header("Visual Rig")]
        public Transform visualRoot;
        public float baseLocalY;
        public float leaveTimer;
        public Camera cachedCam;

        private bool _isMatchedHighlight;
        private float _slideInTimer;
        private const float SlideInDuration = 0.26f;
        private float _punchTimer;
        private const float PunchDuration = 0.16f;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseBubbleScale = Vector3.one;
        private bool _scalesCaptured;

        private static readonly Color MatchBg = new Color32(218, 250, 210, 252);
        private static readonly Color MatchOutline = new Color32(58, 138, 70, 255);
        private static readonly Color OjolBg = new Color32(236, 248, 232, 248);
        private static readonly Color OjolOutline = new Color32(66, 134, 82, 255);
        private static readonly Color RegBg = new Color32(253, 246, 231, 248);
        private static readonly Color RegOutline = new Color32(82, 49, 27, 255);

        private void Awake()
        {
            CaptureBaseScales();
        }

        private void CaptureBaseScales()
        {
            if (_scalesCaptured) return;
            if (visualRoot != null) _baseVisualScale = visualRoot.localScale;
            if (bubbleRoot != null) _baseBubbleScale = bubbleRoot.transform.localScale;
            _scalesCaptured = true;
        }

        public void BeginSlideIn()
        {
            CaptureBaseScales();
            _slideInTimer = SlideInDuration;
            _punchTimer = 0f;
            if (visualRoot != null)
            {
                Vector3 lp = visualRoot.localPosition;
                lp.y = baseLocalY - 0.36f;
                visualRoot.localPosition = lp;
                visualRoot.localScale = _baseVisualScale * 0.85f;
            }
            if (bubbleRoot != null)
            {
                bubbleRoot.transform.localScale = _baseBubbleScale * 0.25f;
            }
        }

        public void TriggerPunch()
        {
            CaptureBaseScales();
            _punchTimer = PunchDuration;
        }

        public void PopulateOrder(RecipeDefinition recipe, bool ojolFlag)
        {
            isOjol = ojolFlag;
            orderedRecipe = recipe;

            if (recipeIconImage != null)
            {
                bool hasIcon = recipe != null && recipe.Icon != null;
                recipeIconImage.enabled = hasIcon;
                if (hasIcon) recipeIconImage.sprite = recipe.Icon;
            }

            if (recipeNameText != null)
            {
                string prefix = ojolFlag ? "<color=#2D6A3E><b>OJOL</b></color> " : string.Empty;
                recipeNameText.text = recipe != null ? $"{prefix}{recipe.DisplayName}" : string.Empty;
            }

            if (ingredientIcons != null)
            {
                int reqCount = (recipe != null && recipe.RequiredIngredients != null) ? recipe.RequiredIngredients.Count : 0;
                for (int i = 0; i < ingredientIcons.Length; i++)
                {
                    Image slot = ingredientIcons[i];
                    if (slot == null) continue;
                    bool active = i < reqCount && recipe.RequiredIngredients[i].Ingredient != null && recipe.RequiredIngredients[i].Ingredient.Icon != null;
                    slot.gameObject.SetActive(active);
                    if (active) slot.sprite = recipe.RequiredIngredients[i].Ingredient.Icon;
                }
            }

            SetHighlight(false);
        }

        public void ShowHappyMessage(string msg)
        {
            if (recipeNameText != null) recipeNameText.text = $"<b>{msg}</b>";
            if (bubbleBg != null) bubbleBg.color = new Color32(198, 244, 192, 255);
            if (bubbleOutline != null) bubbleOutline.effectColor = MatchOutline;
            TriggerPunch();
        }

        public void SetHighlight(bool match)
        {
            _isMatchedHighlight = match;
            if (bubbleBg != null)
            {
                bubbleBg.color = match ? MatchBg : (isOjol ? OjolBg : RegBg);
            }
            if (bubbleOutline != null)
            {
                bubbleOutline.effectColor = match ? MatchOutline : (isOjol ? OjolOutline : RegOutline);
            }
        }

        public void ResetTransformsImmediate()
        {
            CaptureBaseScales();
            _slideInTimer = 0f;
            _punchTimer = 0f;
            if (visualRoot != null)
            {
                Vector3 lp = visualRoot.localPosition;
                lp.y = baseLocalY;
                visualRoot.localPosition = lp;
                visualRoot.localScale = _baseVisualScale;
            }
            if (bubbleRoot != null)
            {
                bubbleRoot.transform.localScale = _baseBubbleScale;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            if (_slideInTimer > 0f)
            {
                _slideInTimer -= dt;
                float u = 1f - Mathf.Clamp01(_slideInTimer / SlideInDuration);
                float easeBack = 1f + 2.1f * Mathf.Pow(u - 1f, 3f) + 1.1f * Mathf.Pow(u - 1f, 2f);
                if (visualRoot != null)
                {
                    Vector3 lp = visualRoot.localPosition;
                    lp.y = Mathf.LerpUnclamped(baseLocalY - 0.36f, baseLocalY, easeBack);
                    visualRoot.localPosition = lp;
                    visualRoot.localScale = Vector3.LerpUnclamped(_baseVisualScale * 0.85f, _baseVisualScale, easeBack);
                }
                if (bubbleRoot != null)
                {
                    bubbleRoot.transform.localScale = Vector3.LerpUnclamped(_baseBubbleScale * 0.25f, _baseBubbleScale, easeBack);
                }
                if (_slideInTimer <= 0f)
                {
                    ResetTransformsImmediate();
                }
            }
            else if (_punchTimer > 0f)
            {
                _punchTimer -= dt;
                float u = 1f - Mathf.Clamp01(_punchTimer / PunchDuration);
                float wave = Mathf.Sin(u * Mathf.PI);
                if (visualRoot != null)
                {
                    visualRoot.localScale = new Vector3(
                        _baseVisualScale.x * (1f + 0.14f * wave),
                        _baseVisualScale.y * (1f - 0.10f * wave),
                        _baseVisualScale.z * (1f + 0.14f * wave));
                }
                if (_punchTimer <= 0f && visualRoot != null)
                {
                    visualRoot.localScale = _baseVisualScale;
                }
            }
            else if (_isMatchedHighlight && bubbleRoot != null && bubbleRoot.activeSelf)
            {
                float pulse = 1f + 0.055f * Mathf.Sin(Time.time * 7.5f + windowSlotIndex);
                bubbleRoot.transform.localScale = _baseBubbleScale * pulse;
            }
            else if (bubbleRoot != null && _scalesCaptured)
            {
                bubbleRoot.transform.localScale = _baseBubbleScale;
            }

            if (bubbleRoot != null && bubbleRoot.activeSelf)
            {
                if (cachedCam == null) cachedCam = Camera.main;
                if (cachedCam != null)
                {
                    bubbleRoot.transform.rotation = cachedCam.transform.rotation;
                }
            }
        }
    }
}
