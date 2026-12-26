using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Streamlined 1-Wok First-Person Counter Tap-to-Cook controller with 1-Tap Auto-Serve,
    /// full BGM/SFX integration, flying icon arcs, floating "+Rp ..." popups, and station punch-scale feel.
    /// </summary>
    public class CounterPrototypeManager : MonoBehaviour
    {
        [Header("Core References")]
        public Camera mainCamera;
        public CounterPrototypeHUD hud;
        public CounterPrototypeAudio audioController;
        public CounterCustomerQueue customerQueue;
        public CounterPrepRack prepRack;
        public CounterWokSlot[] woks = new CounterWokSlot[1];

        [Header("Station Visual Pivots (Punch-Scale)")]
        public Transform riceCookerVisualPivot;
        public Transform trashBinVisualPivot;

        [Header("Rice Cooker")]
        public int maxRicePortions = 5;
        public float riceCookDuration = 2.0f;
        public Canvas riceWorldCanvas;
        public Text riceStatusText;
        public Image riceStatusBg;
        public GameObject riceProgressRoot;
        public Image riceProgressFill;

        [Header("Data Assets")]
        public IngredientDefinition berasIngredient;
        public IngredientDefinition nasiIngredient;
        public IngredientDefinition[] leftCarboIngredients;
        public IngredientDefinition[] rightLaukIngredients;
        public RecipeDefinition[] allRecipes;

        [Header("Starting Stock")]
        public int defaultIngredientStock = 20;

        private readonly Dictionary<string, int> _stocks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _ricePortions = 5;
        private bool _isCookingRice;
        private float _riceCookTimer;
        private int _money;
        private float _gameMinutes = 10f * 60f + 30f;
        private CounterWokState _prevWokState = CounterWokState.Empty;

        private Vector3 _baseRiceScale = Vector3.one;
        private Vector3 _baseTrashScale = Vector3.one;
        private float _ricePunchTimer;
        private float _trashPunchTimer;

        private CounterWokSlot MainWok => (woks != null && woks.Length > 0) ? woks[0] : null;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (mainCamera == null) mainCamera = Camera.main;
            if (riceCookerVisualPivot != null) _baseRiceScale = riceCookerVisualPivot.localScale;
            if (trashBinVisualPivot != null) _baseTrashScale = trashBinVisualPivot.localScale;
        }

        private void Start()
        {
            if (hud != null)
            {
                hud.Build(leftCarboIngredients, rightLaukIngredients, HandleIngredientButtonTapped, () =>
                {
                    audioController?.PlayClick();
                    ResetSession();
                });
            }

            if (MainWok != null)
            {
                MainWok.Initialize(mainCamera, HandleCookButtonOnWok);
                MainWok.SetSelected(true);
            }

            if (prepRack != null)
            {
                prepRack.Initialize(mainCamera, HandlePrepRackSlotTapped);
            }

            if (customerQueue != null)
            {
                customerQueue.Initialize(allRecipes, mainCamera, OnCustomerTimedOut, _ => audioController?.PlayCustomerArrived());
            }

            ResetSession();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Gentle clock tick (1 real second = 1 game minute)
            _gameMinutes += dt;
            if (_gameMinutes >= 1440f) _gameMinutes -= 1440f;
            int totalMin = Mathf.FloorToInt(_gameMinutes);
            hud?.SetClock(1, totalMin / 60, totalMin % 60);

            // Detect Wok_1 finishing cook -> stop burner loop + SFX_Dish_Ready + refresh highlights
            CounterWokSlot wok = MainWok;
            if (wok != null && wok.State != _prevWokState)
            {
                if (_prevWokState == CounterWokState.Cooking && wok.State == CounterWokState.Cooked)
                {
                    audioController?.StopBurnerLoop();
                    audioController?.PlayDishReady();
                    RefreshCustomerMatchHighlights();
                }
                else if (wok.State != CounterWokState.Cooking)
                {
                    audioController?.StopBurnerLoop();
                }
                _prevWokState = wok.State;
            }

            // Rice cooker progress
            if (_isCookingRice)
            {
                _riceCookTimer += dt;
                float t = riceCookDuration > 0.05f ? Mathf.Clamp01(_riceCookTimer / riceCookDuration) : 1f;
                if (riceProgressFill != null) riceProgressFill.fillAmount = t;
                if (_riceCookTimer >= riceCookDuration)
                {
                    _isCookingRice = false;
                    _ricePortions = maxRicePortions;
                    audioController?.PlayRiceDone();
                    PunchRice();
                    RefreshRiceCookerUI();
                    SyncAllStockBadges();
                    hud?.ShowToast("Nasi matang! (5/5 porsi)");
                }
            }

            // Station punch-scale settle
            TickPunch(riceCookerVisualPivot, _baseRiceScale, ref _ricePunchTimer, dt);
            TickPunch(trashBinVisualPivot, _baseTrashScale, ref _trashPunchTimer, dt);

            if (riceWorldCanvas != null && mainCamera != null)
            {
                riceWorldCanvas.transform.rotation = mainCamera.transform.rotation;
            }

            // Unified touch / mouse raycast tap (ignoring UI)
            if (TryGetTapDown(out Vector2 screenPos) && !IsPointerOverUi())
            {
                HandleWorldTap(screenPos);
            }
        }

        public void ResetSession()
        {
            audioController?.StopBurnerLoop();
            _money = 0;
            _gameMinutes = 10f * 60f + 30f;
            _ricePortions = maxRicePortions;
            _isCookingRice = false;
            _riceCookTimer = 0f;
            _prevWokState = CounterWokState.Empty;

            _stocks.Clear();
            if (berasIngredient != null) _stocks[berasIngredient.IngredientId] = defaultIngredientStock;
            if (leftCarboIngredients != null)
            {
                foreach (IngredientDefinition ing in leftCarboIngredients)
                {
                    if (ing != null && !IsNasi(ing)) _stocks[ing.IngredientId] = defaultIngredientStock;
                }
            }
            if (rightLaukIngredients != null)
            {
                foreach (IngredientDefinition ing in rightLaukIngredients)
                {
                    if (ing != null) _stocks[ing.IngredientId] = defaultIngredientStock;
                }
            }

            if (MainWok != null)
            {
                MainWok.ClearWok();
                MainWok.SetSelected(true);
            }
            if (prepRack != null) prepRack.ClearAll();
            if (customerQueue != null) customerQueue.ResetQueue();

            hud?.SetMoney(_money);
            hud?.SetClock(1, 10, 30);
            RefreshRiceCookerUI();
            SyncAllStockBadges();
            RefreshCustomerMatchHighlights();
        }

        private void HandleIngredientButtonTapped(IngredientDefinition ing)
        {
            if (ing == null) return;
            CounterWokSlot wok = MainWok;
            if (wok == null) return;

            if (!wok.CanAcceptIngredient())
            {
                audioController?.PlayError();
                wok.TriggerPunch(0.06f);
                hud?.ShowToast(wok.State == CounterWokState.Cooking ? "Wok sedang memasak!" : "Angkat masakan matang dulu!", isError: true);
                return;
            }

            bool isNasi = IsNasi(ing);
            if (isNasi)
            {
                if (_ricePortions <= 0)
                {
                    audioController?.PlayError();
                    PunchRice();
                    hud?.ShowToast("Nasi habis! Tap Rice Cooker.", isError: true);
                    return;
                }
            }
            else if (GetStock(ing.IngredientId) <= 0)
            {
                audioController?.PlayError();
                hud?.ShowToast($"Stok {ing.DisplayName} habis!", isError: true);
                return;
            }

            bool wasEmpty = wok.Ingredients.Count == 0;
            if (!wok.TryAddIngredient(ing, allRecipes, out bool matched))
            {
                audioController?.PlayError();
                hud?.ShowToast("Wok penuh (maks 4 bahan).", isError: true);
                return;
            }

            if (isNasi)
            {
                _ricePortions = Mathf.Max(0, _ricePortions - 1);
                PunchRice();
                RefreshRiceCookerUI();
            }
            else
            {
                _stocks[ing.IngredientId] = Mathf.Max(0, GetStock(ing.IngredientId) - 1);
            }

            // Flying ingredient arc -> Wok_1
            if (hud != null && mainCamera != null && ing.Icon != null)
            {
                Vector2 startPos = hud.GetIngredientButtonScreenPos(ing.IngredientId);
                Vector3 wokScreen = mainCamera.WorldToScreenPoint(wok.dishSpawnPoint != null ? wok.dishSpawnPoint.position : wok.transform.position);
                hud.LaunchFlyingIcon(ing.Icon, startPos, wokScreen, 0.18f, 100f, 0.92f, 0.65f);
            }

            if (matched)
                audioController?.PlayRecipeMatched();
            else
                audioController?.PlayIngredientAdd(wasEmpty);

            SyncAllStockBadges();
        }

        private void HandleCookButtonOnWok(CounterWokSlot wok)
        {
            if (wok == null) return;
            if (wok.StartCooking())
            {
                _prevWokState = CounterWokState.Cooking;
                audioController?.PlayCookStart();
                audioController?.SetBurnerLoopActive(true);
            }
        }

        private void HandleWorldTap(Vector2 screenPos)
        {
            if (mainCamera == null) return;
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 40f)) return;

            CounterStationTarget target = hit.collider.GetComponentInParent<CounterStationTarget>();
            if (target == null) return;

            switch (target.stationType)
            {
                case CounterStationType.RiceCooker:
                    HandleRiceCookerTap();
                    break;
                case CounterStationType.Wok:
                    HandleWokTap(MainWok);
                    break;
                case CounterStationType.PrepRack:
                    HandlePrepRackTap();
                    break;
                case CounterStationType.TrashBin:
                    HandleTrashBinTap();
                    break;
                case CounterStationType.Customer:
                case CounterStationType.Ojol:
                    HandleCustomerTap(target.customerEntry);
                    break;
            }
        }

        private void HandleRiceCookerTap()
        {
            if (_isCookingRice)
            {
                audioController?.PlayClick();
                return;
            }
            if (_ricePortions >= maxRicePortions)
            {
                audioController?.PlayClick();
                PunchRice();
                hud?.ShowToast($"Nasi masih penuh ({_ricePortions}/{maxRicePortions}).");
                return;
            }
            if (berasIngredient != null && GetStock(berasIngredient.IngredientId) <= 0)
            {
                audioController?.PlayError();
                hud?.ShowToast("Stok Beras habis!", isError: true);
                return;
            }

            if (berasIngredient != null)
            {
                _stocks[berasIngredient.IngredientId] = Mathf.Max(0, GetStock(berasIngredient.IngredientId) - 1);
            }
            _isCookingRice = true;
            _riceCookTimer = 0f;
            audioController?.PlayRiceStart();
            PunchRice();
            RefreshRiceCookerUI();
        }

        private void HandleWokTap(CounterWokSlot wok)
        {
            if (wok == null) return;

            if (wok.State == CounterWokState.ReadyToCook)
            {
                HandleCookButtonOnWok(wok);
                return;
            }

            if (wok.State == CounterWokState.Cooked && wok.MatchedRecipe != null)
            {
                // 1-Tap Auto-Serve: fly straight to first matching customer/Ojol, else park in PrepRack!
                CounterCustomerEntry match = customerQueue != null ? customerQueue.FindBestMatchingCustomer(wok.MatchedRecipe) : null;
                if (match != null)
                {
                    RecipeDefinition dish = wok.TakeCookedRecipe();
                    DeliverDishToCustomer(dish, match, GetWorldScreenPos(wok.dishSpawnPoint != null ? wok.dishSpawnPoint : wok.transform));
                    return;
                }

                if (prepRack != null && prepRack.HasEmptySlot())
                {
                    RecipeDefinition dish = wok.TakeCookedRecipe();
                    int slotIdx = prepRack.StoreDish(dish);
                    audioController?.PlayIngredientAdd(false);
                    if (hud != null && dish.Icon != null && slotIdx >= 0 && prepRack.slotAnchors[slotIdx] != null)
                    {
                        hud.LaunchFlyingIcon(dish.Icon, GetWorldScreenPos(wok.dishSpawnPoint), GetWorldScreenPos(prepRack.slotAnchors[slotIdx]), 0.18f, 70f, 0.95f, 0.72f);
                    }
                    RefreshCustomerMatchHighlights();
                    hud?.ShowToast($"{dish.DisplayName} ditaruh di PrepRack");
                    return;
                }

                audioController?.PlayError();
                hud?.ShowToast("Belum ada pesanan cocok & PrepRack penuh!", isError: true);
            }
        }

        private void HandlePrepRackTap()
        {
            if (prepRack == null) return;

            // If Wok_1 has a cooked dish and PrepRack has room -> park it
            CounterWokSlot wok = MainWok;
            if (wok != null && wok.State == CounterWokState.Cooked && wok.MatchedRecipe != null && prepRack.HasEmptySlot())
            {
                RecipeDefinition dish = wok.TakeCookedRecipe();
                int slotIdx = prepRack.StoreDish(dish);
                audioController?.PlayIngredientAdd(false);
                if (hud != null && dish.Icon != null && slotIdx >= 0 && prepRack.slotAnchors[slotIdx] != null)
                {
                    hud.LaunchFlyingIcon(dish.Icon, GetWorldScreenPos(wok.dishSpawnPoint), GetWorldScreenPos(prepRack.slotAnchors[slotIdx]), 0.18f, 70f, 0.95f, 0.72f);
                }
                RefreshCustomerMatchHighlights();
                return;
            }

            // Otherwise 1-tap auto-serve the first occupied slot that matches a waiting customer!
            for (int i = 0; i < 2; i++)
            {
                RecipeDefinition r = prepRack.PeekSlot(i);
                if (r == null) continue;
                CounterCustomerEntry match = customerQueue != null ? customerQueue.FindBestMatchingCustomer(r) : null;
                if (match != null)
                {
                    HandlePrepRackSlotTapped(i);
                    return;
                }
            }

            if (!prepRack.HasAnyDish)
            {
                audioController?.PlayClick();
            }
            else
            {
                audioController?.PlayError();
                hud?.ShowToast("Belum ada pelanggan memesan menu di rak.", isError: true);
            }
        }

        private void HandlePrepRackSlotTapped(int slotIdx)
        {
            if (prepRack == null) return;
            RecipeDefinition r = prepRack.PeekSlot(slotIdx);
            if (r == null) return;

            CounterCustomerEntry match = customerQueue != null ? customerQueue.FindBestMatchingCustomer(r) : null;
            if (match == null)
            {
                audioController?.PlayError();
                hud?.ShowToast($"Belum ada pesanan {r.DisplayName}!", isError: true);
                return;
            }

            Vector2 originPos = (prepRack.slotAnchors != null && slotIdx < prepRack.slotAnchors.Length && prepRack.slotAnchors[slotIdx] != null)
                ? GetWorldScreenPos(prepRack.slotAnchors[slotIdx])
                : GetWorldScreenPos(prepRack.transform);
            RecipeDefinition dish = prepRack.TakeSlot(slotIdx);
            DeliverDishToCustomer(dish, match, originPos);
        }

        private void HandleTrashBinTap()
        {
            CounterWokSlot wok = MainWok;
            if (wok != null && (wok.State == CounterWokState.Filling || wok.State == CounterWokState.ReadyToCook || wok.State == CounterWokState.Cooked))
            {
                wok.ClearWok();
                _prevWokState = CounterWokState.Empty;
                audioController?.PlayTrash();
                PunchTrash();
                RefreshCustomerMatchHighlights();
                hud?.ShowToast("Wok dikosongkan.");
                return;
            }

            if (prepRack != null && prepRack.HasAnyDish)
            {
                int first = prepRack.GetFirstOccupiedSlot();
                if (first >= 0)
                {
                    RecipeDefinition dumped = prepRack.TakeSlot(first);
                    audioController?.PlayTrash();
                    PunchTrash();
                    RefreshCustomerMatchHighlights();
                    if (dumped != null) hud?.ShowToast($"{dumped.DisplayName} dibuang.");
                }
                return;
            }

            audioController?.PlayClick();
            PunchTrash();
        }

        private void HandleCustomerTap(CounterCustomerEntry customer)
        {
            if (customer == null || !customer.isActive || customer.isLeavingHappy || customer.orderedRecipe == null) return;

            // 1-Tap Auto-Serve directly from Wok_1 if cooked & matches!
            CounterWokSlot wok = MainWok;
            if (wok != null && wok.State == CounterWokState.Cooked && wok.MatchedRecipe == customer.orderedRecipe)
            {
                Vector2 fromPos = GetWorldScreenPos(wok.dishSpawnPoint != null ? wok.dishSpawnPoint : wok.transform);
                RecipeDefinition dish = wok.TakeCookedRecipe();
                DeliverDishToCustomer(dish, customer, fromPos);
                return;
            }

            // Or directly from PrepRack if any slot matches!
            if (prepRack != null)
            {
                int rackSlot = prepRack.FindSlotForRecipe(customer.orderedRecipe);
                if (rackSlot >= 0)
                {
                    Vector2 fromPos = (prepRack.slotAnchors != null && rackSlot < prepRack.slotAnchors.Length && prepRack.slotAnchors[rackSlot] != null)
                        ? GetWorldScreenPos(prepRack.slotAnchors[rackSlot])
                        : GetWorldScreenPos(prepRack.transform);
                    RecipeDefinition dish = prepRack.TakeSlot(rackSlot);
                    DeliverDishToCustomer(dish, customer, fromPos);
                    return;
                }
            }

            audioController?.PlayError();
            customer.TriggerPunch();
            hud?.ShowToast($"Masak {customer.orderedRecipe.DisplayName} dulu!", isError: true);
        }

        private void DeliverDishToCustomer(RecipeDefinition dish, CounterCustomerEntry customer, Vector2 originScreenPos)
        {
            if (dish == null || customer == null) return;

            int earned = Mathf.Max(5000, dish.SellPrice);
            _money += earned;
            hud?.SetMoney(_money);

            Vector2 custScreenPos = GetWorldScreenPos(customer.bubbleRoot != null ? customer.bubbleRoot.transform : customer.transform);
            if (hud != null)
            {
                if (dish.Icon != null)
                {
                    hud.LaunchFlyingIcon(dish.Icon, originScreenPos, custScreenPos, 0.22f, 88f, 1.05f, 0.85f);
                }
                hud.SpawnFloatingMoney(earned, custScreenPos + new Vector2(0f, 34f));
            }

            customerQueue?.CompleteCustomerHappy(customer);
            audioController?.PlayServeSuccess();
            RefreshCustomerMatchHighlights();
        }

        private void OnCustomerTimedOut(CounterCustomerEntry customer)
        {
            audioController?.PlayError();
            if (customer != null && customer.orderedRecipe != null)
            {
                hud?.ShowToast($"{(customer.isOjol ? "Ojol" : "Pelanggan")} pergi!", isError: true);
            }
            RefreshCustomerMatchHighlights();
        }

        private void RefreshCustomerMatchHighlights()
        {
            RecipeDefinition wokDish = (MainWok != null && MainWok.State == CounterWokState.Cooked) ? MainWok.MatchedRecipe : null;
            customerQueue?.UpdateMatchHighlights(wokDish, prepRack);
        }

        private void RefreshRiceCookerUI()
        {
            if (riceProgressRoot != null) riceProgressRoot.SetActive(_isCookingRice);
            if (riceStatusText != null)
            {
                riceStatusText.text = _isCookingRice
                    ? "Masak..."
                    : (_ricePortions > 0 ? $"Nasi {_ricePortions}/{maxRicePortions}" : "HABIS!\nTap Masak");
            }
            if (riceStatusBg != null)
            {
                riceStatusBg.color = _isCookingRice
                    ? new Color32(255, 240, 198, 248)
                    : (_ricePortions > 0 ? new Color32(253, 246, 231, 246) : new Color32(250, 210, 204, 248));
            }
        }

        private void SyncAllStockBadges()
        {
            if (hud == null) return;
            if (leftCarboIngredients != null)
            {
                foreach (IngredientDefinition ing in leftCarboIngredients)
                {
                    if (ing == null) continue;
                    if (IsNasi(ing)) hud.SetIngredientStock(ing.IngredientId, _ricePortions, maxRicePortions);
                    else hud.SetIngredientStock(ing.IngredientId, GetStock(ing.IngredientId));
                }
            }
            if (rightLaukIngredients != null)
            {
                foreach (IngredientDefinition ing in rightLaukIngredients)
                {
                    if (ing == null) continue;
                    hud.SetIngredientStock(ing.IngredientId, GetStock(ing.IngredientId));
                }
            }
        }

        private void PunchRice()
        {
            if (riceCookerVisualPivot == null) return;
            _ricePunchTimer = 0.14f;
            riceCookerVisualPivot.localScale = new Vector3(_baseRiceScale.x * 1.12f, _baseRiceScale.y * 0.90f, _baseRiceScale.z * 1.12f);
        }

        private void PunchTrash()
        {
            if (trashBinVisualPivot == null) return;
            _trashPunchTimer = 0.14f;
            trashBinVisualPivot.localScale = new Vector3(_baseTrashScale.x * 1.12f, _baseTrashScale.y * 0.88f, _baseTrashScale.z * 1.12f);
        }

        private static void TickPunch(Transform t, Vector3 baseScale, ref float timer, float dt)
        {
            if (timer <= 0f || t == null) return;
            timer -= dt;
            t.localScale = Vector3.Lerp(t.localScale, baseScale, Mathf.Clamp01(dt * 18f));
            if (timer <= 0f) t.localScale = baseScale;
        }

        private Vector2 GetWorldScreenPos(Transform t)
        {
            if (mainCamera == null || t == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector3 sp = mainCamera.WorldToScreenPoint(t.position);
            return new Vector2(sp.x, sp.y);
        }

        private bool IsNasi(IngredientDefinition ing)
        {
            return ing != null && (ing == nasiIngredient || ing.IngredientId.IndexOf("nasi", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private int GetStock(string id)
        {
            return !string.IsNullOrEmpty(id) && _stocks.TryGetValue(id, out int q) ? q : 0;
        }

        private static bool IsPointerOverUi()
        {
            if (EventSystem.current == null) return false;
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                if (EventSystem.current.IsPointerOverGameObject(touchId)) return true;
            }
#endif
            return EventSystem.current.IsPointerOverGameObject();
        }

        private static bool TryGetTapDown(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                pos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0))
            {
                pos = Input.mousePosition;
                return true;
            }
#endif
            pos = Vector2.zero;
            return false;
        }
    }
}
