using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Picks one business event for each day from registered BusinessEventDefinition assets
    /// and applies flow multipliers (including dynamic peak-hour windows like Malam Minggu & Rush Hour).
    /// </summary>
    public class CustomerFlowEventManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private StoreRatingManager ratingManager;
        [SerializeField] private GameDayManager dayManager;

        [Header("Indonesian Calendar Events (Assets/Data/Events/)")]
        [SerializeField] private BusinessEventDefinition[] eventPool;

        [Header("Base Flow")]
        [SerializeField, Min(1f)] private float baseSpawnInterval = 6f;
        [SerializeField, Min(0.1f)] private float basePatienceScale = 1f;

        private StoreRatingManager _subscribedRatingManager;
        private float _peakCheckTimer;
        private bool _lastInPeakHour;

        public event Action OnEventChanged;

        public BusinessEventDefinition CurrentEvent { get; private set; }

        public string CurrentEventName =>
            CurrentEvent != null ? CurrentEvent.displayName : "Hari Biasa";

        public string CurrentEventDescription =>
            CurrentEvent != null ? CurrentEvent.description : string.Empty;

        public string CurrentEventBadge =>
            CurrentEvent != null && !string.IsNullOrWhiteSpace(CurrentEvent.badgeText) ? CurrentEvent.badgeText : "NORMAL";

        public string CurrentEventStrategyTip =>
            CurrentEvent != null ? CurrentEvent.strategyTip : string.Empty;

        public CalendarEventKind CurrentEventKind =>
            CurrentEvent != null ? CurrentEvent.eventKind : CalendarEventKind.Normal;

        public int CurrentEventMoneyDelta =>
            CurrentEvent != null ? CurrentEvent.moneyDelta : 0;

        public float CurrentTipBonusMultiplier =>
            CurrentEvent != null ? Mathf.Max(0f, CurrentEvent.tipBonusMultiplier) : 0f;

        public float CurrentPriceSensitivityMultiplier =>
            CurrentEvent != null ? Mathf.Max(0.5f, CurrentEvent.priceSensitivityMultiplier) : 1f;

        public bool BoostWarmDishes =>
            CurrentEvent != null && CurrentEvent.boostWarmDishes;

        public bool BulkMorningOrders =>
            CurrentEvent != null && CurrentEvent.bulkMorningOrders;

        public bool IsPeakHourActive => _lastInPeakHour;

        public float BaseSpawnInterval => baseSpawnInterval;
        public float BasePatienceScale => basePatienceScale;

        private void Awake()
        {
            if (eventPool != null && eventPool.Length > 0)
            {
                BusinessCalendar.RegisterEvents(eventPool);
            }
            if (dayManager == null) dayManager = FindAnyObjectByType<GameDayManager>();
        }

        private void Update()
        {
            if (CurrentEvent == null || !CurrentEvent.hasPeakHourWindow)
            {
                return;
            }

            _peakCheckTimer -= Time.deltaTime;
            if (_peakCheckTimer > 0f)
            {
                return;
            }

            _peakCheckTimer = 0.5f;
            float hour = ResolveCurrentHour();
            bool inPeak = CurrentEvent.IsWithinPeakHours(hour);
            if (inPeak != _lastInPeakHour)
            {
                _lastInPeakHour = inPeak;
                ApplyCurrentFlow();
                OnEventChanged?.Invoke();
            }
        }

        public void Configure(
            CustomerQueueManager manager,
            StoreRatingManager rating,
            BusinessEventDefinition[] pool,
            float spawnInterval = 6f,
            float patienceScale = 1f)
        {
            queueManager = manager;
            ratingManager = rating;
            eventPool = pool;
            baseSpawnInterval = Mathf.Max(1f, spawnInterval);
            basePatienceScale = Mathf.Max(0.1f, patienceScale);
            if (eventPool != null && eventPool.Length > 0)
            {
                BusinessCalendar.RegisterEvents(eventPool);
            }
            SubscribeToRatingManager();
        }

        private void OnEnable()
        {
            SubscribeToRatingManager();
        }

        private void OnDisable()
        {
            UnsubscribeFromRatingManager();
        }

        public void RollForDay(int dayNumber)
        {
            if (eventPool != null && eventPool.Length > 0)
            {
                BusinessCalendar.RegisterEvents(eventPool);
            }

            if (queueManager == null)
            {
                Debug.LogWarning("[CustomerFlowEventManager] CustomerQueueManager reference is missing.");
                return;
            }

            CurrentEvent = dayNumber > 0
                ? BusinessCalendar.ResolveEvent(dayNumber)
                : PickEvent();

            _lastInPeakHour = CurrentEvent != null && CurrentEvent.IsWithinPeakHours(ResolveCurrentHour());
            ApplyCurrentFlow();
            OnEventChanged?.Invoke();
        }

        public void RollForDay()
        {
            RollForDay(0);
        }

        private float ResolveCurrentHour()
        {
            if (dayManager == null) dayManager = FindAnyObjectByType<GameDayManager>();
            if (dayManager != null) return dayManager.CurrentTimeMinutes / 60f;
            if (GameSessionManager.Instance != null) return GameSessionManager.Instance.CurrentData.currentTimeMinutes / 60f;
            return 10f;
        }

        private void ApplyCurrentFlow()
        {
            if (queueManager == null)
            {
                return;
            }

            float spawnInterval = baseSpawnInterval;
            float patienceScale = basePatienceScale;

            if (CurrentEvent != null)
            {
                float eventSpawnMult = _lastInPeakHour && CurrentEvent.hasPeakHourWindow
                    ? CurrentEvent.peakSpawnIntervalMultiplier
                    : CurrentEvent.spawnIntervalMultiplier;
                spawnInterval *= eventSpawnMult;
                patienceScale *= CurrentEvent.patienceMultiplier;
            }

            if (ratingManager != null)
            {
                spawnInterval *= ratingManager.PopularitySpawnMultiplier;
            }

            queueManager.ApplyDifficulty(spawnInterval, patienceScale);
        }

        private BusinessEventDefinition PickEvent()
        {
            if (eventPool == null || eventPool.Length == 0)
            {
                return null;
            }

            float totalWeight = 0f;
            for (int i = 0; i < eventPool.Length; i++)
            {
                BusinessEventDefinition candidate = eventPool[i];
                if (candidate != null)
                {
                    totalWeight += Mathf.Max(0.1f, candidate.weight);
                }
            }

            if (totalWeight <= 0f)
            {
                return eventPool[0];
            }

            float roll = UnityEngine.Random.value * totalWeight;
            BusinessEventDefinition lastValid = null;

            for (int i = 0; i < eventPool.Length; i++)
            {
                BusinessEventDefinition candidate = eventPool[i];
                if (candidate == null) continue;

                lastValid = candidate;
                roll -= Mathf.Max(0.1f, candidate.weight);
                if (roll <= 0f) return candidate;
            }

            return lastValid;
        }

        private void SubscribeToRatingManager()
        {
            if (_subscribedRatingManager == ratingManager) return;
            UnsubscribeFromRatingManager();

            if (ratingManager != null)
            {
                ratingManager.OnRatingChanged += HandleRatingChanged;
                _subscribedRatingManager = ratingManager;
            }
        }

        private void UnsubscribeFromRatingManager()
        {
            if (_subscribedRatingManager == null) return;
            _subscribedRatingManager.OnRatingChanged -= HandleRatingChanged;
            _subscribedRatingManager = null;
        }

        private void HandleRatingChanged()
        {
            ApplyCurrentFlow();
        }
    }
}
