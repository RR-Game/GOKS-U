using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IsometricMobile
{
    /// <summary>
    /// Touch-friendly virtual thumbstick for mobile/Android uGUI canvases.
    /// Supports both floating (spawns under thumb inside touch zone) and fixed modes.
    /// </summary>
    public class MobileVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("UI References")]
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;

        [Header("Behavior")]
        [SerializeField] private bool floatingMode = true;
        [SerializeField] private bool hideBackgroundWhenIdle = false;
        [SerializeField, Min(10f)] private float handleRange = 62f;
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.06f;
        [SerializeField, Range(0.15f, 1f)] private float idleAlpha = 0.42f;
        [SerializeField, Range(0.5f, 1f)] private float activeAlpha = 1.0f;

        private RectTransform _touchZone;
        private Canvas _rootCanvas;
        private Camera _uiCamera;
        private CanvasGroup _bgCanvasGroup;
        private Vector2 _defaultBackgroundAnchoredPos;
        private Vector2 _inputVector;
        private int _activePointerId = int.MinValue;

        /// <summary>Normalized joystick direction in [-1, 1] on X and Y.</summary>
        public Vector2 InputVector => _inputVector;

        /// <summary>True while a finger/pointer is actively holding this joystick.</summary>
        public bool IsPressed => _activePointerId != int.MinValue;

        private void Awake()
        {
            _touchZone = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>();

            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _uiCamera = _rootCanvas.worldCamera;
            }

            if (background != null)
            {
                _defaultBackgroundAnchoredPos = background.anchoredPosition;
                _bgCanvasGroup = background.GetComponent<CanvasGroup>();
                if (_bgCanvasGroup == null)
                {
                    _bgCanvasGroup = background.gameObject.AddComponent<CanvasGroup>();
                }
                _bgCanvasGroup.blocksRaycasts = false;
                _bgCanvasGroup.alpha = idleAlpha;
                if (hideBackgroundWhenIdle)
                {
                    background.gameObject.SetActive(false);
                }
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        /// <summary>Assigns UI references programmatically (used by editor setup tools).</summary>
        public void ConfigureReferences(RectTransform bg, RectTransform knob, bool floating = true)
        {
            background = bg;
            handle = knob;
            floatingMode = floating;
            if (background != null)
            {
                _defaultBackgroundAnchoredPos = background.anchoredPosition;
            }
        }

        public void ConfigureTuning(float range, float dz, bool floating = true)
        {
            handleRange = Mathf.Max(10f, range);
            deadZone = Mathf.Clamp(dz, 0f, 0.5f);
            floatingMode = floating;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsInputBlocked())
            {
                ResetJoystick();
                return;
            }

            if (_activePointerId != int.MinValue)
            {
                return;
            }

            _activePointerId = eventData.pointerId;

            if (background != null)
            {
                if (hideBackgroundWhenIdle)
                {
                    background.gameObject.SetActive(true);
                }
                if (_bgCanvasGroup != null)
                {
                    _bgCanvasGroup.alpha = activeAlpha;
                }

                if (floatingMode && _touchZone != null &&
                    RectTransformUtility.ScreenPointToWorldPointInRectangle(
                        _touchZone, eventData.position, _uiCamera, out Vector3 worldPoint))
                {
                    background.position = worldPoint;
                }
            }

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsInputBlocked())
            {
                ResetJoystick();
                return;
            }

            if (eventData.pointerId != _activePointerId || background == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, _uiCamera, out Vector2 localOffset))
            {
                return;
            }

            Vector2 normalized = localOffset / handleRange;
            if (normalized.magnitude > 1f)
            {
                normalized.Normalize();
            }

            _inputVector = ApplyDeadZone(normalized);

            if (handle != null)
            {
                handle.anchoredPosition = normalized * handleRange;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetJoystick();
        }

        private Vector2 ApplyDeadZone(Vector2 raw)
        {
            float magnitude = raw.magnitude;
            if (magnitude < deadZone)
            {
                return Vector2.zero;
            }

            float rescaled = Mathf.InverseLerp(deadZone, 1f, magnitude);
            float responsive = Mathf.Pow(rescaled, 0.78f);
            return raw.normalized * responsive;
        }

        private static bool IsInputBlocked()
        {
            return IsometricMobile.Kitchen.CozyDialogueUI.IsDialogueOpen;
        }

        private void ResetJoystick()
        {
            _activePointerId = int.MinValue;
            _inputVector = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }

            if (background != null)
            {
                if (floatingMode)
                {
                    background.anchoredPosition = _defaultBackgroundAnchoredPos;
                }

                if (_bgCanvasGroup != null)
                {
                    _bgCanvasGroup.alpha = idleAlpha;
                }

                if (hideBackgroundWhenIdle)
                {
                    background.gameObject.SetActive(false);
                }
            }
        }
    }
}
