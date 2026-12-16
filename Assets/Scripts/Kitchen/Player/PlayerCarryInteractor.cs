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

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private IInteractable _currentTarget;
        private string _currentPrompt = string.Empty;

        public KitchenItemInstance HeldItem { get; private set; }
        public bool HasItem => HeldItem != null;
        public string CurrentPrompt => _currentPrompt;
        public IInteractable CurrentTarget => _currentTarget;
        public bool HasInteractableTarget => _currentTarget != null;

        public event Action OnInteractionStateChanged;

        private void Update()
        {
            if (HeldItem != null)
            {
                HeldItem.DecayFreshness(Time.deltaTime);
            }

            UpdateTargetFocus();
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
		    OnInteractionStateChanged?.Invoke();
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
