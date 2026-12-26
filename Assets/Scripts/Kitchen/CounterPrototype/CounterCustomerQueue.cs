using UnityEngine;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Lightweight queue manager for the counter prototype:
    /// maintains 1-2 regular voxel customers at the left-center window (3 slots max)
    /// and occasional Ojol orders at the right green-accent window (1 slot).
    /// </summary>
    public class CounterCustomerQueue : MonoBehaviour
    {
        public CounterCustomerEntry[] regularSlots = new CounterCustomerEntry[3];
        public CounterCustomerEntry ojolSlot;
        public Transform[] regularVisualParents = new Transform[3];
        public Transform ojolVisualParent;
        public Material[] regularSkinMaterials;
        public Material ojolSkinMaterial;

        [Header("Spawn Timing")]
        public float regularSpawnInterval = 4.5f;
        public float ojolSpawnInterval = 11f;
        public int minRegularCustomers = 1;
        public int maxRegularCustomers = 2;

        private RecipeDefinition[] _recipes;
        private Camera _cam;
        private float _regTimer = 1.0f;
        private float _ojolTimer = 5.0f;
        private int _lastSkinIdx = -1;
        private System.Action<CounterCustomerEntry> _onCustomerTimedOut;

        public void Initialize(RecipeDefinition[] recipes, Camera cam, System.Action<CounterCustomerEntry> onTimedOut)
        {
            _recipes = recipes;
            _cam = cam;
            _onCustomerTimedOut = onTimedOut;
            ResetQueue();
        }

        public void ResetQueue()
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                ClearEntry(regularSlots[i]);
            }
            ClearEntry(ojolSlot);

            // Spawn 2 initial customers immediately so the counter feels alive from frame 1
            TrySpawnRegular(0);
            TrySpawnRegular(1);
            _regTimer = regularSpawnInterval;
            _ojolTimer = 4.5f;
        }

        private void Update()
        {
            if (_recipes == null || _recipes.Length == 0) return;
            float dt = Time.deltaTime;

            int activeRegular = 0;
            for (int i = 0; i < regularSlots.Length; i++)
            {
                CounterCustomerEntry e = regularSlots[i];
                if (e == null) continue;
                TickEntry(e, dt);
                if (e.isActive && !e.isLeavingHappy) activeRegular++;
            }

            if (ojolSlot != null)
            {
                TickEntry(ojolSlot, dt);
            }

            // Regular spawn
            if (activeRegular < maxRegularCustomers)
            {
                _regTimer -= dt;
                if (activeRegular < minRegularCustomers && _regTimer > 1.2f)
                {
                    _regTimer = 1.2f;
                }
                if (_regTimer <= 0f)
                {
                    int freeSlot = FindFreeRegularSlot();
                    if (freeSlot >= 0) TrySpawnRegular(freeSlot);
                    _regTimer = regularSpawnInterval;
                }
            }

            // Occasional Ojol spawn
            if (ojolSlot != null && !ojolSlot.isActive)
            {
                _ojolTimer -= dt;
                if (_ojolTimer <= 0f)
                {
                    TrySpawnOjol();
                    _ojolTimer = ojolSpawnInterval;
                }
            }
        }

        private void TickEntry(CounterCustomerEntry e, float dt)
        {
            if (!e.isActive) return;

            if (e.isLeavingHappy)
            {
                e.leaveTimer -= dt;
                if (e.visualRoot != null)
                {
                    float hop = Mathf.Abs(Mathf.Sin(e.leaveTimer * 12f)) * 0.14f;
                    Vector3 lp = e.visualRoot.localPosition;
                    lp.y = e.baseLocalY + hop;
                    e.visualRoot.localPosition = lp;
                }
                if (e.leaveTimer <= 0f)
                {
                    ClearEntry(e);
                }
                return;
            }

            // Subtle idle bob
            if (e.visualRoot != null)
            {
                Vector3 lp = e.visualRoot.localPosition;
                lp.y = e.baseLocalY + Mathf.Sin(Time.time * 2.6f + e.windowSlotIndex * 1.3f) * 0.025f;
                e.visualRoot.localPosition = lp;
            }

            e.patienceRemaining -= dt;
            float ratio = e.maxPatience > 0.1f ? Mathf.Clamp01(e.patienceRemaining / e.maxPatience) : 0f;
            if (e.patienceFill != null)
            {
                e.patienceFill.fillAmount = ratio;
                e.patienceFill.color = ratio > 0.50f
                    ? new Color32(79, 138, 91, 255)
                    : (ratio > 0.25f ? new Color32(227, 155, 59, 255) : new Color32(201, 74, 56, 255));
            }

            if (e.patienceRemaining <= 0f)
            {
                _onCustomerTimedOut?.Invoke(e);
                ClearEntry(e);
            }
        }

        public void CompleteCustomerHappy(CounterCustomerEntry e)
        {
            if (e == null || !e.isActive) return;
            e.isLeavingHappy = true;
            e.leaveTimer = 0.65f;
            if (e.orderText != null)
            {
                e.orderText.text = e.isOjol ? "<b>Sip, OTW!</b>" : "<b>Enak! Makasih!</b>";
            }
            if (e.bubbleBg != null)
            {
                e.bubbleBg.color = new Color32(198, 240, 192, 255);
            }
        }

        public void HighlightMatching(RecipeDefinition dish)
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                CounterCustomerEntry e = regularSlots[i];
                if (e != null && e.isActive && !e.isLeavingHappy)
                {
                    e.SetHighlight(dish != null && e.orderedRecipe == dish);
                }
            }
            if (ojolSlot != null && ojolSlot.isActive && !ojolSlot.isLeavingHappy)
            {
                ojolSlot.SetHighlight(dish != null && ojolSlot.orderedRecipe == dish);
            }
        }

        private int FindFreeRegularSlot()
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                if (regularSlots[i] != null && !regularSlots[i].isActive) return i;
            }
            return -1;
        }

        private void TrySpawnRegular(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= regularSlots.Length || _recipes == null || _recipes.Length == 0) return;
            CounterCustomerEntry e = regularSlots[slotIdx];
            if (e == null) return;

            RecipeDefinition recipe = _recipes[Random.Range(0, _recipes.Length)];
            e.isActive = true;
            e.isLeavingHappy = false;
            e.isOjol = false;
            e.orderedRecipe = recipe;
            e.maxPatience = 65f;
            e.patienceRemaining = e.maxPatience;
            e.cachedCam = _cam;

            ApplyRandomSkin(e.visualRoot);
            ShowEntry(e, recipe, false);
        }

        private void TrySpawnOjol()
        {
            if (ojolSlot == null || _recipes == null || _recipes.Length == 0) return;
            RecipeDefinition recipe = _recipes[Random.Range(0, _recipes.Length)];
            ojolSlot.isActive = true;
            ojolSlot.isLeavingHappy = false;
            ojolSlot.isOjol = true;
            ojolSlot.orderedRecipe = recipe;
            ojolSlot.maxPatience = 75f;
            ojolSlot.patienceRemaining = ojolSlot.maxPatience;
            ojolSlot.cachedCam = _cam;

            if (ojolSkinMaterial != null && ojolSlot.visualRoot != null)
            {
                foreach (Renderer r in ojolSlot.visualRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null) r.sharedMaterial = ojolSkinMaterial;
                }
            }
            ShowEntry(ojolSlot, recipe, true);
        }

        private void ShowEntry(CounterCustomerEntry e, RecipeDefinition recipe, bool isOjol)
        {
            e.gameObject.SetActive(true);
            if (e.visualRoot != null)
            {
                e.visualRoot.gameObject.SetActive(true);
                Vector3 lp = e.visualRoot.localPosition;
                lp.y = e.baseLocalY;
                e.visualRoot.localPosition = lp;
            }
            if (e.bubbleRoot != null) e.bubbleRoot.SetActive(true);
            if (e.orderText != null)
            {
                string prefix = isOjol ? "<color=#2D6A3E><b>[OJOL]</b></color> " : string.Empty;
                e.orderText.text = $"{prefix}<b>{recipe.DisplayName}</b>\n<size=14>({recipe.IngredientSummary})</size>";
            }
            if (e.patienceFill != null)
            {
                e.patienceFill.fillAmount = 1f;
                e.patienceFill.color = new Color32(79, 138, 91, 255);
            }
            e.SetHighlight(false);
        }

        private void ClearEntry(CounterCustomerEntry e)
        {
            if (e == null) return;
            e.isActive = false;
            e.isLeavingHappy = false;
            e.orderedRecipe = null;
            if (e.visualRoot != null) e.visualRoot.gameObject.SetActive(false);
            if (e.bubbleRoot != null) e.bubbleRoot.SetActive(false);
            e.gameObject.SetActive(false);
        }

        private void ApplyRandomSkin(Transform visualRoot)
        {
            if (visualRoot == null || regularSkinMaterials == null || regularSkinMaterials.Length == 0) return;
            int idx = Random.Range(0, regularSkinMaterials.Length);
            if (regularSkinMaterials.Length > 1 && idx == _lastSkinIdx)
            {
                idx = (idx + 1) % regularSkinMaterials.Length;
            }
            _lastSkinIdx = idx;

            Material mat = regularSkinMaterials[idx];
            if (mat == null) return;
            foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) r.sharedMaterial = mat;
            }
        }
    }
}
