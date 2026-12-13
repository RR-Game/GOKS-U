using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Player needs: energy for running around and satiety that drains into hunger.
    /// Low energy slows movement, and eating a cooked dish restores both needs.
    /// </summary>
    public class PlayerVitals : MonoBehaviour
    {
        [Header("Energy")]
        [SerializeField, Min(1f)] private float maxEnergy = 100f;
        [Tooltip("Energy lost per real second while standing still.")]
        [SerializeField, Min(0f)] private float energyDecayPerSecond = 0.05f;
        [SerializeField, Min(1f)] private float movingEnergyMultiplier = 1.5f;

        [Header("Hunger")]
        [SerializeField, Min(1f)] private float maxSatiety = 100f;
        [SerializeField, Min(0f)] private float hungerDecayPerSecond = 0.04f;
        [SerializeField, Min(0f)] private float starvingExtraEnergyDrain = 0.04f;

        [Header("Eating")]
        [SerializeField, Min(0f)] private float eatSatietyRestore = 45f;
        [SerializeField, Min(0f)] private float eatEnergyRestore = 30f;

        [Header("Movement Penalty")]
        [SerializeField, Range(0.3f, 1f)] private float exhaustedSpeed = 0.55f;
        [SerializeField, Range(0.3f, 1f)] private float lowEnergySpeed = 0.80f;

        private PlayerCarryInteractor _interactor;
        private IsometricCharacterController _controller;
        private GameDayManager _dayManager;
        private float _notifyTimer;
        private float _lastNotifiedEnergy = -1f;
        private float _lastNotifiedSatiety = -1f;

        public event Action OnVitalsChanged;

        public float Energy { get; private set; }
        public float Satiety { get; private set; }

        public float Energy01 => Mathf.Clamp01(Energy / Mathf.Max(1f, maxEnergy));
        public float Satiety01 => Mathf.Clamp01(Satiety / Mathf.Max(1f, maxSatiety));

        /// <summary>0 = full, 1 = starving. Used by the "Lapar" HUD bar.</summary>
        public float Hunger01 => 1f - Satiety01;
        public float Hunger => Hunger01 * 100f;
        public bool IsExhausted => Energy01 <= 0.05f;

        private void Awake()
        {
            _interactor = GetComponent<PlayerCarryInteractor>();
            _controller = GetComponent<IsometricCharacterController>();

            Energy = maxEnergy;
            Satiety = maxSatiety;
        }

        private void Start()
        {
            _dayManager = FindAnyObjectByType<GameDayManager>();
            NotifyChanged();
        }
	    public void RefreshDayManager()
	    {
		    _dayManager = FindAnyObjectByType<GameDayManager>();
	    }

        private void Update()
        {
            if (_dayManager != null && _dayManager.State != GameDayState.Running)
            {
                ApplyMovementPenalty();
                return;
            }

            float dt = Time.deltaTime;
            float energyRate = energyDecayPerSecond;

            if (_controller != null && _controller.NormalizedSpeed > 0.08f)
            {
                energyRate *= movingEnergyMultiplier;
            }

            if (Satiety01 <= 0.15f)
            {
                energyRate += starvingExtraEnergyDrain;
            }

            Energy = Mathf.Clamp(Energy - energyRate * dt, 0f, maxEnergy);
            Satiety = Mathf.Clamp(Satiety - hungerDecayPerSecond * dt, 0f, maxSatiety);

            ApplyMovementPenalty();

            _notifyTimer -= dt;
            if (_notifyTimer <= 0f)
            {
                _notifyTimer = 0.25f;

                if (Mathf.Abs(Energy - _lastNotifiedEnergy) > 0.05f ||
                    Mathf.Abs(Satiety - _lastNotifiedSatiety) > 0.05f)
                {
                    NotifyChanged();
                }
            }
        }

        /// <summary>Called when a new business day starts (sleeping at home).</summary>
        public void StartNewDay()
        {
            Energy = maxEnergy;
            Satiety = maxSatiety * 0.85f;
            NotifyChanged();
        }

        /// <summary>Consumes the cooked dish in the player's hands.</summary>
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
            Satiety = Mathf.Min(maxSatiety, Satiety + eatSatietyRestore);
            Energy = Mathf.Min(maxEnergy, Energy + eatEnergyRestore);
            NotifyChanged();
            return true;
        }

        private void ApplyMovementPenalty()
        {
            if (_controller == null)
            {
                return;
            }

            float multiplier = 1f;

            if (Energy01 <= 0.05f)
            {
                multiplier = exhaustedSpeed;
            }
            else if (Energy01 < 0.25f)
            {
                multiplier = Mathf.Lerp(exhaustedSpeed, lowEnergySpeed, Energy01 / 0.25f);
            }
            else if (Energy01 < 0.50f)
            {
                multiplier = Mathf.Lerp(lowEnergySpeed, 1f, (Energy01 - 0.25f) / 0.25f);
            }

            _controller.SpeedMultiplier = multiplier;
        }

        private void NotifyChanged()
        {
            _lastNotifiedEnergy = Energy;
            _lastNotifiedSatiety = Satiety;
            OnVitalsChanged?.Invoke();
        }
	    /// <summary>Memulihkan energi & kenyang dari GameSessionManager / Save file.</summary>
	    public void RestoreVitals(float energy, float satiety)
	    {
		    Energy = Mathf.Clamp(energy, 0f, maxEnergy);
		    Satiety = Mathf.Clamp(satiety, 0f, maxSatiety);
		    ApplyMovementPenalty();
		    NotifyChanged();
	    }
    }
}
