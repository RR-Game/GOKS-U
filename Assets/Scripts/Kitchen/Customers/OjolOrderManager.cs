using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	public enum OjolOrderStatus
	{
		Pending,           // Baru masuk -> tampil di notif pojok kanan (timer 12s)
		Accepted,          // Diterima -> player sedang memasak (nota: Masak)
		WaitingForDriver,  // Sudah ditaruh di Counter Pickup Ojol (delay 6-12s sebelum driver spawn)
		DriverArriving     // Driver Ojol sedang berjalan ke Counter Pickup Ojol
	}

	[Serializable]
	public class OjolOrder
	{
		public int OrderId;
		public RecipeDefinition Recipe;
		public int GrossPrice;
		public int AppFeeAmount;
		public int NetPay;
		public float RatingBonus;
		public float TimeRemaining;
		public float MaxTime;
		public float DriverSpawnDelay;
		public OjolOrderStatus Status;
		public OjolDriverAgent Driver;
		public OjolPickupCounterStation Counter;
		public int CounterSlotIndex = -1;
		public KitchenItemInstance ReadyDish;

		public int TotalPay => NetPay;
	}

	/// <summary>
	/// Manages story-gated Ojol Merchant partnership, 20% app fee pricing, incoming order cadence,
	/// Counter Pickup Ojol handoff, and realistic 6–12s driver arrival spawning.
	/// </summary>
	public class OjolOrderManager : MonoBehaviour
	{
		public static OjolOrderManager Instance { get; private set; }

		[Header("References")]
		[SerializeField] private CustomerQueueManager queueManager;
		[SerializeField] private GameDayManager dayManager;
		[SerializeField] private StoreRatingManager ratingManager;
		[SerializeField] private MenuProgressionManager menuProgression;
		[SerializeField] private OjolPickupCounterStation pickupCounter;

		[Header("Story Unlock Requirements")]
		[SerializeField, Range(0.5f, 10f)] private float minRatingToUnlock = 4.8f;
		[SerializeField, Min(1)] private int minUnlockedMenusToUnlock = 3;
		[SerializeField, Min(1)] private int minDayToUnlock = 3;
		[SerializeField, Min(0)] private int ojolCounterCost = GameSaveData.DefaultOjolCounterCost;

		[Header("Driver Spawning")]
		[SerializeField] private GameObject[] npcVisualPrefabs;
		[SerializeField] private Material ojolSkinMaterial;
		[SerializeField] private Transform spawnPoint;
		[SerializeField] private Transform pickupPoint;
		[SerializeField] private Transform exitPoint;
		[SerializeField, Min(0.5f)] private float driverWalkSpeed = 1.95f;
		[SerializeField] private float driverGroundOffsetY = 0.15f;
		[SerializeField, Min(1f)] private float minDriverSpawnDelay = 6f;
		[SerializeField, Min(2f)] private float maxDriverSpawnDelay = 12f;

		[Header("Overhead UI Sprites")]
		[SerializeField] private Sprite overheadBubbleSprite;
		[SerializeField] private Sprite overheadTrackSprite;
		[SerializeField] private Sprite overheadFillSprite;
		[SerializeField] private Font uiFont;

		[Header("Order Cadence & Economics")]
		[SerializeField, Range(0.05f, 0.50f)] private float appFeeRatio = 0.20f;
		[SerializeField, Min(8f)] private float firstOrderMinDelay = 18f;
		[SerializeField, Min(10f)] private float firstOrderMaxDelay = 30f;
		[SerializeField, Min(15f)] private float minOrderInterval = 38f;
		[SerializeField, Min(20f)] private float maxOrderInterval = 68f;
		[SerializeField, Range(1, 3)] private int maxActiveOrders = 2;
		[SerializeField, Min(5f)] private float pendingAcceptSeconds = 12f;
		[SerializeField, Min(20f)] private float cookTimeoutSeconds = 75f;
		[SerializeField, Range(0.05f, 1f)] private float ratingBonusPerOrder = 0.15f;

		private readonly List<OjolOrder> _activeOrders = new List<OjolOrder>(4);
		private readonly List<RecipeDefinition> _eligibleBuffer = new List<RecipeDefinition>(16);
		private float _spawnTimer;
		private int _nextOrderId = 1;
		private bool _lastStoreOpen;
		private bool _introDialoguePlaying;

		public event Action OnOrdersChanged;

		public IReadOnlyList<OjolOrder> ActiveOrders => _activeOrders;
		public float AppFeeRatio => appFeeRatio;
		public float MinRatingToUnlock => minRatingToUnlock;
		public int MinUnlockedMenusToUnlock => minUnlockedMenusToUnlock;
		public int MinDayToUnlock => minDayToUnlock;
		public int OjolCounterCost => ojolCounterCost;

		private static readonly DialogueLine[] OjolOfferDialogue =
		{
			new DialogueLine("OJOL_01", "Bang Raka (Ojol)", "Permisi, Bang Adit! Warung abang lagi ramai dibicarain nih di Sinarjaya.", useMatchaBadge: false),
			new DialogueLine("OJOL_02", "Bang Raka (Ojol)", "Mau daftar jadi Merchant Ojol? Lumayan buat nambah orderan, potongan aplikator cuma 20%.", useMatchaBadge: false),
			new DialogueLine("OJOL_03", "Bang Raka (Ojol)", "Beli dulu Counter Pickup Ojol di HP Warung (menu Upgrade atau tab Ojol), nanti driver langsung jemput ke situ!", useMatchaBadge: false),
			new DialogueLine("OJOL_04", "Adit", "Wah mantap, Bang! Siap, nanti langsung aku siapin counter khusus Ojol.", useMatchaBadge: true)
		};

		public int PendingCount
		{
			get
			{
				int count = 0;
				for (int i = 0; i < _activeOrders.Count; i++)
				{
					if (_activeOrders[i].Status == OjolOrderStatus.Pending) count++;
				}
				return count;
			}
		}

		public OjolOrder CurrentPendingOrder
		{
			get
			{
				for (int i = 0; i < _activeOrders.Count; i++)
				{
					if (_activeOrders[i].Status == OjolOrderStatus.Pending) return _activeOrders[i];
				}
				return null;
			}
		}

		public bool AreStoryRequirementsMet(out float currentRating, out int unlockedMenus, out int currentDay)
		{
			GameSessionManager session = GameSessionManager.Instance;
			currentRating = ratingManager != null
				? ratingManager.Rating
				: (session != null && session.CurrentData != null ? session.CurrentData.rating : 0.5f);
			unlockedMenus = menuProgression != null
				? CountUnlockedMenus(menuProgression)
				: 1;
			currentDay = dayManager != null
				? dayManager.DayNumber
				: (session != null && session.CurrentData != null ? session.CurrentData.dayNumber : 1);

			return currentRating >= minRatingToUnlock
				&& unlockedMenus >= minUnlockedMenusToUnlock
				&& currentDay >= minDayToUnlock;
		}

		public bool CanAcceptIncomingOrders()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || session.CurrentData == null) return false;
			return session.CurrentData.isOjolUnlocked && session.CurrentData.hasOjolCounter;
		}

		private static int CountUnlockedMenus(MenuProgressionManager prog)
		{
			if (prog == null || prog.AllRecipes == null) return 0;
			int count = 0;
			for (int i = 0; i < prog.AllRecipes.Length; i++)
			{
				if (prog.AllRecipes[i] != null && prog.IsUnlocked(prog.AllRecipes[i])) count++;
			}
			return count;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;

			if (queueManager == null) queueManager = FindAnyObjectByType<CustomerQueueManager>();
			if (dayManager == null) dayManager = FindAnyObjectByType<GameDayManager>();
			if (ratingManager == null) ratingManager = FindAnyObjectByType<StoreRatingManager>();
			if (menuProgression == null) menuProgression = FindAnyObjectByType<MenuProgressionManager>();
			if (pickupCounter == null) pickupCounter = FindAnyObjectByType<OjolPickupCounterStation>(FindObjectsInactive.Include);

			_spawnTimer = UnityEngine.Random.Range(firstOrderMinDelay, firstOrderMaxDelay);
		}

		private void OnEnable()
		{
			if (dayManager != null) dayManager.OnStateChanged += HandleDayStateChanged;
			if (GameSessionManager.Instance != null) GameSessionManager.Instance.OnSessionDataChanged += CheckUnlockEligibility;
		}

		private void Start()
		{
			CheckUnlockEligibility();
		}

		private void OnDisable()
		{
			if (dayManager != null) dayManager.OnStateChanged -= HandleDayStateChanged;
			if (GameSessionManager.Instance != null) GameSessionManager.Instance.OnSessionDataChanged -= CheckUnlockEligibility;
			CleanupAllOrders();
		}

		private void OnDestroy()
		{
			if (Instance == this) Instance = null;
		}

		private void HandleDayStateChanged()
		{
			bool openNow = dayManager != null && dayManager.IsStoreOpen && dayManager.State == GameDayState.Running;
			if (openNow && !_lastStoreOpen)
			{
				CheckUnlockEligibility();
			}
			else if (!openNow && _lastStoreOpen)
			{
				CleanupAllOrders();
				_spawnTimer = UnityEngine.Random.Range(firstOrderMinDelay, firstOrderMaxDelay);
			}
			_lastStoreOpen = openNow;
		}

		public void CheckUnlockEligibility()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || session.CurrentData == null || _introDialoguePlaying) return;
			if (session.CurrentData.isOjolUnlocked && session.CurrentData.ojolIntroPlayed) return;

			bool met = AreStoryRequirementsMet(out _, out _, out _);
			if (!met) return;

			if (!session.CurrentData.isOjolUnlocked)
			{
				session.SetOjolUnlocked(true, markIntroPlayed: false);
			}

			if (!session.CurrentData.ojolIntroPlayed && !CozyDialogueUI.IsDialogueOpen && !session.IsTransitioning)
			{
				_introDialoguePlaying = true;
				CozyDialogueUI.GetOrCreate().ShowSequence(OjolOfferDialogue, () =>
				{
					_introDialoguePlaying = false;
					session.SetOjolUnlocked(true, markIntroPlayed: true);
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
					OnOrdersChanged?.Invoke();
				});
			}
		}

		private void Update()
		{
			bool storeOpen = dayManager != null && dayManager.IsStoreOpen && dayManager.State == GameDayState.Running;
			if (!storeOpen)
			{
				if (_activeOrders.Count > 0) CleanupAllOrders();
				return;
			}

			if (!CanAcceptIncomingOrders())
			{
				return;
			}

			float dt = Time.deltaTime;
			bool listChanged = false;

			for (int i = _activeOrders.Count - 1; i >= 0; i--)
			{
				OjolOrder order = _activeOrders[i];

				if (order.Status == OjolOrderStatus.WaitingForDriver)
				{
					order.DriverSpawnDelay -= dt;
					if (order.DriverSpawnDelay <= 0f)
					{
						order.Status = OjolOrderStatus.DriverArriving;
						order.Driver = SpawnDriver(order);
						listChanged = true;
					}
					continue;
				}

				if (order.Status == OjolOrderStatus.Pending || order.Status == OjolOrderStatus.Accepted)
				{
					order.TimeRemaining -= dt;
					if (order.TimeRemaining <= 0f)
					{
						if (order.Status == OjolOrderStatus.Accepted)
						{
							ratingManager?.RecordWalkout();
							CustomerQueueManager.ActiveInstance?.ResetServiceCombo();
							Vector3 pos = pickupCounter != null ? pickupCounter.transform.position : transform.position;
							WorldFloatingText.Spawn(pos + Vector3.up * 1.8f, "Order Ojol Batal!", new Color(0.95f, 0.35f, 0.30f));
						}
						order.Counter?.ClearOrderIfPresent(order);
						_activeOrders.RemoveAt(i);
						listChanged = true;
					}
				}
			}

			if (listChanged) OnOrdersChanged?.Invoke();

			if (_activeOrders.Count < maxActiveOrders && CurrentPendingOrder == null)
			{
				_spawnTimer -= dt;
				if (_spawnTimer <= 0f)
				{
					bool spawned = TrySpawnIncomingOrder(ignoreDemandRoll: false);
					_spawnTimer = spawned
						? UnityEngine.Random.Range(minOrderInterval, maxOrderInterval)
						: UnityEngine.Random.Range(12f, 20f);
				}
			}
		}

		public bool DebugSpawnIncomingOrder()
		{
			if (!CanAcceptIncomingOrders())
			{
				GameSessionManager.Instance?.DebugUnlockOjol(includeCounter: true);
			}
			return TrySpawnIncomingOrder(ignoreDemandRoll: true);
		}

		private bool TrySpawnIncomingOrder(bool ignoreDemandRoll)
		{
			_eligibleBuffer.Clear();
			RecipeDefinition[] pool = menuProgression != null
				? menuProgression.AllRecipes
				: (queueManager != null ? queueManager.MenuRecipes : null);

			if (pool == null || pool.Length == 0) return false;

			GameSessionManager session = GameSessionManager.Instance;
			for (int i = 0; i < pool.Length; i++)
			{
				RecipeDefinition r = pool[i];
				if (r == null) continue;
				bool unlocked = menuProgression == null || menuProgression.IsUnlocked(r);
				bool ojolEnabled = session == null || session.IsOjolMenuEnabled(r.RecipeId);
				if (unlocked && ojolEnabled)
				{
					_eligibleBuffer.Add(r);
				}
			}

			if (_eligibleBuffer.Count == 0) return false;

			RecipeDefinition recipe = _eligibleBuffer[UnityEngine.Random.Range(0, _eligibleBuffer.Count)];
			int dineInRef = recipe.SellPrice > 0 ? recipe.SellPrice : 15000;
			int ojolPrice = session != null
				? session.GetOjolMenuPrice(recipe.RecipeId, dineInRef)
				: Mathf.RoundToInt((dineInRef * 1.25f) / 1000f) * 1000;

			// Price sensitivity: too high Ojol markup lowers incoming order chance
			if (!ignoreDemandRoll)
			{
				float markupRatio = (float)ojolPrice / Mathf.Max(1000, dineInRef);
				float chance = markupRatio <= 1.25f
					? 1.0f
					: (markupRatio <= 1.45f
						? Mathf.Lerp(1.0f, 0.50f, (markupRatio - 1.25f) / 0.20f)
						: (markupRatio <= 1.75f
							? Mathf.Lerp(0.50f, 0.12f, (markupRatio - 1.45f) / 0.30f)
							: 0.04f));
				if (UnityEngine.Random.value > chance)
				{
					return false;
				}
			}

			int fee = Mathf.RoundToInt(ojolPrice * appFeeRatio);
			int netPay = Mathf.Max(0, ojolPrice - fee);

			OjolOrder order = new OjolOrder
			{
				OrderId = _nextOrderId++,
				Recipe = recipe,
				GrossPrice = ojolPrice,
				AppFeeAmount = fee,
				NetPay = netPay,
				RatingBonus = ratingBonusPerOrder,
				TimeRemaining = pendingAcceptSeconds,
				MaxTime = pendingAcceptSeconds,
				Status = OjolOrderStatus.Pending
			};

			_activeOrders.Add(order);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.customerBell, 0.85f);
			OnOrdersChanged?.Invoke();
			return true;
		}

		public bool AcceptOrder(int orderId)
		{
			OjolOrder order = FindOrder(orderId);
			if (order == null || order.Status != OjolOrderStatus.Pending) return false;

			order.Status = OjolOrderStatus.Accepted;
			order.TimeRemaining = cookTimeoutSeconds;
			order.MaxTime = cookTimeoutSeconds;

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.75f);
			KitchenEditModeController.Instance?.ShowToast($"Masak {order.Recipe.DisplayName} lalu taruh di Counter Ojol!", 2.8f);
			OnOrdersChanged?.Invoke();
			return true;
		}

		public bool RejectOrder(int orderId)
		{
			for (int i = 0; i < _activeOrders.Count; i++)
			{
				if (_activeOrders[i].OrderId == orderId && _activeOrders[i].Status == OjolOrderStatus.Pending)
				{
					_activeOrders.RemoveAt(i);
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
					OnOrdersChanged?.Invoke();
					return true;
				}
			}
			return false;
		}

		public OjolOrder FindAcceptedOrderNeedingDish(RecipeDefinition recipe)
		{
			if (recipe == null) return null;
			for (int i = 0; i < _activeOrders.Count; i++)
			{
				OjolOrder o = _activeOrders[i];
				if (o.Status == OjolOrderStatus.Accepted && o.Recipe == recipe)
				{
					return o;
				}
			}
			return null;
		}

		public void MarkOrderReadyOnCounter(OjolOrder order, KitchenItemInstance dish, OjolPickupCounterStation counter, int slotIndex)
		{
			if (order == null) return;
			order.ReadyDish = dish;
			order.Counter = counter;
			order.CounterSlotIndex = slotIndex;
			order.Status = OjolOrderStatus.WaitingForDriver;
			order.DriverSpawnDelay = UnityEngine.Random.Range(minDriverSpawnDelay, maxDriverSpawnDelay);
			order.TimeRemaining = order.DriverSpawnDelay;
			order.MaxTime = order.DriverSpawnDelay;
			OnOrdersChanged?.Invoke();
		}

		public void CompleteOrder(OjolOrder order, OjolDriverAgent driver, KitchenItemInstance dish)
		{
			if (order == null) return;
			_activeOrders.Remove(order);

			int netPay = order.NetPay;
			if (queueManager != null)
			{
				queueManager.SetMoney(queueManager.Money + netPay);
			}
			if (GameSessionManager.Instance != null)
			{
				if (queueManager == null)
				{
					GameSessionManager.Instance.CurrentData.money += netPay;
				}
				if (order.Recipe != null)
				{
					int grade = dish != null ? CookingQualitySystem.RoundDishGrade(dish.EffectiveStar) : 1;
					int estHpp = GameSessionManager.Instance.EstimateRecipeHpp(order.Recipe, grade);
					GameSessionManager.Instance.RecordDishSold(netPay, estHpp);
					GameSessionManager.Instance.RecordCustomerSatisfied();
				}
			}

			if (ratingManager != null)
			{
				ratingManager.RecordServedCustomer(9.2f);
			}

			Vector3 pos = driver != null ? driver.transform.position : transform.position;
			WorldFloatingText.Spawn(
				pos + Vector3.up * 2.25f,
				$"+Rp {netPay:N0} (Ojol)",
				new Color(0.28f, 0.92f, 0.48f),
				1.45f,
				1.18f);

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.cashRegister);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.customerHappy);
			OnOrdersChanged?.Invoke();
		}

		public void CleanupAllOrders()
		{
			for (int i = 0; i < _activeOrders.Count; i++)
			{
				if (_activeOrders[i].Driver != null) _activeOrders[i].Driver.CancelAndLeave();
			}
			pickupCounter?.ClearAllSlots();
			if (_activeOrders.Count > 0)
			{
				_activeOrders.Clear();
				OnOrdersChanged?.Invoke();
			}
		}

		private OjolOrder FindOrder(int orderId)
		{
			for (int i = 0; i < _activeOrders.Count; i++)
			{
				if (_activeOrders[i].OrderId == orderId) return _activeOrders[i];
			}
			return null;
		}

		private OjolDriverAgent SpawnDriver(OjolOrder order)
		{
			GameObject go = new GameObject($"OjolDriver_{order.OrderId}");
			Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : new Vector3(-4f, 0f, -4f);
			go.transform.position = spawnPos;

			GameObject visualPrefab = PickNpcPrefab();
			if (visualPrefab != null)
			{
				GameObject body = Instantiate(visualPrefab, go.transform);
				body.name = "Body";
				body.transform.localPosition = Vector3.zero;
				body.transform.localRotation = Quaternion.identity;

				Collider[] cols = body.GetComponentsInChildren<Collider>(true);
				for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

				if (ojolSkinMaterial != null)
				{
					Renderer[] rends = body.GetComponentsInChildren<Renderer>(true);
					for (int i = 0; i < rends.Length; i++)
					{
						if (rends[i] != null) rends[i].sharedMaterial = ojolSkinMaterial;
					}
				}
			}
			else
			{
				GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
				body.name = "Body";
				body.transform.SetParent(go.transform, false);
				body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
				body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
				Destroy(body.GetComponent<Collider>());
				if (ojolSkinMaterial != null) body.GetComponent<Renderer>().sharedMaterial = ojolSkinMaterial;
			}

			CreateOverheadBubble(go.transform, out Transform canvasTr, out Text menuTxt, out Image timerFill);

			Vector3 targetPos = order.Counter != null
				? order.Counter.GetDriverStandPosition(Mathf.Max(0, order.CounterSlotIndex))
				: (pickupPoint != null ? pickupPoint.position : spawnPos);
			Quaternion targetRot = order.Counter != null
				? order.Counter.DriverStandPoint.rotation
				: (pickupPoint != null ? pickupPoint.rotation : Quaternion.identity);

			GameObject tempAnchor = new GameObject($"OjolCounterAnchor_{order.OrderId}");
			tempAnchor.transform.position = targetPos;
			tempAnchor.transform.rotation = targetRot;
			Destroy(tempAnchor, 60f);

			OjolDriverAgent driver = go.AddComponent<OjolDriverAgent>();
			driver.InitializeForCounterPickup(
				this,
				order,
				order.Counter,
				order.CounterSlotIndex,
				tempAnchor.transform,
				exitPoint != null ? exitPoint : spawnPoint,
				canvasTr,
				menuTxt,
				timerFill,
				driverWalkSpeed,
				driverGroundOffsetY);

			return driver;
		}

		private GameObject PickNpcPrefab()
		{
			if (npcVisualPrefabs == null || npcVisualPrefabs.Length == 0) return null;
			for (int i = 0; i < npcVisualPrefabs.Length; i++)
			{
				if (npcVisualPrefabs[i] != null) return npcVisualPrefabs[i];
			}
			return null;
		}

		private void CreateOverheadBubble(Transform parent, out Transform canvasTr, out Text menuTxt, out Image timerFill)
		{
			GameObject cGo = new GameObject("OjolOverheadCanvas", typeof(RectTransform), typeof(Canvas));
			cGo.transform.SetParent(parent, false);
			cGo.transform.localPosition = new Vector3(0f, 2.45f, 0f);
			cGo.transform.localScale = Vector3.one * 0.011f;

			Canvas canvas = cGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.sortingOrder = 40;

			RectTransform cRt = cGo.GetComponent<RectTransform>();
			cRt.sizeDelta = new Vector2(220f, 88f);

			Image bg = RuntimeUiFactory.CreateImage(cGo.transform, "Bg", new Color32(251, 243, 228, 248), false);
			if (overheadBubbleSprite != null)
			{
				bg.sprite = overheadBubbleSprite;
				bg.type = overheadBubbleSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
			}
			RuntimeUiFactory.Stretch(bg.rectTransform);

			Image badge = RuntimeUiFactory.CreateImage(bg.transform, "OjolBadge", new Color32(59, 138, 85, 255), false);
			RuntimeUiFactory.SetRect(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(104f, 24f));

			Text badgeTxt = RuntimeUiFactory.CreateText(badge.transform, "BadgeTxt", "OJOL", 15, Color.white, TextAnchor.MiddleCenter);
			badgeTxt.fontStyle = FontStyle.Bold;
			if (uiFont != null) badgeTxt.font = uiFont;
			RuntimeUiFactory.Stretch(badgeTxt.rectTransform);

			menuTxt = RuntimeUiFactory.CreateText(bg.transform, "MenuTxt", "Jemput!", 17, new Color32(82, 49, 27, 255), TextAnchor.MiddleCenter);
			menuTxt.fontStyle = FontStyle.Bold;
			if (uiFont != null) menuTxt.font = uiFont;
			RuntimeUiFactory.SetRect(menuTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(-14f, -38f));

			timerFill = null;
			canvasTr = cGo.transform;
		}
	}
}
