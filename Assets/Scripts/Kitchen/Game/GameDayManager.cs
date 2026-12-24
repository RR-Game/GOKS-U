using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    public enum GameDayState
    {
        Idle,
        Running,
        Summary
    }

    public enum GameDayPhase
    {
        Idle,
        Closed,
        Open,
        Summary
    }

    /// <summary>
    /// Endless business day with a realistic clock. The store is opened and closed
    /// manually by the player; the clock keeps running until the day is ended or
    /// midnight is reached.
    /// </summary>
    public class GameDayManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private CustomerFlowEventManager eventManager;
        [SerializeField] private StoreRatingManager ratingManager;

        [Header("Clock (hours)")]
        [SerializeField, Range(0, 23)] private int dayStartHour = 0;

        [Tooltip("Hour reference for 24-hour cycle (24 = tengah malam).")]
        [SerializeField, Range(1, 30)] private int autoEndHour = 24;

	    [Tooltip("Real seconds for one in-game minute. 1 = 1 menit game per 1 detik nyata.")]
	    [SerializeField, Min(0.01f)] private float realSecondsPerGameMinute = 1f;
        [Header("Day Loop")]
        [SerializeField, Min(1)] private int startingDay = 1;
        [SerializeField] private bool autoStart = true;

        [Header("Fallback Flow (tanpa Event Manager)")]
        [SerializeField, Min(1f)] private float fallbackSpawnInterval = 6f;
        [SerializeField, Min(0.1f)] private float fallbackPatienceScale = 1f;

        private int _moneyAtDayStart;
        private int _servedAtDayStart;
        private int _lostAtDayStart;
        private float _ratingAtDayStart;

        public event Action OnStateChanged;

        public GameDayState State { get; private set; } = GameDayState.Idle;
        public bool IsStoreOpen { get; private set; }
        public int DayNumber { get; private set; } = 1;
        public int DayEarnings { get; private set; }
	    public float CurrentTimeMinutes { get; private set; }
	    public float RealSecondsPerGameMinute => Mathf.Max(0.01f, realSecondsPerGameMinute);

        public GameDayPhase Phase
        {
            get
            {
                if (State == GameDayState.Summary)
                {
                    return GameDayPhase.Summary;
                }

                if (State != GameDayState.Running)
                {
                    return GameDayPhase.Idle;
                }

                return IsStoreOpen ? GameDayPhase.Open : GameDayPhase.Closed;
            }
        }

        public float DayDuration => Mathf.Max(
            1f,
            (AutoEndMinutes - DayStartMinutes) * Mathf.Max(0.01f, realSecondsPerGameMinute));

        public float DayProgress
        {
            get
            {
                if (State == GameDayState.Summary)
                {
                    return 1f;
                }

                if (State != GameDayState.Running)
                {
                    return 0f;
                }

                return Mathf.Clamp01(
                    (CurrentTimeMinutes - DayStartMinutes) /
                    Mathf.Max(1f, AutoEndMinutes - DayStartMinutes));
            }
        }

        public int CurrentClockMinutes => Mathf.FloorToInt(CurrentTimeMinutes);

        public string ClockLabel
        {
            get
            {
                if (State == GameDayState.Summary)
                {
                    return "TUTUP";
                }

                if (State != GameDayState.Running)
                {
                    return "--:--";
                }

                int hour = CurrentClockMinutes / 60;
                int minute = CurrentClockMinutes % 60;
                return $"{hour:00}:{minute:00}";
            }
        }

        public string PhaseLabel
        {
            get
            {
                switch (Phase)
                {
                    case GameDayPhase.Open:
                        return "BUKA";
                    case GameDayPhase.Closed:
                        return "TUTUP";
                    case GameDayPhase.Summary:
                        return "SELESAI";
                    default:
                        return "SIAP";
                }
            }
        }

        public int CurrentEarnings =>
            queueManager != null ? Mathf.Max(0, queueManager.Money - _moneyAtDayStart) : 0;

        public int Money => queueManager != null ? queueManager.Money : 0;
        public int ServedCount => queueManager != null ? queueManager.ServedCount : 0;
        public int LostCount => queueManager != null ? queueManager.LostCount : 0;

        public int DayServed => queueManager != null
            ? Mathf.Max(0, queueManager.ServedCount - _servedAtDayStart)
            : 0;

        public int DayLost => queueManager != null
            ? Mathf.Max(0, queueManager.LostCount - _lostAtDayStart)
            : 0;

        public string CurrentEventName =>
            eventManager != null ? eventManager.CurrentEventName : "Hari Biasa";

        public string CurrentEventDescription =>
            eventManager != null ? eventManager.CurrentEventDescription : string.Empty;

        public CalendarEventKind CurrentEventKind =>
            eventManager != null ? eventManager.CurrentEventKind : CalendarEventKind.Normal;

        public int DailyEventMoneyDelta =>
            eventManager != null ? eventManager.CurrentEventMoneyDelta : 0;

        public CalendarDate CurrentDate => BusinessCalendar.GetDate(DayNumber);
        public string DateLabel => CurrentDate.ShortLabel;
        public string FullDateLabel => CurrentDate.FullLabel;
        public bool IsRedDate => CurrentDate.IsRedDate;
        public string RedDateName => CurrentDate.RedDateName;

        public float Rating => ratingManager != null ? ratingManager.Rating : 0f;
        public float DayRatingStart => _ratingAtDayStart;
        public float DayRatingDelta => ratingManager != null ? ratingManager.Rating - _ratingAtDayStart : 0f;

        public string RatingLabel =>
            ratingManager != null ? ratingManager.RatingLabel : "Rating: -";

        public int CustomerFlowPercent =>
            ratingManager != null ? ratingManager.CustomerFlowPercent : 100;

        private int DayStartMinutes => Mathf.Clamp(dayStartHour, 0, 23) * 60;

        private int AutoEndMinutes =>
            Mathf.Clamp(autoEndHour, Mathf.Clamp(dayStartHour, 0, 23) + 1, 30) * 60;

        private void Awake()
        {
            DayNumber = Mathf.Max(1, startingDay);
            CurrentTimeMinutes = DayStartMinutes;

            // Scenes generated before manual open/close did not serialize autoEndHour,
            // which would otherwise deserialize as 0 and end the day immediately.
            if (autoEndHour <= Mathf.Clamp(dayStartHour, 0, 23))
            {
                autoEndHour = 24;
            }

	        if (realSecondsPerGameMinute <= 0f)
	        {
		        realSecondsPerGameMinute = 1f;
	        }
        }

        private void Start()
        {
            if (autoStart)
            {
                bool hasActiveSession = GameSessionManager.Instance != null && GameSessionManager.Instance.HasActiveSession;
                int startDay = hasActiveSession ? Mathf.Max(1, GameSessionManager.Instance.DayNumber) : startingDay;
                BeginDay(startDay, resetVitals: !hasActiveSession);
            }
        }

        private void Update()
        {
            if (State != GameDayState.Running)
            {
                return;
            }

            CurrentTimeMinutes += Time.deltaTime / Mathf.Max(0.01f, realSecondsPerGameMinute);

            if (CurrentTimeMinutes >= 1440f)
            {
                HandleMidnightRollover();
            }
        }

        private void HandleMidnightRollover()
        {
            while (CurrentTimeMinutes >= 1440f)
            {
                CurrentTimeMinutes -= 1440f;
                DayNumber++;
            }

            if (eventManager != null)
            {
                eventManager.RollForDay(DayNumber);
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.CurrentData.dayNumber = DayNumber;
                GameSessionManager.Instance.CurrentData.currentTimeMinutes = CurrentTimeMinutes;
                GameSessionManager.Instance.SaveNow();
            }

            string notice = $"Hari {DayNumber} • Tersimpan";
            KitchenEditModeController.Instance?.ShowToast(notice, 3f);
            Debug.Log($"[GameDayManager] {notice} ({CurrentDate.FullLabel})");
            OnStateChanged?.Invoke();
        }

        public void AdvanceTimeMinutes(float deltaMinutes)
        {
            if (deltaMinutes <= 0f) return;
            CurrentTimeMinutes += deltaMinutes;
            if (CurrentTimeMinutes >= 1440f)
            {
                HandleMidnightRollover();
                return;
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.CurrentData.currentTimeMinutes = CurrentTimeMinutes;
            }
            OnStateChanged?.Invoke();
        }

        public void SetClockMinutes(float targetMinutes)
        {
            CurrentTimeMinutes = Mathf.Clamp(targetMinutes, 0f, 1439.9f);
            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.CurrentData.currentTimeMinutes = CurrentTimeMinutes;
            }
            OnStateChanged?.Invoke();
        }

        public void Configure(
            CustomerQueueManager manager,
            CustomerFlowEventManager flowEventManager,
            StoreRatingManager storeRatingManager,
            float secondsPerGameMinute = 0.125f,
            int firstDay = 1)
        {
            queueManager = manager;
            eventManager = flowEventManager;
            ratingManager = storeRatingManager;
            realSecondsPerGameMinute = Mathf.Max(0.01f, secondsPerGameMinute);
            startingDay = Mathf.Max(1, firstDay);
            DayNumber = startingDay;
            CurrentTimeMinutes = DayStartMinutes;
        }

        public void BeginDay(int day, bool resetVitals = true)
        {
            if (queueManager == null)
            {
                Debug.LogWarning("[GameDayManager] CustomerQueueManager reference is missing.");
                return;
            }

            DayNumber = Mathf.Max(1, day);
            _servedAtDayStart = queueManager.ServedCount;
            _lostAtDayStart = queueManager.LostCount;
            _ratingAtDayStart = Rating;
            DayEarnings = 0;
            CurrentTimeMinutes = DayStartMinutes;
            IsStoreOpen = false;

            if (eventManager != null)
            {
                eventManager.RollForDay(DayNumber);
            }
            else
            {
                float fallbackInterval = fallbackSpawnInterval;
                if (ratingManager != null)
                {
                    fallbackInterval *= ratingManager.PopularitySpawnMultiplier;
                }

                queueManager.ApplyDifficulty(fallbackInterval, fallbackPatienceScale);
            }

            ApplyDailyEventMoney();
            _moneyAtDayStart = queueManager.Money;

            queueManager.ClearAllCustomers();
            queueManager.SpawningEnabled = false;
            queueManager.ResetSpawnTimer(1f);

            State = GameDayState.Running;

            if (resetVitals)
            {
                GameSessionManager.Instance?.ResetDailyReportCounters();
                PlayerVitals vitals = GameSessionManager.Instance != null
                    ? GameSessionManager.Instance.GetCanonicalPlayerVitals()
                    : FindAnyObjectByType<PlayerVitals>();
                if (vitals != null)
                {
                    vitals.StartNewDay();
                }
            }

            Debug.Log(
                $"[GameDayManager] Hari {DayNumber} ({CurrentDate.FullLabel}): " +
                $"{CurrentEventName} - {CurrentEventDescription}");

            OnStateChanged?.Invoke();
        }

        private void ApplyDailyEventMoney()
        {
            if (queueManager == null || eventManager == null)
            {
                return;
            }

            int delta = eventManager.CurrentEventMoneyDelta;
            if (delta != 0)
            {
                queueManager.SetMoney(queueManager.Money + delta);
            }
        }

        /// <summary>Opens the kiosk so customers can start arriving.</summary>
        public void OpenStore()
        {
            if (State != GameDayState.Running || IsStoreOpen)
            {
                return;
            }

            IsStoreOpen = true;

            if (queueManager != null)
            {
                queueManager.SpawningEnabled = true;
                queueManager.ResetSpawnTimer(1f);
            }

            OnStateChanged?.Invoke();
        }

        /// <summary>Closes the kiosk. Current customers stay until they are served or leave.</summary>
        public void CloseStore()
        {
            if (State != GameDayState.Running || !IsStoreOpen)
            {
                return;
            }

            IsStoreOpen = false;

            if (queueManager != null)
            {
                queueManager.SpawningEnabled = false;
            }

            OnStateChanged?.Invoke();
        }

        public void ToggleStore()
        {
            if (IsStoreOpen)
            {
                CloseStore();
            }
            else
            {
                OpenStore();
            }
        }

        public void EndDay()
        {
            if (State != GameDayState.Running)
            {
                return;
            }

            IsStoreOpen = false;
            DayEarnings = CurrentEarnings;
            State = GameDayState.Summary;

            if (queueManager != null)
            {
                queueManager.SpawningEnabled = false;
                queueManager.ClearAllCustomers();
            }

            OnStateChanged?.Invoke();
        }

        /// <summary>Called by the summary button. Days always continue; no retry or fail state.</summary>
        public void ContinueFromSummary()
        {
            if (State != GameDayState.Summary)
            {
                return;
            }

            BeginDay(DayNumber + 1);
        }
	    /// <summary>Memulihkan hari & jam dari GameSessionManager tanpa mereset jam ke pagi.</summary>
	    public void RestoreDayState(int day, float timeMinutes, bool storeOpen)
	    {
		    DayNumber = Mathf.Max(1, day);
		    CurrentTimeMinutes = Mathf.Clamp(timeMinutes, 0f, 1439.9f);
		    IsStoreOpen = storeOpen;
		    State = GameDayState.Running;

		    if (eventManager != null)
		    {
			    eventManager.RollForDay(DayNumber);
		    }

		    if (queueManager != null)
		    {
			    _moneyAtDayStart = queueManager.Money;
			    _servedAtDayStart = queueManager.ServedCount;
			    _lostAtDayStart = queueManager.LostCount;
			    queueManager.SpawningEnabled = storeOpen;
		    }

		    _ratingAtDayStart = Rating;
		    OnStateChanged?.Invoke();
	    }
    }
}
