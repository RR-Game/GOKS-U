using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Tactile Cozy Warung hover &amp; press feedback for uGUI buttons without external tween plugins.
    /// Animates scale, Y press depth (-3px), and bottom Shadow thickness (0,-4 -> 0,-1) using unscaledDeltaTime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CozyTactileButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float HoverDuration = 0.08f;
        private const float PressDuration = 0.06f;
        private const float HoverScale = 1.03f;
        private const float PressedScale = 0.95f;
        private const float PressedYOffset = -3f;
        private static readonly Vector2 RestShadowDistance = new Vector2(0f, -4f);
        private static readonly Vector2 PressedShadowDistance = new Vector2(0f, -1f);
        private static readonly Color32 WoodShadowColor = new Color32(82, 49, 27, 255); // #52311B

        [SerializeField] private RectTransform motionTarget;
        [SerializeField] private Shadow shadowComponent;
        [SerializeField] private bool manageShadow = true;

        private Selectable _selectable;
        private RectTransform _selfRect;
        private bool _isHovered;
        private bool _isPressed;

        private float _baseScale = 1f;
        private float _currentAnimScale = 1f;
        private float _appliedYOffset;
        private float _currentShadowY = -4f;
        private bool _isAnimating;

        private void Awake()
        {
            InitializeTargets();
        }

        private void OnEnable()
        {
            InitializeTargets();
            ResetImmediate();
        }

        private void OnDisable()
        {
            ResetImmediate();
        }

        public void Configure(RectTransform target = null, Shadow shadow = null, bool enableShadow = true)
        {
            motionTarget = target;
            shadowComponent = shadow;
            manageShadow = enableShadow;
            InitializeTargets();
            ApplyVisuals();
        }

        /// <summary>
        /// Sets an external resting scale multiplier (e.g. dimmed 0.94f when inactive, 1.0f when active)
        /// without fighting tactile hover/press scale animation.
        /// </summary>
        public void SetBaseScale(float scale)
        {
            _baseScale = Mathf.Max(0.1f, scale);
            ApplyVisuals();
        }

        public void TriggerPop(float peakScaleMultiplier = 1.10f)
        {
            _currentAnimScale = peakScaleMultiplier;
            _isAnimating = true;
            ApplyVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!CanAnimate()) return;
            _isHovered = true;
            _isAnimating = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            _isAnimating = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanAnimate()) return;
            _isPressed = true;
            _isAnimating = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            _isAnimating = true;
        }

        private void Update()
        {
            if (!_isAnimating) return;

            bool interactable = CanAnimate();
            if (!interactable)
            {
                _isHovered = false;
                _isPressed = false;
            }

            float targetScale = _isPressed ? PressedScale : (_isHovered ? HoverScale : 1f);
            float targetY = _isPressed ? PressedYOffset : 0f;
            float targetShadowY = _isPressed ? PressedShadowDistance.y : RestShadowDistance.y;

            float duration = (_isPressed || Mathf.Abs(_appliedYOffset - targetY) > 0.01f) ? PressDuration : HoverDuration;
            float speed = 1f / Mathf.Max(0.01f, duration);
            float t = Mathf.Clamp01(Time.unscaledDeltaTime * speed * 2.2f);

            _currentAnimScale = Mathf.Lerp(_currentAnimScale, targetScale, t);
            float nextY = Mathf.Lerp(_appliedYOffset, targetY, t);
            _currentShadowY = Mathf.Lerp(_currentShadowY, targetShadowY, t);

            bool settled =
                Mathf.Abs(_currentAnimScale - targetScale) < 0.002f &&
                Mathf.Abs(nextY - targetY) < 0.02f &&
                Mathf.Abs(_currentShadowY - targetShadowY) < 0.02f;

            if (settled)
            {
                _currentAnimScale = targetScale;
                nextY = targetY;
                _currentShadowY = targetShadowY;
                _isAnimating = false;
            }

            SetAppliedYOffset(nextY);
            ApplyVisuals();
        }

        private bool CanAnimate()
        {
            return _selectable == null || _selectable.IsInteractable();
        }

        private void InitializeTargets()
        {
            if (_selectable == null) _selectable = GetComponent<Selectable>();
            if (_selfRect == null) _selfRect = transform as RectTransform;
            if (motionTarget == null) motionTarget = _selfRect;

            if (manageShadow && shadowComponent == null)
            {
                Graphic g = _selectable != null && _selectable.targetGraphic != null
                    ? _selectable.targetGraphic
                    : GetComponent<Graphic>();

                if (g != null)
                {
                    shadowComponent = g.GetComponent<Shadow>();
                    if (shadowComponent == null)
                    {
                        shadowComponent = g.gameObject.AddComponent<Shadow>();
                    }
                    shadowComponent.effectColor = WoodShadowColor;
                    shadowComponent.effectDistance = RestShadowDistance;
                    shadowComponent.useGraphicAlpha = true;
                }
            }
        }

        private void SetAppliedYOffset(float nextY)
        {
            if (motionTarget == null) return;
            float delta = nextY - _appliedYOffset;
            if (Mathf.Abs(delta) > 0.0001f)
            {
                Vector2 pos = motionTarget.anchoredPosition;
                pos.y += delta;
                motionTarget.anchoredPosition = pos;
                _appliedYOffset = nextY;
            }
        }

        private void ApplyVisuals()
        {
            if (motionTarget != null)
            {
                float s = _baseScale * _currentAnimScale;
                motionTarget.localScale = new Vector3(s, s, 1f);
            }

            if (manageShadow && shadowComponent != null)
            {
                shadowComponent.effectDistance = new Vector2(RestShadowDistance.x, _currentShadowY);
            }
        }

        private void ResetImmediate()
        {
            _isHovered = false;
            _isPressed = false;
            _currentAnimScale = 1f;
            _currentShadowY = RestShadowDistance.y;
            _isAnimating = false;
            SetAppliedYOffset(0f);
            ApplyVisuals();
        }
    }
}
