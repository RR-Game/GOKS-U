using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Drives the day HUD (day number, realistic clock, phase, rating, event, earnings)
    /// and the end-of-day recap.
    /// </summary>
    public class DayLoopUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameDayManager dayManager;
        [SerializeField] private Text dayText;
        [SerializeField] private Text clockText;
        [SerializeField] private Text clockBannerText;
        [SerializeField] private Text phaseText;
        [SerializeField] private Text ratingText;
        [SerializeField] private Text eventText;
        [SerializeField] private Text infoText;
        [SerializeField] private Image timeFill;

        [Header("Summary")]
        [SerializeField] private GameObject summaryPanel;
        [SerializeField] private Text summaryTitle;
        [SerializeField] private Text summaryDateSubtitle;
        [SerializeField] private Text summaryBody;
        [SerializeField] private Text summaryActionLabel;

        [Header("Structured Summary Rows")]
        [SerializeField] private Text sumEarningsValue;
        [SerializeField] private Text sumTotalMoneyValue;
        [SerializeField] private Text sumRatingValue;
        [SerializeField] private Text sumAttractionValue;
        [SerializeField] private Text sumServedValue;
        [SerializeField] private Text sumLostValue;
        [SerializeField] private Text sumEventValue;
        [SerializeField] private GameObject sumEventCostRow;
        [SerializeField] private Text sumEventCostValue;

        private float _refreshTimer;
        private GameDayManager _subscribedManager;
        private Button _boundContinueButton;

        private void OnEnable()
        {
            SubscribeToManager();
            BindSummaryButtonSfx();
            RefreshAll();
        }

        private void OnDisable()
        {
            UnsubscribeFromManager();
            UnbindSummaryButtonSfx();
        }

        private void SubscribeToManager()
        {
            if (_subscribedManager == dayManager)
            {
                return;
            }

            UnsubscribeFromManager();

            if (dayManager != null)
            {
                dayManager.OnStateChanged += RefreshAll;
                _subscribedManager = dayManager;
            }
        }

        private void UnsubscribeFromManager()
        {
            if (_subscribedManager == null)
            {
                return;
            }

            _subscribedManager.OnStateChanged -= RefreshAll;
            _subscribedManager = null;
        }

        private void BindSummaryButtonSfx()
        {
            Button btn = summaryActionLabel != null ? summaryActionLabel.GetComponentInParent<Button>(true) : null;
            if (btn == _boundContinueButton) return;
            UnbindSummaryButtonSfx();
            _boundContinueButton = btn;
            if (_boundContinueButton != null)
            {
                _boundContinueButton.onClick.AddListener(HandleContinueDayClicked);
            }
        }

        private void UnbindSummaryButtonSfx()
        {
            if (_boundContinueButton != null)
            {
                _boundContinueButton.onClick.RemoveListener(HandleContinueDayClicked);
                _boundContinueButton = null;
            }
        }

        private void HandleContinueDayClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.storeOpenClose);
        }

        private void Update()
        {
            if (dayManager == null || dayManager.State != GameDayState.Running)
            {
                return;
            }

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                RefreshLive();
            }
        }

        public void Configure(
            GameDayManager manager,
            Text dayLabel,
            Text clockLabel,
            Text clockBannerLabel,
            Text phaseLabel,
            Text ratingLabel,
            Text eventLabel,
            Text infoLabel,
            Image timeFillImage,
            GameObject summaryRoot,
            Text summaryTitleLabel,
            Text summaryBodyLabel,
            Text actionLabel)
        {
            dayManager = manager;
            dayText = dayLabel;
            clockText = clockLabel;
            clockBannerText = clockBannerLabel;
            phaseText = phaseLabel;
            ratingText = ratingLabel;
            eventText = eventLabel;
            infoText = infoLabel;
            timeFill = timeFillImage;
            summaryPanel = summaryRoot;
            summaryTitle = summaryTitleLabel;
            summaryBody = summaryBodyLabel;
            summaryActionLabel = actionLabel;

            SubscribeToManager();
            BindSummaryButtonSfx();
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (dayManager == null)
            {
                return;
            }

            if (dayText != null)
            {
                dayText.text = (clockText == null && clockBannerText == null)
                    ? $"Hari {Mathf.Max(1, dayManager.DayNumber)} · {dayManager.ClockLabel}"
                    : $"HARI {Mathf.Max(1, dayManager.DayNumber)}  •  {dayManager.DateLabel}";
            }

            RefreshLive();

            bool showSummary = dayManager.State == GameDayState.Summary;
            if (summaryPanel != null)
            {
                summaryPanel.SetActive(showSummary);
            }

            if (!showSummary)
            {
                return;
            }

            if (summaryTitle != null)
            {
                summaryTitle.text = $"HARI {Mathf.Max(1, dayManager.DayNumber)} SELESAI";
            }

            float delta = dayManager.DayRatingDelta;
            string deltaLabel = Mathf.Abs(delta) < 0.05f
                ? "stabil"
                : delta > 0f ? $"naik +{delta:0.0}" : $"turun {delta:0.0}";

            if (summaryDateSubtitle != null)
            {
                summaryDateSubtitle.text =
                    $"{dayManager.FullDateLabel}  (Pekan {dayManager.CurrentDate.WeekOfMonth})";
            }

            if (sumEarningsValue != null) sumEarningsValue.text = $"Rp. {dayManager.DayEarnings:N0}";
            if (sumTotalMoneyValue != null) sumTotalMoneyValue.text = $"Rp. {dayManager.Money:N0}";
            if (sumRatingValue != null) sumRatingValue.text = $"{dayManager.Rating:0.0} / 10 ({deltaLabel})";
            if (sumAttractionValue != null) sumAttractionValue.text = $"{dayManager.CustomerFlowPercent}%";
            if (sumServedValue != null) sumServedValue.text = $"{dayManager.DayServed} orang";
            if (sumLostValue != null) sumLostValue.text = $"{dayManager.DayLost} orang";
            if (sumEventValue != null) sumEventValue.text = dayManager.CurrentEventName;

            if (sumEventCostRow != null)
            {
                bool hasCost = dayManager.DailyEventMoneyDelta != 0;
                sumEventCostRow.SetActive(hasCost);
                if (hasCost && sumEventCostValue != null)
                {
                    sumEventCostValue.text = $"Rp. {dayManager.DailyEventMoneyDelta:N0}";
                }
            }

            if (summaryBody != null)
            {
                string eventMoneyLabel = dayManager.DailyEventMoneyDelta != 0
                    ? $"\nBiaya event: Rp. {dayManager.DailyEventMoneyDelta:N0}"
                    : string.Empty;

                summaryBody.text =
                    $"{dayManager.FullDateLabel}  (Pekan {dayManager.CurrentDate.WeekOfMonth})\n" +
                    $"Omzet hari ini: Rp. {dayManager.DayEarnings:N0}\n" +
                    $"Total kas: Rp. {dayManager.Money:N0}\n\n" +
                    $"Rating toko: {dayManager.Rating:0.0}/10 ({deltaLabel})\n" +
                    $"Daya tarik pelanggan: {dayManager.CustomerFlowPercent}%\n" +
                    $"Pelanggan dilayani: {dayManager.DayServed}\n" +
                    $"Pelanggan kabur: {dayManager.DayLost}\n" +
                    $"Event: {dayManager.CurrentEventName}{eventMoneyLabel}";
            }

            if (summaryActionLabel != null)
            {
                summaryActionLabel.text = $"LANJUT KE HARI {Mathf.Max(1, dayManager.DayNumber) + 1}";
            }
        }

        private void RefreshLive()
        {
            if (dayManager == null)
            {
                return;
            }

            int earnings = dayManager.State == GameDayState.Summary
                ? dayManager.DayEarnings
                : dayManager.CurrentEarnings;

            if (infoText != null)
            {
                infoText.text = $"Omzet: Rp {earnings:N0}   |   Total: Rp {dayManager.Money:N0}";
            }

            if (eventText != null)
            {
                int eventMoney = dayManager.DailyEventMoneyDelta;
                string moneyTag = eventMoney != 0 ? $"  [Rp {eventMoney:N0}]" : string.Empty;
                eventText.text = $"Event: {dayManager.CurrentEventName}{moneyTag}";
            }

            if (phaseText != null)
            {
                phaseText.text = dayManager.PhaseLabel;
                phaseText.color = dayManager.Phase == GameDayPhase.Open
                    ? new Color(0.42f, 0.92f, 0.55f)
                    : new Color(0.95f, 0.70f, 0.30f);
            }

            if (ratingText != null)
            {
                ratingText.text = phaseText != null
                    ? $"{dayManager.RatingLabel}  |  {dayManager.CustomerFlowPercent}% pelanggan"
                    : $"★ {dayManager.Rating:0.0}";
            }

            float timeRatio = dayManager.DayProgress;

            if (timeFill != null)
            {
                timeFill.fillAmount = timeRatio;

                switch (dayManager.Phase)
                {
                    case GameDayPhase.Closed:
                        timeFill.color = new Color(0.95f, 0.55f, 0.18f);
                        break;
                    case GameDayPhase.Summary:
                        timeFill.color = new Color(0.45f, 0.48f, 0.54f);
                        break;
                    default:
                        timeFill.color = new Color(0.28f, 0.82f, 0.42f);
                        break;
                }
            }

            if (clockText != null)
            {
                clockText.text = dayManager.ClockLabel;
            }
            else if (clockBannerText == null && dayText != null)
            {
                dayText.text = $"Hari {Mathf.Max(1, dayManager.DayNumber)} · {dayManager.ClockLabel}";
            }

            if (clockBannerText != null)
            {
                string clock = dayManager.ClockLabel;
                bool isTime = clock.Length == 5 && clock[2] == ':';
                clockBannerText.text = isTime ? $"JAM {clock}" : clock;
            }
        }
    }
}
