using System;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Simple inventory/stock for ingredients. Chiller and pantry are different containers
    /// with their own capacity rules; this manager tracks quantities per ingredient id.
    /// </summary>
    public class KitchenStockManager : MonoBehaviour
    {
        [Serializable]
        public class StockEntry
        {
            public IngredientDefinition ingredient;
            [Min(0)] public int quantity;
        }

	    [Serializable]
	    public class ContainerState
	    {
		    public string containerId = "chiller";
		    public string displayName = "Chiller";
		    [Min(1)] public int level = 1;
		    [Min(1)] public int capacitySlots = 6;
		    public int[] levelCapacities = { 12, 24, 40 };
		    public int[] upgradeCosts = { 75000, 180000 };
		    [Tooltip("Khusus Chiller: semakin kecil angkanya, bahan makin lambat basi.")]
		    public float[] levelFreshnessMultipliers = { 1f, 0.65f, 0.35f };
		    public IngredientDefinition[] allowedIngredients;

		    public int MaxLevel => levelCapacities != null && levelCapacities.Length > 0 ? levelCapacities.Length : 1;
		    public bool IsMaxLevel => level >= MaxLevel;

		    public int NextUpgradeCost
		    {
			    get
			    {
				    int idx = level - 1;
				    if (IsMaxLevel || upgradeCosts == null || idx < 0 || idx >= upgradeCosts.Length)
					    return 0;
				    return upgradeCosts[idx];
			    }
		    }

		    public float CurrentFreshnessMultiplier
		    {
			    get
			    {
				    if (levelFreshnessMultipliers == null || levelFreshnessMultipliers.Length == 0)
					    return 1f;
				    int idx = Mathf.Clamp(level - 1, 0, levelFreshnessMultipliers.Length - 1);
				    return Mathf.Clamp(levelFreshnessMultipliers[idx], 0.1f, 1f);
			    }
		    }
	    }
        [Header("Containers")]
        [SerializeField] private ContainerState[] containers;

        [Header("Initial Stock (seed)")]
        [SerializeField] private StockEntry[] initialChillerStock;
        [SerializeField] private StockEntry[] initialPantryStock;

#if UNITY_EDITOR
        public void SetInitialSeed(string containerId, StockEntry[] entries)
        {
            if (containerId == "chiller") initialChillerStock = entries;
            else if (containerId == "pantry") initialPantryStock = entries;
        }
#endif

        private readonly Dictionary<string, int> _chillerStock = new Dictionary<string, int>();
	    private readonly Dictionary<string, int> _pantryStock = new Dictionary<string, int>();
	    private readonly Dictionary<string, Queue<IngredientStar>> _chillerStars =
		    new Dictionary<string, Queue<IngredientStar>>();
	    private readonly Dictionary<string, Queue<IngredientStar>> _pantryStars =
		    new Dictionary<string, Queue<IngredientStar>>();

        public event Action OnStockChanged;

        private void Awake()
        {
            EnsureDefaultContainers();
            SeedFrom(initialChillerStock, _chillerStock);
            SeedFrom(initialPantryStock, _pantryStock);
            NormalizeAndMigrateContainers();
        }

	    private void EnsureDefaultContainers()
	    {
		    if (containers != null && containers.Length > 0)
		    {
			    return;
		    }

		    containers = new[]
		    {
			    new ContainerState
			    {
			    containerId = "chiller",
			    displayName = "Chiller",
			    capacitySlots = 40,
			    levelCapacities = new[] { 40, 65, 100 }
			    },
			    new ContainerState
			    {
			    containerId = "pantry",
			    displayName = "Pantry",
			    capacitySlots = 50,
			    levelCapacities = new[] { 50, 80, 120 }
			    }
		    };
	    }

        private static void SeedFrom(StockEntry[] entries, Dictionary<string, int> dict)
        {
            dict.Clear();
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                StockEntry e = entries[i];
                if (e?.ingredient == null) continue;
                string key = e.ingredient.IngredientId;
                if (dict.ContainsKey(key)) dict[key] += Mathf.Max(0, e.quantity);
                else dict[key] = Mathf.Max(0, e.quantity);
            }
        }

        public ContainerState GetContainer(string containerId)
        {
            if (containers == null) return null;
            for (int i = 0; i < containers.Length; i++)
                if (containers[i] != null && containers[i].containerId == containerId)
                    return containers[i];
            return null;
        }

        public int GetStock(string containerId, IngredientDefinition ingredient)
        {
            if (ingredient == null) return 0;
            var dict = GetDict(containerId);
            if (dict == null) return 0;
            dict.TryGetValue(ingredient.IngredientId, out int qty);
            return qty;
        }

        public int GetUsedSlots(string containerId)
        {
            var dict = GetDict(containerId);
            if (dict == null) return 0;
            int sum = 0;
            foreach (var kv in dict) sum += Mathf.Max(0, kv.Value);
            return sum;
        }

        public int GetCapacity(string containerId)
        {
            var c = GetContainer(containerId);
            return c != null ? Mathf.Max(1, c.capacitySlots) : 0;
        }

        public bool CanStore(string containerId, IngredientDefinition ingredient, int amount = 1)
        {
            if (ingredient == null || amount <= 0) return false;
            if (!string.Equals(ingredient.PreferredContainerId, containerId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var c = GetContainer(containerId);
            if (c == null) return false;
            // Check allowed
            bool allowed = c.allowedIngredients == null || c.allowedIngredients.Length == 0;
            if (!allowed)
            {
                for (int i = 0; i < c.allowedIngredients.Length; i++)
                {
                    if (c.allowedIngredients[i] == ingredient) { allowed = true; break; }
                }
            }
            if (!allowed) return false;
            int used = GetUsedSlots(containerId);
            return used + amount <= c.capacitySlots;
        }

        public bool TryTake(string containerId, IngredientDefinition ingredient, int amount = 1)
        {
            if (ingredient == null || amount <= 0) return false;
            var dict = GetDict(containerId);
            if (dict == null) return false;
            dict.TryGetValue(ingredient.IngredientId, out int qty);
            if (qty < amount) return false;
            qty -= amount;
            if (qty <= 0) dict.Remove(ingredient.IngredientId);
            else dict[ingredient.IngredientId] = qty;
            OnStockChanged?.Invoke();
            return true;
        }

        public bool TryRemoveAll(string containerId, IngredientDefinition ingredient)
        {
            if (ingredient == null || string.IsNullOrEmpty(ingredient.IngredientId)) return false;
            var dict = GetDict(containerId);
            if (dict == null) return false;

            string id = ingredient.IngredientId;
            bool removedStock = dict.Remove(id);

            var starMap = GetStarDict(containerId);
            bool removedStars = starMap != null && starMap.Remove(id);

            if (!removedStock && !removedStars)
            {
                return false;
            }

            if (GameSessionManager.Instance != null)
            {
                var sessionList = string.Equals(containerId, "chiller", StringComparison.OrdinalIgnoreCase)
                    ? GameSessionManager.Instance.CurrentData.chillerStock
                    : string.Equals(containerId, "pantry", StringComparison.OrdinalIgnoreCase)
                        ? GameSessionManager.Instance.CurrentData.pantryStock
                        : null;
                if (sessionList != null)
                {
                    for (int i = sessionList.Count - 1; i >= 0; i--)
                    {
                        if (sessionList[i] != null && string.Equals(sessionList[i].ingredientId, id, StringComparison.OrdinalIgnoreCase))
                        {
                            sessionList.RemoveAt(i);
                        }
                    }
                }
            }

            OnStockChanged?.Invoke();
            return true;
        }

        public bool TryAdd(string containerId, IngredientDefinition ingredient, int amount = 1)
        {
            if (!CanStore(containerId, ingredient, amount)) return false;
            var dict = GetDict(containerId);
            if (dict == null) return false;
            dict.TryGetValue(ingredient.IngredientId, out int qty);
            dict[ingredient.IngredientId] = qty + amount;
            OnStockChanged?.Invoke();
            return true;
        }
	    public IReadOnlyDictionary<string, int> GetRawStockMap(string containerId)
	    {
		    return GetDict(containerId);
	    }

        private Dictionary<string, int> GetDict(string containerId)
        {
            if (containerId == "chiller") return _chillerStock;
            if (containerId == "pantry") return _pantryStock;
            return null;
        }
	    public int GetLevel(string containerId)
	    {
		    var c = GetContainer(containerId);
		    return c != null ? c.level : 1;
	    }

	    public float GetFreshnessMultiplier(string containerId)
	    {
		    var c = GetContainer(containerId);
		    return c != null ? c.CurrentFreshnessMultiplier : 1f;
	    }

	    public bool TryUpgradeContainer(string containerId, CustomerQueueManager queueManager)
	    {
		    var c = GetContainer(containerId);
		    if (c == null || c.IsMaxLevel) return false;

		    int cost = c.NextUpgradeCost;
		    if (queueManager != null && !queueManager.TrySpendMoney(cost))
			    return false;

		    c.level++;
		    c.capacitySlots = c.levelCapacities[Mathf.Clamp(c.level - 1, 0, c.levelCapacities.Length - 1)];
		    OnStockChanged?.Invoke();
		    return true;
	    }
	    /// <summary>Memulihkan stok & level container dari GameSessionManager / Save file.</summary>
	    public void ApplySnapshot(
		    Dictionary<string, int> chiller,
		    Dictionary<string, int> pantry,
		    int chillerLvl,
		    int pantryLvl)
	    {
		    EnsureDefaultContainers();

		    ApplyContainerLevel("chiller", chillerLvl);
		    ApplyContainerLevel("pantry", pantryLvl);

		    _chillerStock.Clear();
		    if (chiller != null)
		    {
			    foreach (var kv in chiller)
				    if (kv.Value > 0) _chillerStock[kv.Key] = kv.Value;
		    }

		    _pantryStock.Clear();
		    if (pantry != null)
		    {
			    foreach (var kv in pantry)
				    if (kv.Value > 0) _pantryStock[kv.Key] = kv.Value;
				    
		    }

		    NormalizeAndMigrateContainers();
		    OnStockChanged?.Invoke();
	    }

	    private void NormalizeAndMigrateContainers()
	    {
		    Dictionary<string, IngredientDefinition> catalog = BuildIngredientLookup();
		    MigrateMisplaced("chiller", _chillerStock, _chillerStars, "pantry", _pantryStock, _pantryStars, catalog);
		    MigrateMisplaced("pantry", _pantryStock, _pantryStars, "chiller", _chillerStock, _chillerStars, catalog);
	    }

	    private Dictionary<string, IngredientDefinition> BuildIngredientLookup()
	    {
		    var map = new Dictionary<string, IngredientDefinition>();

		    void Register(IngredientDefinition def)
		    {
			    if (def != null && !string.IsNullOrEmpty(def.IngredientId))
			    {
				    map[def.IngredientId] = def;
			    }
		    }

		    if (initialChillerStock != null)
		    {
			    for (int i = 0; i < initialChillerStock.Length; i++) Register(initialChillerStock[i]?.ingredient);
		    }
		    if (initialPantryStock != null)
		    {
			    for (int i = 0; i < initialPantryStock.Length; i++) Register(initialPantryStock[i]?.ingredient);
		    }
		    if (containers != null)
		    {
			    for (int i = 0; i < containers.Length; i++)
			    {
				    var allowed = containers[i]?.allowedIngredients;
				    if (allowed == null) continue;
				    for (int j = 0; j < allowed.Length; j++) Register(allowed[j]);
			    }
		    }

		    IngredientDefinition[] loaded = Resources.FindObjectsOfTypeAll<IngredientDefinition>();
		    for (int i = 0; i < loaded.Length; i++) Register(loaded[i]);

		    return map;
	    }

	    private static void MigrateMisplaced(
		    string fromId,
		    Dictionary<string, int> fromDict,
		    Dictionary<string, Queue<IngredientStar>> fromStars,
		    string toId,
		    Dictionary<string, int> toDict,
		    Dictionary<string, Queue<IngredientStar>> toStars,
		    Dictionary<string, IngredientDefinition> catalog)
	    {
		    var toMove = new List<string>();
		    foreach (var kv in fromDict)
		    {
			    if (kv.Value <= 0) continue;
			    if (catalog.TryGetValue(kv.Key, out IngredientDefinition def) &&
				    !string.Equals(def.PreferredContainerId, fromId, StringComparison.OrdinalIgnoreCase) &&
				    string.Equals(def.PreferredContainerId, toId, StringComparison.OrdinalIgnoreCase))
			    {
				    toMove.Add(kv.Key);
			    }
		    }

		    for (int i = 0; i < toMove.Count; i++)
		    {
			    string id = toMove[i];
			    int qty = fromDict[id];
			    fromDict.Remove(id);

			    toDict.TryGetValue(id, out int existingQty);
			    toDict[id] = existingQty + qty;

			    if (fromStars.TryGetValue(id, out var srcQ) && srcQ != null)
			    {
				    if (!toStars.TryGetValue(id, out var dstQ) || dstQ == null)
				    {
					    dstQ = new Queue<IngredientStar>();
					    toStars[id] = dstQ;
				    }
				    while (srcQ.Count > 0) dstQ.Enqueue(srcQ.Dequeue());
				    fromStars.Remove(id);
			    }

			    Debug.Log($"[KitchenStockManager] Migrasi '{id}' ({qty}) dari {fromId} -> {toId}.");
		    }
	    }
	    private void ApplyContainerLevel(string containerId, int targetLevel)
	    {
		    var c = GetContainer(containerId);
		    if (c == null) return;
		    c.level = Mathf.Clamp(targetLevel, 1, c.MaxLevel);
		    if (c.levelCapacities != null && c.levelCapacities.Length > 0)
		    {
			    int levelCap = c.levelCapacities[Mathf.Clamp(c.level - 1, 0, c.levelCapacities.Length - 1)];
			    c.capacitySlots = Mathf.Max(c.capacitySlots, levelCap);
		    }
	    }
	    private Dictionary<string, Queue<IngredientStar>> GetStarDict(string containerId)
	    {
		    if (containerId == "chiller") return _chillerStars;
		    if (containerId == "pantry") return _pantryStars;
		    return null;
	    }

	    public void RecordStar(string containerId, string ingredientId, IngredientStar star)
	    {
		    var map = GetStarDict(containerId);
		    if (map == null || string.IsNullOrEmpty(ingredientId)) return;
		    if (!map.TryGetValue(ingredientId, out var q))
		    {
			    q = new Queue<IngredientStar>();
			    map[ingredientId] = q;
		    }
		    q.Enqueue(star);
	    }

	    public IngredientStar PopStar(string containerId, string ingredientId)
	    {
		    var map = GetStarDict(containerId);
		    if (map != null && !string.IsNullOrEmpty(ingredientId) &&
			    map.TryGetValue(ingredientId, out var q) && q.Count > 0)
		    {
			    return q.Dequeue();
		    }
		    return IngredientStar.Biasa;
	    }

	    /// <summary>Menghitung jumlah item per grade (1-3) di container tanpa mengubah isi queue.</summary>
	    public void GetStarCounts(
		    string containerId,
		    string ingredientId,
		    int totalQty,
		    out int grade1Count,
		    out int grade2Count,
		    out int grade3Count)
	    {
		    grade1Count = 0;
		    grade2Count = 0;
		    grade3Count = 0;
		    if (totalQty <= 0) return;

		    var map = GetStarDict(containerId);
		    int tracked = 0;
		    if (map != null && !string.IsNullOrEmpty(ingredientId) && map.TryGetValue(ingredientId, out var q))
		    {
			    foreach (IngredientStar star in q)
			    {
				    if (tracked >= totalQty) break;
				    switch (star)
				    {
					    case IngredientStar.Premium: grade3Count++; break;
					    case IngredientStar.Segar: grade2Count++; break;
					    default: grade1Count++; break;
				    }
				    tracked++;
			    }
		    }

		    if (tracked < totalQty)
		    {
			    grade1Count += totalQty - tracked;
		    }
	    }
    }
}
