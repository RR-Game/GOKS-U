using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Detects the best interactable station in front of the player, manages the carried item,
    /// and exposes a single contextual TryInteract() method for Mobile UI buttons.
    /// </summary>
    public class PlayerCarryInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField, Min(0.2f)] private float reachDistance = 0.65f;
        [SerializeField, Min(0.2f)] private float reachRadius = 1.15f;
        [SerializeField] private LayerMask interactableMask = ~0;

        [Header("Carry Visual")]
        [SerializeField] private CarryItemVisual carryVisual;

        [Header("Floor Target Highlight (PlateUp!)")]
        [SerializeField] private bool showFloorHighlight = true;
        [SerializeField] private Color floorHighlightColor = new Color(1.00f, 0.84f, 0.24f, 0.44f);
        [SerializeField] private float floorHighlightSize = 1.32f;

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private IInteractable _currentTarget;
        private string _currentPrompt = string.Empty;
        private GameObject _floorHighlightGo;
        private Material _floorHighlightMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public KitchenItemInstance HeldItem { get; private set; }
        public bool HasItem => HeldItem != null;
        public string CurrentPrompt => _currentPrompt;
        public IInteractable CurrentTarget => _currentTarget;
        public bool HasInteractableTarget => _currentTarget != null;

        public event Action OnInteractionStateChanged;

        private void Awake()
        {
            EnsureFloorHighlight();
        }

        private void OnDestroy()
        {
            if (_floorHighlightGo != null) Destroy(_floorHighlightGo);
            if (_floorHighlightMat != null) Destroy(_floorHighlightMat);
        }

        private void Update()
        {
            if (HeldItem != null)
            {
                HeldItem.DecayFreshness(Time.deltaTime);
            }

            UpdateTargetFocus();
            UpdateFloorHighlight();
            HandleEditorInteractShortcut();
        }

        public void ConfigureVisual(CarryItemVisual visual)
        {
            carryVisual = visual;
            if (carryVisual != null)
            {
                carryVisual.Refresh(HeldItem);
            }
        }

        /// <summary>Executes contextual interaction with the highlighted station in front of the player.</summary>
        public void TryInteract()
        {
            if (_currentTarget == null || !_currentTarget.CanInteract(this))
            {
                return;
            }

            _currentTarget.Interact(this);
            RefreshPromptAndNotify();
        }
	    /// <summary>Dipanggil saat pindah scene agar tidak menyimpan referensi IInteractable lama.</summary>
	    public void ResetTargetFocus()
	    {
		    _currentTarget = null;
		    _currentPrompt = string.Empty;
		    if (_floorHighlightGo != null) _floorHighlightGo.SetActive(false);
		    OnInteractionStateChanged?.Invoke();
	    }

        private void EnsureFloorHighlight()
        {
            if (!showFloorHighlight || _floorHighlightGo != null) return;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;

            _floorHighlightMat = new Material(sh);
            _floorHighlightMat.SetColor(BaseColorId, floorHighlightColor);
            _floorHighlightMat.SetColor(ColorId, floorHighlightColor);
            _floorHighlightMat.SetFloat("_Surface", 1f);
            _floorHighlightMat.SetFloat("_Blend", 0f);
            _floorHighlightMat.SetFloat("_ZWrite", 0f);
            _floorHighlightMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _floorHighlightMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _floorHighlightMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _floorHighlightMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            _floorHighlightGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _floorHighlightGo.name = "PlayerTargetFloorHighlight";
            Destroy(_floorHighlightGo.GetComponent<Collider>());
            _floorHighlightGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _floorHighlightGo.transform.localScale = new Vector3(floorHighlightSize, floorHighlightSize, 1f);

            Renderer r = _floorHighlightGo.GetComponent<Renderer>();
            r.sharedMaterial = _floorHighlightMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _floorHighlightGo.SetActive(false);
        }

        private void UpdateFloorHighlight()
        {
            if (!showFloorHighlight)
            {
                if (_floorHighlightGo != null && _floorHighlightGo.activeSelf) _floorHighlightGo.SetActive(false);
                return;
            }

            if (_floorHighlightGo == null) EnsureFloorHighlight();
            if (_floorHighlightGo == null) return;

            Component targetComp = _currentTarget as Component;
            bool valid = targetComp != null && _currentTarget.CanInteract(this);
            if (!valid)
            {
                if (_floorHighlightGo.activeSelf) _floorHighlightGo.SetActive(false);
                return;
            }

            Vector3 p = targetComp.transform.position;
            _floorHighlightGo.transform.position = new Vector3(p.x, 0.03f, p.z);
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 6.5f);
            float s = floorHighlightSize * pulse;
            _floorHighlightGo.transform.localScale = new Vector3(s, s, 1f);

            if (_floorHighlightMat != null)
            {
                Color c = floorHighlightColor;
                c.a = floorHighlightColor.a * (0.85f + 0.15f * Mathf.Sin(Time.time * 6.5f));
                _floorHighlightMat.SetColor(BaseColorId, c);
            }

            if (!_floorHighlightGo.activeSelf) _floorHighlightGo.SetActive(true);
        }
        public bool TryGiveItem(KitchenItemInstance item)
        {
            if (HasItem || item == null)
            {
                return false;
            }

            HeldItem = item;
            if (carryVisual != null)
            {
                carryVisual.Refresh(HeldItem);
                WorldFloatingText.PunchScale(carryVisual.transform, 0.14f, 0.14f);
            }

            RefreshPromptAndNotify();
            return true;
        }

        public KitchenItemInstance TakeHeldItem()
        {
            KitchenItemInstance taken = HeldItem;
            HeldItem = null;
            if (carryVisual != null)
            {
                carryVisual.Refresh(null);
            }

            RefreshPromptAndNotify();
            return taken;
        }

        private void UpdateTargetFocus()
        {
            Vector3 probeCenter = transform.position + transform.forward * reachDistance + Vector3.up * 0.6f;
            int hitCount = Physics.OverlapSphereNonAlloc(probeCenter, reachRadius, _overlapBuffer, interactableMask);

            IInteractable bestTarget = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                IInteractable candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null)
                {
                    continue;
                }

                Vector3 closest = col.ClosestPoint(probeCenter);
                float dist = Vector3.SqrMagnitude(closest - probeCenter);

                // Prefer targets that are currently valid to interact with.
                float score = candidate.CanInteract(this) ? dist : dist + 100f;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = candidate;
                }
            }

            if (!ReferenceEquals(bestTarget, _currentTarget))
            {
                if (_currentTarget != null)
                {
                    _currentTarget.SetHighlighted(false);
                }

                _currentTarget = bestTarget;
                if (_currentTarget != null)
                {
                    _currentTarget.SetHighlighted(true);
                }

                RefreshPromptAndNotify();
            }
            else
            {
                string nextPrompt = ResolveCurrentPrompt();
                if (nextPrompt != _currentPrompt)
                {
                    _currentPrompt = nextPrompt;
                    OnInteractionStateChanged?.Invoke();
                }
            }
        }

        private void RefreshPromptAndNotify()
        {
            _currentPrompt = ResolveCurrentPrompt();
            OnInteractionStateChanged?.Invoke();
        }

        private string ResolveCurrentPrompt()
        {
            if (_currentTarget != null && _currentTarget.CanInteract(this))
            {
                return _currentTarget.GetActionLabel(this);
            }

            return string.Empty;
        }

        private void HandleEditorInteractShortcut()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                TryInteract();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
            {
                TryInteract();
            }
#endif
        }
    }
}
