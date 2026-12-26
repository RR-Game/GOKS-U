using System;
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
        public float regularSpawnInterval = 4.2f;
        public float ojolSpawnInterval = 10.5f;
        public int minRegularCustomers = 1;
        public int maxRegularCustomers = 2;

        private RecipeDefinition[] _recipes;
        private Camera _cam;
        private float _regTimer = 1.0f;
        private float _ojolTimer = 4.5f;
        private int _lastSkinIdx = -1;
        private Action<CounterCustomerEntry> _onCustomerTimedOut;
        private Action<CounterCustomerEntry> _onCustomerArrived;

        public void Initialize(
            RecipeDefinition[] recipes,
            Camera cam,
            Action<CounterCustomerEntry> onTimedOut,
            Action<CounterCustomerEntry> onArrived = null)
        {
            _recipes = recipes;
            _cam = cam;
            _onCustomerTimedOut = onTimedOut;
            _onCustomerArrived = onArrived;
            ResetQueue();
        }

        public void ResetQueue()
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                ClearEntry(regularSlots[i]);
            }
            ClearEntry(ojolSlot);

            TrySpawnRegular(0, false);
            TrySpawnRegular(1, false);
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
                    if (freeSlot >= 0) TrySpawnRegular(freeSlot, true);
                    _regTimer = regularSpawnInterval;
                }
            }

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
                    float hop = Mathf.Abs(Mathf.Sin(e.leaveTimer * 13f)) * 0.16f;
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

            // Subtle idle bob (skipped during slide-in so animations never fight)
            if (e.visualRoot != null && e.leaveTimer <= 0f)
            {
                Vector3 lp = e.visualRoot.localPosition;
                if (lp.y >= e.baseLocalY - 0.05f)
                {
                    lp.y = e.baseLocalY + Mathf.Sin(Time.time * 2.5f + e.windowSlotIndex * 1.3f) * 0.018f;
                    e.visualRoot.localPosition = lp;
                }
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
            e.ShowHappyMessage(e.isOjol ? "Sip, OTW!" : "Enak!");
        }

        /// <summary>
        /// Returns the active waiting customer/Ojol ordering the given recipe with the lowest patience remaining.
        /// </summary>
        public CounterCustomerEntry FindBestMatchingCustomer(RecipeDefinition dish)
        {
            if (dish == null) return null;
            CounterCustomerEntry best = null;
            float lowestPatience = float.MaxValue;

            for (int i = 0; i < regularSlots.Length; i++)
            {
                CounterCustomerEntry e = regularSlots[i];
                if (e != null && e.isActive && !e.isLeavingHappy && e.orderedRecipe == dish)
                {
                    if (e.patienceRemaining < lowestPatience)
                    {
                        lowestPatience = e.patienceRemaining;
                        best = e;
                    }
                }
            }

            if (ojolSlot != null && ojolSlot.isActive && !ojolSlot.isLeavingHappy && ojolSlot.orderedRecipe == dish)
            {
                if (ojolSlot.patienceRemaining < lowestPatience)
                {
                    best = ojolSlot;
                }
            }

            return best;
        }

        public void UpdateMatchHighlights(RecipeDefinition wokDish, CounterPrepRack rack)
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                ApplyMatchHighlight(regularSlots[i], wokDish, rack);
            }
            ApplyMatchHighlight(ojolSlot, wokDish, rack);
        }

        private static void ApplyMatchHighlight(CounterCustomerEntry e, RecipeDefinition wokDish, CounterPrepRack rack)
        {
            if (e == null || !e.isActive || e.isLeavingHappy || e.orderedRecipe == null) return;
            bool match = (wokDish != null && e.orderedRecipe == wokDish)
                         || (rack != null && rack.FindSlotForRecipe(e.orderedRecipe) >= 0);
            e.SetHighlight(match);
        }

        private int FindFreeRegularSlot()
        {
            for (int i = 0; i < regularSlots.Length; i++)
            {
                if (regularSlots[i] != null && !regularSlots[i].isActive) return i;
            }
            return -1;
        }

        private void TrySpawnRegular(int slotIdx, bool playBell)
        {
            if (slotIdx < 0 || slotIdx >= regularSlots.Length || _recipes == null || _recipes.Length == 0) return;
            CounterCustomerEntry e = regularSlots[slotIdx];
            if (e == null) return;

            RecipeDefinition recipe = _recipes[UnityEngine.Random.Range(0, _recipes.Length)];
            e.isActive = true;
            e.isLeavingHappy = false;
            e.isOjol = false;
            e.maxPatience = 65f;
            e.patienceRemaining = e.maxPatience;
            e.cachedCam = _cam;

            ApplyRandomSkin(e.visualRoot);
            ShowEntry(e, recipe, false);
            if (playBell) _onCustomerArrived?.Invoke(e);
        }

        private void TrySpawnOjol()
        {
            if (ojolSlot == null || _recipes == null || _recipes.Length == 0) return;
            RecipeDefinition recipe = _recipes[UnityEngine.Random.Range(0, _recipes.Length)];
            ojolSlot.isActive = true;
            ojolSlot.isLeavingHappy = false;
            ojolSlot.isOjol = true;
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
            _onCustomerArrived?.Invoke(ojolSlot);
        }

        private void ShowEntry(CounterCustomerEntry e, RecipeDefinition recipe, bool isOjol)
        {
            e.gameObject.SetActive(true);
            if (e.visualRoot != null) e.visualRoot.gameObject.SetActive(true);
            if (e.bubbleRoot != null) e.bubbleRoot.SetActive(true);

            e.PopulateOrder(recipe, isOjol);
            if (e.patienceFill != null)
            {
                e.patienceFill.fillAmount = 1f;
                e.patienceFill.color = new Color32(79, 138, 91, 255);
            }
            e.BeginSlideIn();
        }

        private void ClearEntry(CounterCustomerEntry e)
        {
            if (e == null) return;
            e.isActive = false;
            e.isLeavingHappy = false;
            e.orderedRecipe = null;
            e.ResetTransformsImmediate();
            if (e.visualRoot != null) e.visualRoot.gameObject.SetActive(false);
            if (e.bubbleRoot != null) e.bubbleRoot.SetActive(false);
            e.gameObject.SetActive(false);
        }

        private void ApplyRandomSkin(Transform visualRoot)
        {
            if (visualRoot == null || regularSkinMaterials == null || regularSkinMaterials.Length == 0) return;
            int idx = UnityEngine.Random.Range(0, regularSkinMaterials.Length);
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
