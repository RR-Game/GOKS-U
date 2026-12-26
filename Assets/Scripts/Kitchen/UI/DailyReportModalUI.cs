using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Cozy Warung Daily Report Modal built with UI Toolkit (DailyReportModal.uxml + .uss).
	/// Displays portions sold, revenue, net profit, satisfied vs lost customers, and rating delta.
	/// </summary>
	public class DailyReportModalUI : MonoBehaviour
	{
		public static DailyReportModalUI Instance { get; private set; }

		[Header("UI Toolkit Assets")]
		[SerializeField] private UIDocument uiDocument;
		[SerializeField] private PanelSettings panelSettingsAsset;
		[SerializeField] private VisualTreeAsset reportUxml;

		private VisualElement _backdrop;
		private VisualElement _card;
		private Label _subtitle;
		private Label _wakeBadge;
		private Label _valuePortions;
		private Label _valueRevenue;
		private Label _valueProfit;
		private Label _valueCustomers;
		private Label _valueRating;
		private Button _startNewDayBtn;

		private Action _onStartNewDay;
		private bool _isBuilt;
		private bool _isOpen;
		private int _animToken;

		public bool IsOpen => _isOpen;

		public static DailyReportModalUI GetOrCreate()
		{
			if (Instance != null)
			{
				Instance.EnsureBuilt();
				return Instance;
			}

			DailyReportModalUI existing = FindAnyObjectByType<DailyReportModalUI>(FindObjectsInactive.Include);
			if (existing != null)
			{
				Instance = existing;
				existing.EnsureBuilt();
				return existing;
			}

			GameObject prefab = Resources.Load<GameObject>("UI/DailyReportModal");
			if (prefab != null)
			{
				GameObject inst = Instantiate(prefab);
				inst.name = "DailyReportModalUI";
				DailyReportModalUI ui = inst.GetComponent<DailyReportModalUI>();
				if (ui != null)
				{
					Instance = ui;
					ui.EnsureBuilt();
					return ui;
				}
			}

			GameObject go = new GameObject("DailyReportModalUI");
			DailyReportModalUI created = go.AddComponent<DailyReportModalUI>();
			Instance = created;
			created.EnsureBuilt();
			return created;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			EnsureBuilt();
			HideImmediate();
		}

		private void OnDestroy()
		{
			if (_startNewDayBtn != null)
			{
				_startNewDayBtn.clicked -= HandleStartNewDayClicked;
			}
			if (Instance == this)
			{
				Instance = null;
			}
		}

		public void ConfigureAssets(PanelSettings settings, VisualTreeAsset uxml)
		{
			panelSettingsAsset = settings;
			reportUxml = uxml;
			_isBuilt = false;
			EnsureBuilt();
		}

		public void ShowReport(DailyReportSnapshot report, int wakeHour, Action onStartNewDay)
		{
			_isOpen = true;
			if (uiDocument != null && !uiDocument.enabled)
			{
				uiDocument.enabled = true;
				_isBuilt = false;
			}
			EnsureBuilt();
			_onStartNewDay = onStartNewDay;

			if (_backdrop == null)
			{
				_isOpen = false;
				Debug.LogWarning("[DailyReportModalUI] UXML DailyReportModal belum terhubung.");
				onStartNewDay?.Invoke();
				return;
			}

			if (_subtitle != null) _subtitle.text = $"Hari {Mathf.Max(1, report.DayNumber)} • Selesai";
			if (_wakeBadge != null) _wakeBadge.text = $"HARI {Mathf.Max(1, report.DayNumber) + 1} • {wakeHour:00}:00";
			if (_valuePortions != null) _valuePortions.text = $"{report.PortionsSold} porsi";
			if (_valueRevenue != null) _valueRevenue.text = $"Rp {report.Revenue:N0}";

			if (_valueProfit != null)
			{
				int profit = report.NetProfit;
				_valueProfit.text = profit >= 0
					? $"+Rp {profit:N0}"
					: $"-Rp {Mathf.Abs(profit):N0}";
				_valueProfit.RemoveFromClassList("report-value--money");
				_valueProfit.RemoveFromClassList("report-value--loss");
				_valueProfit.AddToClassList(profit >= 0 ? "report-value--money" : "report-value--loss");
			}

			if (_valueCustomers != null)
			{
				_valueCustomers.text = $"{report.CustomersSatisfied} Puas • {report.CustomersLost} Kabur";
			}

			if (_valueRating != null)
			{
				float delta = report.RatingDelta;
				string deltaLabel = Mathf.Abs(delta) < 0.05f
					? "stabil"
					: (delta > 0f ? $"+{delta:0.0}" : $"{delta:0.0}");
				_valueRating.text = $"★ {report.RatingEnd:0.0} / 10 ({deltaLabel})";
			}

			_isOpen = true;
			_animToken++;
			int token = _animToken;
			_backdrop.AddToClassList("report-backdrop--visible");
			_backdrop.style.display = DisplayStyle.Flex;
			_backdrop.pickingMode = PickingMode.Position;

			if (_card != null)
			{
				_card.RemoveFromClassList("report-card--open");
				_card.schedule.Execute(() =>
				{
					if (token == _animToken && _isOpen)
					{
						_card.AddToClassList("report-card--open");
					}
				}).StartingIn(16);
			}
		}

		public void HideImmediate()
		{
			_isOpen = false;
			_animToken++;
			if (_card != null) _card.RemoveFromClassList("report-card--open");
			if (_backdrop != null)
			{
				_backdrop.RemoveFromClassList("report-backdrop--visible");
				_backdrop.style.display = DisplayStyle.None;
				_backdrop.pickingMode = PickingMode.Ignore;
			}
			if (uiDocument != null)
			{
				uiDocument.enabled = false;
			}
		}

		private void HandleStartNewDayClicked()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.storeOpenClose);
			Action callback = _onStartNewDay;
			_onStartNewDay = null;
			HideImmediate();
			callback?.Invoke();
		}

		private void EnsureBuilt()
		{
			if (_isBuilt && _backdrop != null)
			{
				return;
			}

#if UNITY_EDITOR
			if (reportUxml == null)
			{
				reportUxml = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Toolkit/DailyReportModal.uxml");
			}
			if (panelSettingsAsset == null)
			{
				panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/DailyReportPanelSettings.asset");
				if (panelSettingsAsset == null)
				{
					panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/SmartphoneWarungPanelSettings.asset");
				}
			}
#endif

			if (uiDocument == null)
			{
				uiDocument = GetComponent<UIDocument>();
				if (uiDocument == null) uiDocument = gameObject.AddComponent<UIDocument>();
			}

			if (panelSettingsAsset != null && uiDocument.panelSettings == null)
			{
				uiDocument.panelSettings = panelSettingsAsset;
			}

			if (reportUxml != null && uiDocument.visualTreeAsset == null)
			{
				uiDocument.visualTreeAsset = reportUxml;
			}

			uiDocument.sortingOrder = 600;

			VisualElement root = uiDocument.rootVisualElement;
			if (root == null)
			{
				return;
			}

			if (root.childCount == 0 && reportUxml != null)
			{
				reportUxml.CloneTree(root);
			}

			_backdrop = root.Q<VisualElement>("ReportBackdrop");
			_card = root.Q<VisualElement>("ReportCard");
			_subtitle = root.Q<Label>("ReportSubtitle");
			_wakeBadge = root.Q<Label>("ReportWakeBadge");
			_valuePortions = root.Q<Label>("ValuePortions");
			_valueRevenue = root.Q<Label>("ValueRevenue");
			_valueProfit = root.Q<Label>("ValueProfit");
			_valueCustomers = root.Q<Label>("ValueCustomers");
			_valueRating = root.Q<Label>("ValueRating");
			_startNewDayBtn = root.Q<Button>("StartNewDayBtn");

			if (_startNewDayBtn != null)
			{
				_startNewDayBtn.focusable = false;
				_startNewDayBtn.clicked -= HandleStartNewDayClicked;
				_startNewDayBtn.clicked += HandleStartNewDayClicked;
			}

			_isBuilt = _backdrop != null;
			if (_isBuilt && !_isOpen)
			{
				HideImmediate();
			}
		}
	}
}
