using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Picks one business event for each day and applies its customer-flow multipliers.
    /// Store rating is applied on top of the event, so a popular kiosk stays busy even
    /// on quiet days and a badly rated kiosk stays quiet even during promotions.
    /// </summary>
    public class CustomerFlowEventManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private StoreRatingManager ratingManager;

        [Header("Events")]
        [SerializeField] private BusinessEventDefinition[] eventPool;

        [Header("Base Flow")]
        [SerializeField, Min(1f)] private float baseSpawnInterval = 6f;
        [SerializeField, Min(0.1f)] private float basePatienceScale = 1f;

        private StoreRatingManager _subscribedRatingManager;

        public event Action OnEventChanged;

        public BusinessEventDefinition CurrentEvent { get; private set; }

        public string CurrentEventName =>
            CurrentEvent != null ? CurrentEvent.displayName : "Hari Biasa";

        public string CurrentEventDescription =>
            CurrentEvent != null ? CurrentEvent.description : string.Empty;

        public CalendarEventKind CurrentEventKind =>
            CurrentEvent != null ? CurrentEvent.eventKind : CalendarEventKind.Normal;

        public int CurrentEventMoneyDelta =>
            CurrentEvent != null ? CurrentEvent.moneyDelta : 0;

        public float BaseSpawnInterval => baseSpawnInterval;
        public float BasePatienceScale => basePatienceScale;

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

        /// <summary>
        /// Resolves the event for a specific day number. Calendar mode is deterministic:
        /// the same date always yields the same event.
        /// </summary>
        public void RollForDay(int dayNumber)
        {
            if (queueManager == null)
            {
                Debug.LogWarning("[CustomerFlowEventManager] CustomerQueueManager reference is missing.");
                return;
            }

            CurrentEvent = dayNumber > 0
                ? BusinessCalendar.ResolveEvent(dayNumber)
                : PickEvent();

            ApplyCurrentFlow();
            OnEventChanged?.Invoke();
        }

        /// <summary>Legacy fallback used when no day number is available.</summary>
        public void RollForDay()
        {
            RollForDay(0);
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
                spawnInterval *= CurrentEvent.spawnIntervalMultiplier;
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
                if (candidate == null)
                {
                    continue;
                }

                lastValid = candidate;
                roll -= Mathf.Max(0.1f, candidate.weight);
                if (roll <= 0f)
                {
                    return candidate;
                }
            }

            return lastValid;
        }

        private void SubscribeToRatingManager()
        {
            if (_subscribedRatingManager == ratingManager)
            {
                return;
            }

            UnsubscribeFromRatingManager();

            if (ratingManager != null)
            {
                ratingManager.OnRatingChanged += HandleRatingChanged;
                _subscribedRatingManager = ratingManager;
            }
        }

        private void UnsubscribeFromRatingManager()
        {
            if (_subscribedRatingManager == null)
            {
                return;
            }

            _subscribedRatingManager.OnRatingChanged -= HandleRatingChanged;
            _subscribedRatingManager = null;
        }

        private void HandleRatingChanged()
        {
            ApplyCurrentFlow();
        }
    }
}
