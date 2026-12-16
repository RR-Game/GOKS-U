using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Activity-based player Energy system (hunger/satiety removed).
    /// GameSessionManager.CurrentData.playerEnergy is the Single Source of Truth across scenes;
    /// local fallback is only used when running a scene without GameSessionManager.
    /// </summary>
    public class PlayerVitals : MonoBehaviour
    {
        [Header("Energy")]
        [SerializeField, Min(1f)] private float maxEnergy = 100f;
        [Tooltip("Energy lost per real second while standing still.")]
        [SerializeField, Min(0f)] private float idleEnergyDecayPerSecond = 0.015f;
        [Tooltip("Energy lost per real second while walking.")]
        [SerializeField, Min(0f)] private float walkEnergyDecayPerSecond = 0.22f;
        [Tooltip("Extra energy lost per real second when carrying an item.")]
        [SerializeField, Min(0f)] private float carryExtraEnergyDecayPerSecond = 0.10f;

        [Header("Eating")]
        [SerializeField, Min(0f)] private float eatEnergyRestore = 18f;

        [Header("Movement Penalty")]
        [SerializeField, Range(0.3f, 1f)] private float exhaustedSpeed = 0.55f;
        [SerializeField, Range(0.3f, 1f)] private float lowEnergySpeed = 0.80f;

        private PlayerCarryInteractor _interactor;
        private IsometricCharacterController _controller;
        private GameDayManager _dayManager;
        private float _localFallbackEnergy = 100f;
        private float _notifyTimer;
        private float _lastNotifiedEnergy = -1f;

        public event Action OnVitalsChanged;

        public float Energy
        {
            get => GameSessionManager.Instance != null
                ? Mathf.Clamp(GameSessionManager.Instance.PlayerEnergy, 0f, maxEnergy)
                : Mathf.Clamp(_localFallbackEnergy, 0f, maxEnergy);
            private set
            {
                float clamped = Mathf.Clamp(value, 0f, maxEnergy);
                if (GameSessionManager.Instance != null)
                {
                    GameSessionManager.Instance.SetPlayerEnergy(clamped);
                }
                else
                {
                    _localFallbackEnergy = clamped;
                }
            }
        }

        public float MaxEnergy => maxEnergy;

        // Kept for backward compatibility with older scripts/saves
        public float Satiety => 100f;
        public float Satiety01 => 1f;
        public float Hunger01 => 0f;
        public float Hunger => 0f;

        public float Energy01 => GameSessionManager.Instance != null
            ? GameSessionManager.Instance.PlayerEnergy01
            : Mathf.Clamp01(_localFallbackEnergy / Mathf.Max(1f, maxEnergy));
        public bool IsExhausted => Energy01 <= 0.05f;

        private void Awake()
        {
            _interactor = GetComponent<PlayerCarryInteractor>();
            _controller = GetComponent<IsometricCharacterController>();
            if (GameSessionManager.Instance == null)
            {
                _localFallbackEnergy = maxEnergy;
            }
        }

        private void Start()
        {
            _dayManager = FindAnyObjectByType<GameDayManager>();
            ApplyMovementPenalty();
            NotifyChanged();
        }

        public void RefreshDayManager()
        {
            _dayManager = FindAnyObjectByType<GameDayManager>();
        }

        public void SyncMovementPenaltyFromSession()
        {
            ApplyMovementPenalty();
            NotifyChanged();
        }

        private void Update()
        {
            if (PersistentPlayer.Instance != null && PersistentPlayer.Instance.gameObject != gameObject)
            {
                return;
            }

            if (_dayManager != null && _dayManager.State != GameDayState.Running)
            {
                ApplyMovementPenalty();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool isMoving = _controller != null && _controller.NormalizedSpeed > 0.08f;
            float energyRate = isMoving ? walkEnergyDecayPerSecond : idleEnergyDecayPerSecond;

            if (isMoving && _interactor != null && _interactor.HasItem)
            {
                energyRate += carryExtraEnergyDecayPerSecond;
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.ConsumePlayerEnergy(energyRate * dt);
            }
            else
            {
                _localFallbackEnergy = Mathf.Clamp(_localFallbackEnergy - energyRate * dt, 0f, maxEnergy);
            }

            ApplyMovementPenalty();

            _notifyTimer -= dt;
            if (_notifyTimer <= 0f)
            {
                _notifyTimer = 0.25f;
                if (Mathf.Abs(Energy - _lastNotifiedEnergy) > 0.05f)
                {
                    NotifyChanged();
                }
            }
        }

        public void ConsumeEnergy(float amount)
        {
            if (amount <= 0f) return;
            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.ConsumePlayerEnergy(amount);
            }
            else
            {
                _localFallbackEnergy = Mathf.Clamp(_localFallbackEnergy - amount, 0f, maxEnergy);
            }
            ApplyMovementPenalty();
            NotifyChanged();
        }

        public void AddEnergy(float amount)
        {
            if (amount <= 0f) return;
            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.AddPlayerEnergy(amount);
            }
            else
            {
                _localFallbackEnergy = Mathf.Clamp(_localFallbackEnergy + amount, 0f, maxEnergy);
            }
            ApplyMovementPenalty();
            NotifyChanged();
        }

        /// <summary>Called when a new business day starts (sleeping at home).</summary>
        public void StartNewDay()
        {
            Energy = maxEnergy;
            ApplyMovementPenalty();
            NotifyChanged();
        }

        /// <summary>Consumes the cooked dish in the player's hands to restore energy.</summary>
        public bool TryEatHeldItem()
        {
            if (_interactor == null || !_interactor.HasItem)
            {
                return false;
            }

            KitchenItemInstance held = _interactor.HeldItem;
            if (held == null || held.State != KitchenItemState.Cooked)
            {
                return false;
            }

            _interactor.TakeHeldItem();
            AddEnergy(eatEnergyRestore);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.eatBite);
            WorldFloatingText.Spawn(
                transform.position + Vector3.up * 1.9f,
                $"+{Mathf.RoundToInt(eatEnergyRestore)} Energi",
                new Color(0.32f, 0.92f, 0.52f));
            return true;
        }

        private void ApplyMovementPenalty()
        {
            if (_controller == null)
            {
                return;
            }

            float e01 = Energy01;
            float multiplier = 1f;

            if (e01 <= 0.05f)
            {
                multiplier = exhaustedSpeed;
            }
            else if (e01 < 0.25f)
            {
                multiplier = Mathf.Lerp(exhaustedSpeed, lowEnergySpeed, e01 / 0.25f);
            }
            else if (e01 < 0.50f)
            {
                multiplier = Mathf.Lerp(lowEnergySpeed, 1f, (e01 - 0.25f) / 0.25f);
            }

            _controller.SpeedMultiplier = multiplier;
        }

        private void NotifyChanged()
        {
            _lastNotifiedEnergy = Energy;
            OnVitalsChanged?.Invoke();
        }

        /// <summary>Explicitly sets player energy (e.g., from debug menu or tests).</summary>
        public void RestoreVitals(float energy, float satiety = 100f)
        {
            Energy = energy;
            ApplyMovementPenalty();
            NotifyChanged();
        }
    }
}
