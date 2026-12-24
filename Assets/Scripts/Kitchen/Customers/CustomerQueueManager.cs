using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Spawns customers, maintains the cashier queue, assigns dining seats, and tracks earnings.
	/// </summary>
	public class CustomerQueueManager : MonoBehaviour
	{
		[Header("Spawning")]
		[SerializeField] private RecipeDefinition[] menuRecipes;
		[SerializeField] private Transform spawnPoint;
		[SerializeField] private Transform exitPoint;
		[SerializeField] private Transform[] queueSlots;
		[SerializeField] private DiningTable[] diningTables;
		[SerializeField, Min(1f)] private float spawnInterval = 6f;
		[SerializeField] private Material customerBodyMaterial;
		[SerializeField] private Font uiFont;

		[Header("NPC Skins (Opsional)")]
		[SerializeField] private GameObject[] npcVisualPrefabs;
		[SerializeField] private Material[] npcSkinMaterials;

		[Header("NPC Movement, Ground & Sitting")]
		[SerializeField, Min(0.3f)] private float npcWalkSpeed = 1.6f;
		[SerializeField, Min(0.2f)] private float npcWalkAnimReferenceSpeed = 1.6f;
		[SerializeField] private float npcGroundOffsetY = 0.15f;
		[SerializeField] private Vector3 npcSitPositionOffset = Vector3.zero;
		[SerializeField] private float npcSitRotationOffsetY = 0f;

		[Header("NPC Carry Dish")]
		[SerializeField] private Vector3 npcCarryLocalOffset = new Vector3(0f, 1.05f, 0.45f);
		[SerializeField, Min(0.1f)] private float npcCarryItemScale = 1f;
		[SerializeField] private bool hideCarriedDishWhileEating = true;
		

		[Header("Order Delay (Mikir), Dialog Indo & Double Order")]
		[SerializeField, Min(0f)] private float orderThinkMinSeconds = 1.2f;
		[SerializeField, Min(0f)] private float orderThinkMaxSeconds = 3.5f;
		[SerializeField] private bool enableDoubleOrder = true;
		[SerializeField, Range(0f, 1f)] private float doubleOrderChance = 0.25f;
		[SerializeField, Range(1, 3)] private int maxOrderQuantity = 2;
		[SerializeField, Range(0f, 1f)] private float partialOrderPatienceBonus = 0.35f;
		[Tooltip("Gunakan {menu} untuk nama menu dan {qty} untuk jumlah porsi.")]
		[SerializeField] private Color menuHighlightColor = new Color32(201, 74, 56, 255); // Terracotta hangat
		[SerializeField] private string[] orderDialogTemplates =
		{
			"Bang, {menu}nya {qty} ya, jangan pedes!",
			"Mas, {menu} {qty} porsi, telurnya setengah mateng!",
			"Pesen {menu} {qty} bungkus, sambalnya dipisah ya!",
			"{menu} {qty} ya bang, lagi laper banget nih!",
			"Mas, {menu} {qty} dong, porsi kenyang!",
			"{menu} {qty}, Kang! Cepet ya."
		};

		[SerializeField] private string[] priceyChatterLines =
		{
			"Waduh, naik harga lagi nih...",
			"Mahal amat bang, skip dulu deh!",
			"Aduh, dompet nangis liat harganya.",
			"Belum gajian bang, cari yang murah aja!"
		};

		[Header("Overhead UI Settings")]
		[Tooltip("Dipakai jika prefab NPC tidak memiliki child bernama 'OverheadUiPoint'.")]
		[SerializeField] private Vector3 overheadUiOffset = new Vector3(0f, 2.35f, 0f);
		[SerializeField, Min(0.002f)] private float overheadUiScale = 0.012f;
		[SerializeField] private Vector2 overheadUiSize = new Vector2(286f, 94f);
		[SerializeField, Range(12, 32)] private int overheadFontSize = 18;
		[SerializeField] private Sprite overheadBubbleSprite;
		[SerializeField] private Sprite overheadTrackSprite;
		[SerializeField] private Sprite overheadFillSprite;

		public static CustomerQueueManager ActiveInstance { get; private set; }

		private readonly List<CustomerAgent> _queue = new List<CustomerAgent>();
		private static Sprite _cachedWhiteSprite;
		private float _spawnTimer = 0.2f;
		private float _spawnInterval = 6f;
		private float _patienceMultiplier = 1f;
		private bool _spawningEnabled = true;
		private int _serveComboCount;
		private float _lastServeTime = -99f;
		private float _lastPriceyToastTime = -99f;
		private int _lastNpcSkinIndex = -1;
		[SerializeField] private StoreRatingManager ratingManager;
		[SerializeField] private MenuProgressionManager menuProgression;
		[SerializeField] private CustomerFlowEventManager eventManager;

		public int ServiceCombo { get; private set; }

		public int Money { get; private set; }
		public bool SpawningEnabled
		{
			get => _spawningEnabled;
			set => _spawningEnabled = value;
		}
		public int ServedCount { get; private set; }
		public int LostCount { get; private set; }
		public int QueueCount => _queue.Count;
		public IReadOnlyList<CustomerAgent> ActiveQueue => _queue;
		public RecipeDefinition[] MenuRecipes => menuRecipes;

		public string FrontOrderName
		{
			get
			{
				if (_queue.Count == 0 || _queue[0] == null) return "-";
				CustomerAgent front = _queue[0];
				if (front.IsThinkingOrder) return "Mikir...";
				if (front.RequestedRecipe == null) return "-";
				return front.RequestedQuantity > 1
					? $"{front.RequestedRecipe.DisplayName} ({front.DeliveredQuantity}/{front.RequestedQuantity})"
					: front.RequestedRecipe.DisplayName;
			}
		}

		public event Action OnStatsChanged;

		private void Awake()
		{
			ActiveInstance = this;
			_spawnInterval = spawnInterval;
			if (eventManager == null) eventManager = FindAnyObjectByType<CustomerFlowEventManager>();
		}

		private void OnDestroy()
		{
			if (ActiveInstance == this)
			{
				ActiveInstance = null;
			}
		}

		private void Update()
		{
			if (!_spawningEnabled) return;
			if (menuRecipes == null || menuRecipes.Length == 0 || queueSlots == null || queueSlots.Length == 0) return;
			if (_queue.Count >= queueSlots.Length) return;

			_spawnTimer -= Time.deltaTime;
			if (_spawnTimer <= 0f)
			{
				SpawnCustomer();
				_spawnTimer = _spawnInterval;
			}
		}

		public void Configure(
			RecipeDefinition[] recipes,
			Transform spawn,
			Transform exit,
			Transform[] slots,
			DiningTable[] tables,
			Material bodyMat,
			Font font)
		{
			menuRecipes = recipes;
			spawnPoint = spawn;
			exitPoint = exit;
			queueSlots = slots;
			diningTables = tables;
			customerBodyMaterial = bodyMat;
			uiFont = font;
			_spawnInterval = spawnInterval;
		}

		public void ApplyDifficulty(float spawnIntervalSeconds, float patienceMultiplier)
		{
			_spawnInterval = Mathf.Max(1f, spawnIntervalSeconds);
			_patienceMultiplier = Mathf.Clamp(patienceMultiplier, 0.25f, 3f);
		}

		public void SetMoney(int amount)
		{
			Money = Mathf.Max(0, amount);
			OnStatsChanged?.Invoke();
		}

		public bool TrySpendMoney(int amount)
		{
			if (amount < 0 || Money < amount) return false;
			SetMoney(Money - amount);
			return true;
		}

		public void SetRatingManager(StoreRatingManager manager) => ratingManager = manager;
		public void SetMenuProgression(MenuProgressionManager manager) => menuProgression = manager;
		public void ResetSpawnTimer(float seconds) => _spawnTimer = Mathf.Max(0f, seconds);
		public void NotifyCustomerOrderReady() => OnStatsChanged?.Invoke();

		public void ClearAllCustomers()
		{
			_queue.Clear();

			if (diningTables != null)
			{
				for (int i = 0; i < diningTables.Length; i++)
				{
					diningTables[i]?.ResetOccupancy();
				}
			}

			CustomerAgent[] agents = UnityEngine.Object.FindObjectsByType<CustomerAgent>(FindObjectsSortMode.None);
			for (int i = 0; i < agents.Length; i++)
			{
				if (agents[i] != null)
				{
					UnityEngine.Object.Destroy(agents[i].gameObject);
				}
			}

			OnStatsChanged?.Invoke();
		}

		public bool CanServeFrontCustomer(RecipeDefinition dishRecipe)
		{
			if (_queue.Count == 0 || dishRecipe == null) return false;
			CustomerAgent front = _queue[0];
			return front != null
				&& front.IsReadyToBeServed
				&& front.RequestedRecipe == dishRecipe;
		}

		public void ServeFrontCustomer(KitchenItemInstance dish)
		{
			if (_queue.Count == 0 || dish == null || dish.Recipe == null) return;

			CustomerAgent front = _queue[0];
			if (front == null || !front.IsReadyToBeServed) return;

			var qSys = CookingQualitySystem.Instance;
			int sellPrice = GameSessionManager.Instance != null
				? GameSessionManager.Instance.GetMenuPrice(dish.Recipe.RecipeId, dish.Recipe.SellPrice)
				: (qSys != null
					? qSys.GetMenuPrice(dish.Recipe.RecipeId, dish.Recipe.SellPrice)
					: dish.Recipe.SellPrice);

			int dishGrade = CookingQualitySystem.RoundDishGrade(dish.EffectiveStar);
			float preServePatience = front.PatienceRatio;
			bool isFastService = preServePatience > 0.50f && dish.State != KitchenItemState.Burned;

			// Update ServiceCombo streak (fast serve >50% patience increments; burned or slow serve resets)
			if (dish.State == KitchenItemState.Burned)
			{
				ServiceCombo = 0;
				_serveComboCount = 0;
			}
			else if (isFastService)
			{
				ServiceCombo++;
				_serveComboCount = ServiceCombo;
				_lastServeTime = Time.time;
			}
			else
			{
				ServiceCombo = 0;
				_serveComboCount = 0;
			}

			float comboTipRate = ServiceCombo >= 2 ? Mathf.Min(0.30f, ServiceCombo * 0.05f) : 0f;
			float eventTipBonus = eventManager != null ? eventManager.CurrentTipBonusMultiplier : 0f;

			int tip = 0;
			if (dish.State != KitchenItemState.Burned)
			{
				float tipRate = comboTipRate + eventTipBonus;
				float gradeTipChance = dishGrade >= 3 ? 0.20f : (dishGrade == 2 ? 0.10f : 0f);
				if (gradeTipChance > 0f && UnityEngine.Random.value <= gradeTipChance)
				{
					tipRate += dishGrade >= 3 ? 0.15f : 0.10f;
				}
				if (tipRate > 0f)
				{
					tip = Mathf.Max(1000, Mathf.RoundToInt((sellPrice * tipRate) / 500f) * 500);
				}
			}

			Money += sellPrice + tip;
			AudioManager.Instance?.PlayComboSfx(AudioManager.Instance.cashRegister, ServiceCombo);

			if (GameSessionManager.Instance != null)
			{
				int estHpp = GameSessionManager.Instance.EstimateRecipeHpp(dish.Recipe, dishGrade);
				GameSessionManager.Instance.RecordDishSold(sellPrice + tip, estHpp);
			}

			DishTasteTier tier = dish.QualityData.Tier;
			string floatMsg;
			Color floatColor;
			float floatSize;
			if (tier == DishTasteTier.Mantap)
			{
				floatMsg = $"+Rp{sellPrice:N0}\nMantap!";
				floatColor = new Color(1f, 0.86f, 0.18f);
				floatSize = 1.22f;
			}
			else if (tier == DishTasteTier.Enak)
			{
				floatMsg = $"+Rp{sellPrice:N0}\nEnak!";
				floatColor = new Color(0.45f, 0.96f, 0.42f);
				floatSize = 1.16f;
			}
			else
			{
				floatMsg = $"+Rp{sellPrice:N0}";
				floatColor = new Color(0.28f, 0.90f, 0.42f);
				floatSize = 1.14f;
			}
			WorldFloatingText.Spawn(front.transform.position + Vector3.up * 1.9f, floatMsg, floatColor, 1.1f, floatSize);
			if (ServiceCombo >= 2)
			{
				int pct = Mathf.RoundToInt(comboTipRate * 100f);
				WorldFloatingText.Spawn(
					front.transform.position + Vector3.up * 2.85f,
					$"COMBO x{ServiceCombo}! +Tip {pct}%",
					new Color(1f, 0.84f, 0.14f),
					1.35f,
					1.24f);
			}
			else if (tip > 0)
			{
				WorldFloatingText.Spawn(front.transform.position + Vector3.up * 2.45f, $"+Rp{tip:N0} Tip!", new Color(1f, 0.86f, 0.16f), 1.25f, 1.18f);
			}

			// Setor bertahap untuk double order: jika belum lengkap, NPC tetap menunggu porsi berikutnya
			bool orderCompleted = front.TryReceiveDishPortion(partialOrderPatienceBonus);
			if (!orderCompleted)
			{
				OnStatsChanged?.Invoke();
				return;
			}

			float patienceRatio = front.PatienceRatio;
			_queue.RemoveAt(0);
			ServedCount++;
			GameSessionManager.Instance?.RecordCustomerSatisfied();
			PrologObjectiveManager.Instance?.NotifyCustomerServed();

			if (ratingManager != null)
			{
				float foodReview = qSys != null
					? qSys.CalculateReviewScore(dish.QualityData, sellPrice, dishGrade)
					: Mathf.Clamp(Mathf.Lerp(1f, 10f, Mathf.Clamp01(dish.Freshness / 100f)) + (dishGrade >= 3 ? 1.0f : (dishGrade == 2 ? 0.5f : 0f)), 1f, 10f);
				float serviceReview = Mathf.Lerp(1f, 10f, Mathf.Clamp01(patienceRatio));
				float reviewScore = foodReview * 0.7f + serviceReview * 0.3f;
				ratingManager.RecordServedCustomer(reviewScore);
			}

			TryReserveAnySeat(out DiningTable table, out Transform seat);
			front.AcceptDishAndSeat(table, seat, dish);
			ShiftQueueForward();
			OnStatsChanged?.Invoke();
		}

		public int AdvanceServeCombo()
		{
			return ServiceCombo;
		}

		public void ResetServiceCombo()
		{
			if (ServiceCombo == 0 && _serveComboCount == 0) return;
			ServiceCombo = 0;
			_serveComboCount = 0;
			OnStatsChanged?.Invoke();
		}

		public void NotifyCustomerTimedOut(CustomerAgent agent)
		{
			if (_queue.Remove(agent))
			{
				ServiceCombo = 0;
				_serveComboCount = 0;
				LostCount++;
				GameSessionManager.Instance?.RecordCustomerLost();
				ratingManager?.RecordWalkout();
				ShiftQueueForward();
				OnStatsChanged?.Invoke();
			}
		}

		private void SpawnCustomer()
		{
			int slotIndex = _queue.Count;
			RecipeDefinition[] availableRecipes = menuProgression != null
				? menuProgression.GetOrderableRecipes()
				: menuRecipes;

			if (availableRecipes == null || availableRecipes.Length == 0) return;

			RecipeDefinition recipe = PickRecipeForCurrentEvent(availableRecipes);
			// Cek minat pelanggan terhadap harga menu; jika kemahalan (atau Tanggal Tua sensitif harga), calon pelanggan batal masuk!
			var qSys = CookingQualitySystem.Instance;
			if (qSys != null)
			{
				float demandChance = qSys.GetPriceDemandChance(recipe);
				float sensitivity = eventManager != null ? eventManager.CurrentPriceSensitivityMultiplier : 1f;
				if (sensitivity > 1.01f && demandChance < 0.99f)
				{
					demandChance = Mathf.Pow(Mathf.Clamp01(demandChance), sensitivity);
				}

				if (UnityEngine.Random.value > demandChance)
				{
					if (spawnPoint != null && Time.time - _lastPriceyToastTime >= 6f && priceyChatterLines != null && priceyChatterLines.Length > 0)
					{
						_lastPriceyToastTime = Time.time;
						string complaint = priceyChatterLines[UnityEngine.Random.Range(0, priceyChatterLines.Length)];
						WorldFloatingText.Spawn(spawnPoint.position + Vector3.up * 2.1f, complaint, new Color(0.95f, 0.45f, 0.35f), 1.4f, 0.92f);
					}
					return;
				}
			}

			GameObject go = new GameObject($"Customer_{ServedCount + LostCount + _queue.Count + 1}");
			go.transform.position = spawnPoint != null ? spawnPoint.position : Vector3.zero;

			Transform overheadAnchor = null;
			GameObject visualPrefab = PickRandomNpcPrefab();
			if (visualPrefab != null)
			{
				GameObject body = Instantiate(visualPrefab, go.transform);
				body.name = "Body";
				body.transform.localPosition = Vector3.zero;
				body.transform.localRotation = Quaternion.identity;

				Collider[] cols = body.GetComponentsInChildren<Collider>(true);
				for (int i = 0; i < cols.Length; i++)
				{
					cols[i].enabled = false;
				}

				if (npcSkinMaterials != null && npcSkinMaterials.Length > 0)
				{
					NpcSkinRandomizer randomizer = body.GetComponent<NpcSkinRandomizer>();
					if (randomizer == null)
					{
						randomizer = body.AddComponent<NpcSkinRandomizer>();
					}
					randomizer.SetSkinMaterials(npcSkinMaterials);
					_lastNpcSkinIndex = randomizer.ApplyRandomSkin(_lastNpcSkinIndex);
				}

				overheadAnchor = FindChildByName(body.transform, "OverheadUiPoint");
			}
			else
			{
				GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
				body.name = "Body";
				body.transform.SetParent(go.transform, false);
				body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
				body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
				if (customerBodyMaterial != null)
				{
					body.GetComponent<Renderer>().sharedMaterial = customerBodyMaterial;
				}
				Destroy(body.GetComponent<Collider>());
			}

			CreateCustomerOverheadUI(go.transform, overheadAnchor, out Transform canvasTransform, out Text label, out Image badge, out Image patienceBar);

			int qty = RollOrderQuantity();
			string dialog = BuildOrderDialog(recipe, qty);
			float thinkTime = UnityEngine.Random.Range(
				Mathf.Min(orderThinkMinSeconds, orderThinkMaxSeconds),
				Mathf.Max(orderThinkMinSeconds, orderThinkMaxSeconds));

			CustomerAgent agent = go.AddComponent<CustomerAgent>();
			agent.ConfigureMovementAndSitting(
				npcWalkSpeed,
				npcWalkAnimReferenceSpeed,
				npcGroundOffsetY,
				npcSitPositionOffset,
				npcSitRotationOffsetY,
				npcCarryLocalOffset,
				npcCarryItemScale,
				hideCarriedDishWhileEating);
			// Di dalam SpawnCustomer() -> pemanggilan agent.Initialize(...):
			agent.Initialize(
				this,
				recipe,
				queueSlots[slotIndex],
				exitPoint,
				canvasTransform,
				label,
				badge,
				patienceBar,
				_patienceMultiplier,
				qty,
				dialog,
				thinkTime,
				slotIndex == 0);

			_queue.Add(agent);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.customerBell);
			OnStatsChanged?.Invoke();
		}

		private RecipeDefinition PickRecipeForCurrentEvent(RecipeDefinition[] availableRecipes)
		{
			if (availableRecipes == null || availableRecipes.Length == 0) return null;
			if (eventManager == null) eventManager = FindAnyObjectByType<CustomerFlowEventManager>();

			bool boostWarm = eventManager != null && eventManager.BoostWarmDishes;
			bool preferCheap = eventManager != null && eventManager.CurrentPriceSensitivityMultiplier > 1.2f;

			if (!boostWarm && !preferCheap)
			{
				return availableRecipes[UnityEngine.Random.Range(0, availableRecipes.Length)];
			}

			// Weighted pick favoring warm/soupy dishes during Hujan Deras or affordable dishes during Tanggal Tua
			float totalWeight = 0f;
			for (int i = 0; i < availableRecipes.Length; i++)
			{
				totalWeight += GetRecipeEventWeight(availableRecipes[i], boostWarm, preferCheap);
			}

			float roll = UnityEngine.Random.value * Mathf.Max(0.01f, totalWeight);
			for (int i = 0; i < availableRecipes.Length; i++)
			{
				roll -= GetRecipeEventWeight(availableRecipes[i], boostWarm, preferCheap);
				if (roll <= 0f) return availableRecipes[i];
			}

			return availableRecipes[0];
		}

		private static float GetRecipeEventWeight(RecipeDefinition recipe, bool boostWarm, bool preferCheap)
		{
			if (recipe == null) return 0f;
			float w = 1f;
			string id = recipe.RecipeId ?? string.Empty;

			if (boostWarm && (id.Contains("mie") || id.Contains("bakso") || id.Contains("kwetiau") || id.Contains("capcay") || id.Contains("sayur") || id.Contains("sapi")))
			{
				w *= 2.4f;
			}

			if (preferCheap && recipe.SellPrice <= 22000)
			{
				w *= 2.0f;
			}

			return w;
		}

		private int RollOrderQuantity()
		{
			bool bulkMorning = false;
			if (eventManager != null && eventManager.BulkMorningOrders)
			{
				float hour = GameSessionManager.Instance != null ? GameSessionManager.Instance.CurrentData.currentTimeMinutes / 60f : 8f;
				bulkMorning = hour >= 5.5f && hour <= 11f;
			}

			if (bulkMorning)
			{
				float bulkRoll = UnityEngine.Random.value;
				if (bulkRoll <= 0.65f) return UnityEngine.Random.Range(2, 4);
				return 1;
			}

			if (!enableDoubleOrder || maxOrderQuantity <= 1) return 1;
			if (UnityEngine.Random.value <= doubleOrderChance)
			{
				return UnityEngine.Random.Range(2, maxOrderQuantity + 1);
			}

			return 1;
		}

		private string BuildOrderDialog(RecipeDefinition recipe, int qty)
		{
			string menuName = recipe != null ? recipe.DisplayName : "Menu";
			string hex = ColorUtility.ToHtmlStringRGB(menuHighlightColor);
			string coloredMenu = $"<color=#{hex}>{menuName}</color>";

			if (orderDialogTemplates == null || orderDialogTemplates.Length == 0)
			{
				return $"{coloredMenu} {qty}, Mas!";
			}

			string tpl = orderDialogTemplates[UnityEngine.Random.Range(0, orderDialogTemplates.Length)];
			if (string.IsNullOrWhiteSpace(tpl))
			{
				return $"{coloredMenu} {qty}, Mas!";
			}

			return tpl.Replace("{menu}", coloredMenu).Replace("{qty}", qty.ToString());
		}

		private static Transform FindChildByName(Transform root, string targetName)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (string.Equals(child.name, targetName, StringComparison.OrdinalIgnoreCase))
				{
					return child;
				}

				Transform nested = FindChildByName(child, targetName);
				if (nested != null) return nested;
			}

			return null;
		}

		private GameObject PickRandomNpcPrefab()
		{
			if (npcVisualPrefabs == null || npcVisualPrefabs.Length == 0) return null;

			int start = UnityEngine.Random.Range(0, npcVisualPrefabs.Length);
			for (int i = 0; i < npcVisualPrefabs.Length; i++)
			{
				GameObject candidate = npcVisualPrefabs[(start + i) % npcVisualPrefabs.Length];
				if (candidate != null) return candidate;
			}

			return null;
		}

		private void CreateCustomerOverheadUI(
			Transform parent,
			Transform customAnchor,
			out Transform canvasTransform,
			out Text label,
			out Image badge,
			out Image patienceBar)
		{
			GameObject canvasGo = new GameObject("OrderBubbleCanvas", typeof(Canvas));
			if (customAnchor != null)
			{
				canvasGo.transform.SetParent(customAnchor, false);
				canvasGo.transform.localPosition = Vector3.zero;
			}
			else
			{
				canvasGo.transform.SetParent(parent, false);
				canvasGo.transform.localPosition = overheadUiOffset;
			}

			canvasGo.transform.localScale = Vector3.one * overheadUiScale;

			Canvas canvas = canvasGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.sortingOrder = 55;

			RectTransform rootRect = canvasGo.GetComponent<RectTransform>();
			rootRect.sizeDelta = overheadUiSize;

			Sprite bubbleSpr = overheadBubbleSprite != null ? overheadBubbleSprite : RuntimeUiFactory.CozyBubbleSprite;
			Sprite trackSpr = overheadTrackSprite != null ? overheadTrackSprite : RuntimeUiFactory.CozyTrackSprite;
			Sprite fillSpr = overheadFillSprite != null ? overheadFillSprite : RuntimeUiFactory.WhiteSprite;

			GameObject bgGo = new GameObject("BubbleBg", typeof(Image));
			bgGo.transform.SetParent(canvasGo.transform, false);
			RectTransform bgRect = bgGo.GetComponent<RectTransform>();
			bgRect.anchorMin = Vector2.zero;
			bgRect.anchorMax = Vector2.one;
			bgRect.offsetMin = Vector2.zero;
			bgRect.offsetMax = Vector2.zero;
			Image bgImg = bgGo.GetComponent<Image>();
			bgImg.sprite = bubbleSpr;
			bgImg.type = Image.Type.Sliced;
			bgImg.color = Color.white;
			bgImg.raycastTarget = false;

			GameObject slotGo = new GameObject("DishSlot", typeof(Image));
			slotGo.transform.SetParent(bgGo.transform, false);
			RectTransform slotRect = slotGo.GetComponent<RectTransform>();
			slotRect.anchorMin = new Vector2(0.05f, 0.28f);
			slotRect.anchorMax = new Vector2(0.25f, 0.88f);
			slotRect.offsetMin = Vector2.zero;
			slotRect.offsetMax = Vector2.zero;
			Image slotImg = slotGo.GetComponent<Image>();
			slotImg.sprite = trackSpr;
			slotImg.type = Image.Type.Sliced;
			slotImg.color = new Color32(250, 240, 220, 255);
			slotImg.raycastTarget = false;

			GameObject badgeGo = new GameObject("DishColor", typeof(Image));
			badgeGo.transform.SetParent(slotGo.transform, false);
			RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
			badgeRect.anchorMin = Vector2.zero;
			badgeRect.anchorMax = Vector2.one;
			badgeRect.offsetMin = new Vector2(4f, 4f);
			badgeRect.offsetMax = new Vector2(-4f, -4f);
			badge = badgeGo.GetComponent<Image>();
			badge.raycastTarget = false;

			GameObject txtGo = new GameObject("OrderText", typeof(Text));
			txtGo.transform.SetParent(bgGo.transform, false);
			RectTransform txtRect = txtGo.GetComponent<RectTransform>();
			txtRect.anchorMin = new Vector2(0.28f, 0.28f);
			txtRect.anchorMax = new Vector2(0.95f, 0.90f);
			txtRect.offsetMin = Vector2.zero;
			txtRect.offsetMax = Vector2.zero;
			label = txtGo.GetComponent<Text>();
			label.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			label.fontSize = overheadFontSize;
			label.fontStyle = FontStyle.Bold;
			label.alignment = TextAnchor.MiddleLeft;
			label.horizontalOverflow = HorizontalWrapMode.Wrap;
			label.verticalOverflow = VerticalWrapMode.Truncate;
			label.color = new Color32(70, 42, 22, 255);
			label.supportRichText = true;
			label.raycastTarget = false;

			GameObject barBg = new GameObject("PatienceBg", typeof(Image), typeof(RectMask2D));
			barBg.transform.SetParent(bgGo.transform, false);
			RectTransform barBgRect = barBg.GetComponent<RectTransform>();
			barBgRect.anchorMin = new Vector2(0.05f, 0.10f);
			barBgRect.anchorMax = new Vector2(0.95f, 0.22f);
			barBgRect.offsetMin = Vector2.zero;
			barBgRect.offsetMax = Vector2.zero;
			Image barBgImg = barBg.GetComponent<Image>();
			barBgImg.sprite = trackSpr;
			barBgImg.type = Image.Type.Sliced;
			barBgImg.color = new Color32(230, 213, 184, 255);
			barBgImg.raycastTarget = false;

			GameObject barFill = new GameObject("PatienceFill", typeof(Image));
			barFill.transform.SetParent(barBg.transform, false);
			RectTransform barFillRect = barFill.GetComponent<RectTransform>();
			barFillRect.anchorMin = Vector2.zero;
			barFillRect.anchorMax = Vector2.one;
			barFillRect.offsetMin = new Vector2(2f, 2f);
			barFillRect.offsetMax = new Vector2(-2f, -2f);
			patienceBar = barFill.GetComponent<Image>();
			patienceBar.type = Image.Type.Filled;
			patienceBar.fillMethod = Image.FillMethod.Horizontal;
			patienceBar.fillOrigin = (int)Image.OriginHorizontal.Left;
			patienceBar.sprite = fillSpr;
			patienceBar.color = new Color32(79, 138, 91, 255);
			patienceBar.raycastTarget = false;

			canvasTransform = canvasGo.transform;
		}

		private static Sprite CreateSolidWhiteSprite()
		{
			if (_cachedWhiteSprite == null)
			{
				Texture2D tex = Texture2D.whiteTexture;
				_cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
			}

			return _cachedWhiteSprite;
		}

		private void ShiftQueueForward()
		{
			for (int i = 0; i < _queue.Count && i < queueSlots.Length; i++)
			{
				_queue[i].AssignQueueSpot(queueSlots[i], i == 0);
			}
		}

		private bool TryReserveAnySeat(out DiningTable reservedTable, out Transform reservedSeat)
		{
			if (diningTables != null)
			{
				for (int i = 0; i < diningTables.Length; i++)
				{
					if (diningTables[i] != null && diningTables[i].TryReserveSeat(out reservedSeat))
					{
						reservedTable = diningTables[i];
						return true;
					}
				}
			}

			reservedTable = null;
			reservedSeat = null;
			return false;
		}
	}
}