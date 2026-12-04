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
	    [SerializeField] private GameObject[] npcVisualPrefabs; // Drag prefab NPC_Karyawan, NPC_Ojol, NPC_MbaKasual

        private readonly List<CustomerAgent> _queue = new List<CustomerAgent>();
        private static Sprite _cachedWhiteSprite;
        private float _spawnTimer = 0.2f;
        private float _spawnInterval = 6f;
        private float _patienceMultiplier = 1f;
        private bool _spawningEnabled = true;
        [SerializeField] private StoreRatingManager ratingManager;
        [SerializeField] private MenuProgressionManager menuProgression;

        public int Money { get; private set; }
        public bool SpawningEnabled
        {
            get => _spawningEnabled;
            set => _spawningEnabled = value;
        }
        public int ServedCount { get; private set; }
        public int LostCount { get; private set; }
        public int QueueCount => _queue.Count;
        public RecipeDefinition[] MenuRecipes => menuRecipes;

        public string FrontOrderName =>
            _queue.Count > 0 && _queue[0].RequestedRecipe != null
                ? _queue[0].RequestedRecipe.DisplayName
                : "-";

        public event Action OnStatsChanged;

        private void Awake()
        {
            _spawnInterval = spawnInterval;
        }

        private void Update()
        {
            if (!_spawningEnabled)
            {
                return;
            }

            if (menuRecipes == null || menuRecipes.Length == 0 || queueSlots == null || queueSlots.Length == 0)
            {
                return;
            }

            if (_queue.Count >= queueSlots.Length)
            {
                return;
            }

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

        /// <summary>Applies the current day's spawn speed and patience scaling.</summary>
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
            if (amount < 0 || Money < amount)
            {
                return false;
            }

            SetMoney(Money - amount);
            return true;
        }

        public void SetRatingManager(StoreRatingManager manager)
        {
            ratingManager = manager;
        }

        public void SetMenuProgression(MenuProgressionManager manager)
        {
            menuProgression = manager;
        }

        public void ResetSpawnTimer(float seconds)
        {
            _spawnTimer = Mathf.Max(0f, seconds);
        }

        /// <summary>Removes every customer and frees all dining seats (used at day end).</summary>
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
            if (_queue.Count == 0 || dishRecipe == null)
            {
                return false;
            }

            CustomerAgent front = _queue[0];
            return front != null
                && front.IsAtQueueDestination
                && front.RequestedRecipe == dishRecipe;
        }

        public void ServeFrontCustomer(KitchenItemInstance dish)
        {
            if (_queue.Count == 0 || dish == null || dish.Recipe == null)
            {
                return;
            }

            CustomerAgent front = _queue[0];
            float patienceRatio = front != null ? front.PatienceRatio : 1f;
            _queue.RemoveAt(0);

            // Freshness affects a small tip/quality bonus while keeping base sell price readable.
	        int earned = dish.Recipe.SellPrice;

            Money += earned;
            ServedCount++;

            if (ratingManager != null)
            {
                // Food grade matters most, but a customer who waited too long is still less happy.
                float foodGrade = Mathf.Clamp01(dish.Freshness / 100f);
                float serviceGrade = Mathf.Clamp01(patienceRatio);
                float reviewScore = Mathf.Lerp(1f, 5f, foodGrade * 0.65f + serviceGrade * 0.35f);
                ratingManager.RecordServedCustomer(reviewScore);
            }

            TryReserveAnySeat(out DiningTable table, out Transform seat);
            front.AcceptDishAndSeat(table, seat);
            ShiftQueueForward();
            OnStatsChanged?.Invoke();
        }

        public void NotifyCustomerTimedOut(CustomerAgent agent)
        {
            if (_queue.Remove(agent))
            {
                LostCount++;
                ratingManager?.RecordWalkout();
                ShiftQueueForward();
                OnStatsChanged?.Invoke();
            }
        }

        private void SpawnCustomer()
        {
            int slotIndex = _queue.Count;
            RecipeDefinition[] availableRecipes = menuProgression != null
                ? menuProgression.GetUnlockedRecipes()
                : menuRecipes;

            if (availableRecipes == null || availableRecipes.Length == 0)
            {
                return;
            }

            RecipeDefinition recipe = availableRecipes[UnityEngine.Random.Range(0, availableRecipes.Length)];

            GameObject go = new GameObject($"Customer_{ServedCount + LostCount + _queue.Count + 1}");
            go.transform.position = spawnPoint != null ? spawnPoint.position : Vector3.zero;

	        GameObject visualPrefab = PickRandomNpcPrefab();
	        if (visualPrefab != null)
	        {
		        GameObject body = Instantiate(visualPrefab, go.transform);
		        body.name = "Body";
		        body.transform.localPosition = Vector3.zero;
		        body.transform.localRotation = Quaternion.identity;

		        // Matikan collider pada model NPC agar tidak saling tabrak dengan player/NPC lain
		        Collider[] cols = body.GetComponentsInChildren<Collider>(true);
		        for (int i = 0; i < cols.Length; i++)
		        {
			        cols[i].enabled = false;
		        }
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
            CreateCustomerOverheadUI(go.transform, out Transform canvasTransform, out Text label, out Image badge, out Image patienceBar);

            CustomerAgent agent = go.AddComponent<CustomerAgent>();
            agent.Initialize(this, recipe, queueSlots[slotIndex], exitPoint, canvasTransform, label, badge, patienceBar, _patienceMultiplier);

            _queue.Add(agent);
            OnStatsChanged?.Invoke();
        }
        
	    private GameObject PickRandomNpcPrefab()
	    {
		    if (npcVisualPrefabs == null || npcVisualPrefabs.Length == 0)
		    {
			    return null;
		    }

		    int start = UnityEngine.Random.Range(0, npcVisualPrefabs.Length);
		    for (int i = 0; i < npcVisualPrefabs.Length; i++)
		    {
			    GameObject candidate = npcVisualPrefabs[(start + i) % npcVisualPrefabs.Length];
			    if (candidate != null)
			    {
				    return candidate;
			    }
		    }

		    return null;
	    }

        private void CreateCustomerOverheadUI(
            Transform parent,
            out Transform canvasTransform,
            out Text label,
            out Image badge,
            out Image patienceBar)
        {
            GameObject canvasGo = new GameObject("OrderBubbleCanvas", typeof(Canvas));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.012f;

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rootRect = canvasGo.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(180f, 70f);

            GameObject bgGo = new GameObject("BubbleBg", typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.16f, 0.90f);

            GameObject badgeGo = new GameObject("DishColor", typeof(Image));
            badgeGo.transform.SetParent(bgGo.transform, false);
            RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.05f, 0.35f);
            badgeRect.anchorMax = new Vector2(0.22f, 0.85f);
            badgeRect.offsetMin = Vector2.zero;
            badgeRect.offsetMax = Vector2.zero;
            badge = badgeGo.GetComponent<Image>();

            GameObject txtGo = new GameObject("OrderText", typeof(Text));
            txtGo.transform.SetParent(bgGo.transform, false);
            RectTransform txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.anchorMin = new Vector2(0.26f, 0.30f);
            txtRect.anchorMax = new Vector2(0.96f, 0.92f);
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;
            label = txtGo.GetComponent<Text>();
            label.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = Color.white;

            GameObject barBg = new GameObject("PatienceBg", typeof(Image));
            barBg.transform.SetParent(bgGo.transform, false);
            RectTransform barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.05f, 0.10f);
            barBgRect.anchorMax = new Vector2(0.95f, 0.24f);
            barBgRect.offsetMin = Vector2.zero;
            barBgRect.offsetMax = Vector2.zero;
            barBg.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.28f, 1f);

            GameObject barFill = new GameObject("PatienceFill", typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform barFillRect = barFill.GetComponent<RectTransform>();
            barFillRect.anchorMin = Vector2.zero;
            barFillRect.anchorMax = Vector2.one;
            barFillRect.offsetMin = Vector2.zero;
            barFillRect.offsetMax = Vector2.zero;
            patienceBar = barFill.GetComponent<Image>();
            patienceBar.type = Image.Type.Filled;
            patienceBar.fillMethod = Image.FillMethod.Horizontal;
            patienceBar.sprite = CreateSolidWhiteSprite();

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
                _queue[i].AssignQueueSpot(queueSlots[i]);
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
