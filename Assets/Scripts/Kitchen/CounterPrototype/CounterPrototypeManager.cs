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
    /// Standalone First-Person Counter Tap-to-Cook prototype controller.
    /// Completely isolated from legacy Kios scenes and stations while reusing real
    /// IngredientDefinition and RecipeDefinition assets (RecipeDefinition.Matches).
    /// </summary>
    public class CounterPrototypeManager : MonoBehaviour
    {
        private enum CarrySourceKind
        {
            None,
            Wok,
            PrepRack
        }

        [Header("Core References")]
        public Camera mainCamera;
        public CounterPrototypeHUD hud;
        public CounterCustomerQueue customerQueue;
        public CounterPrepRack prepRack;
        public CounterWokSlot[] woks = new CounterWokSlot[2];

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
        private float _gameMinutes = 10f * 60f + 30f; // 10:30
        private int _activeWokIndex;
        private CarrySourceKind _carrySource = CarrySourceKind.None;
        private int _carrySourceIndex = -1;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (mainCamera == null) mainCamera = Camera.main;
        }

        private void Start()
        {
            if (hud != null)
            {
                hud.Build(leftCarboIngredients, rightLaukIngredients, HandleIngredientButtonTapped, ResetSession);
            }

            for (int i = 0; i < woks.Length; i++)
            {
                if (woks[i] != null)
                {
                    woks[i].Initialize(mainCamera, HandleCookButtonOnWok);
                }
            }

            if (customerQueue != null)
            {
                customerQueue.Initialize(allRecipes, mainCamera, OnCustomerTimedOut);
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
                    RefreshRiceCookerUI();
                    SyncAllStockBadges();
                    hud?.ShowToast("Nasi matang! (5/5 porsi)");
                }
            }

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
            _money = 0;
            _gameMinutes = 10f * 60f + 30f;
            _ricePortions = maxRicePortions;
            _isCookingRice = false;
            _riceCookTimer = 0f;
            _activeWokIndex = 0;
            ClearCarrySelection();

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

            for (int i = 0; i < woks.Length; i++)
            {
                if (woks[i] != null) woks[i].ClearWok();
            }
            if (prepRack != null) prepRack.ClearAll();
            if (customerQueue != null) customerQueue.ResetQueue();

            hud?.SetMoney(_money);
            hud?.SetClock(1, 10, 30);
            RefreshWokSelectionHighlights();
            RefreshRiceCookerUI();
            SyncAllStockBadges();
            UpdateHint();
            hud?.ShowToast("Sesi prototipe direset!");
        }

        private void HandleIngredientButtonTapped(IngredientDefinition ing)
        {
            if (ing == null) return;
            ClearCarrySelection();

            // Check stock (Nasi syncs directly to RiceCooker portions)
            bool isNasi = IsNasi(ing);
            if (isNasi)
            {
                if (_ricePortions <= 0)
                {
                    hud?.ShowToast("Nasi habis! Tap Rice Cooker untuk masak.", isError: true);
                    return;
                }
            }
            else if (GetStock(ing.IngredientId) <= 0)
            {
                hud?.ShowToast($"Stok {ing.DisplayName} habis!", isError: true);
                return;
            }

            // Auto-target wok: keep active wok if fillable, else switch to other fillable wok
            int targetIdx = FindTargetWokIndex();
            if (targetIdx < 0)
            {
                hud?.ShowToast("Kedua wajan penuh/sedang dipakai!", isError: true);
                return;
            }

            _activeWokIndex = targetIdx;
            CounterWokSlot wok = woks[targetIdx];
            if (!wok.TryAddIngredient(ing, allRecipes, out bool matched))
            {
                hud?.ShowToast($"{wok.labelName} penuh (maks 4 bahan).", isError: true);
                return;
            }

            if (isNasi)
            {
                _ricePortions = Mathf.Max(0, _ricePortions - 1);
                RefreshRiceCookerUI();
            }
            else
            {
                _stocks[ing.IngredientId] = Mathf.Max(0, GetStock(ing.IngredientId) - 1);
            }

            SyncAllStockBadges();
            RefreshWokSelectionHighlights();

            if (matched && wok.MatchedRecipe != null)
            {
                hud?.ShowToast($"Cocok! {wok.MatchedRecipe.DisplayName} — Tap {wok.labelName} untuk masak!");
            }
            UpdateHint();
        }

        private void HandleCookButtonOnWok(CounterWokSlot wok)
        {
            if (wok == null) return;
            if (wok.StartCooking())
            {
                ClearCarrySelection();
                // Auto-select other free wok for speedy combo cooking
                int nextFree = FindOtherFillableWok(wok.wokIndex);
                if (nextFree >= 0) _activeWokIndex = nextFree;
                RefreshWokSelectionHighlights();
                hud?.ShowToast($"Memasak {wok.MatchedRecipe.DisplayName}...");
                UpdateHint();
            }
        }

        private void HandleWorldTap(Vector2 screenPos)
        {
            if (mainCamera == null) return;
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 40f))
            {
                return;
            }

            CounterStationTarget target = hit.collider.GetComponentInParent<CounterStationTarget>();
            if (target == null) return;

            switch (target.stationType)
            {
                case CounterStationType.RiceCooker:
                    HandleRiceCookerTap();
                    break;
                case CounterStationType.Wok:
                    HandleWokTap(target.wokSlot);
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
                hud?.ShowToast("Rice Cooker sedang memasak...");
                return;
            }
            if (_ricePortions >= maxRicePortions)
            {
                hud?.ShowToast($"Nasi masih penuh ({_ricePortions}/{maxRicePortions}).");
                return;
            }
            if (berasIngredient != null && GetStock(berasIngredient.IngredientId) <= 0)
            {
                hud?.ShowToast("Stok Beras habis!", isError: true);
                return;
            }

            if (berasIngredient != null)
            {
                _stocks[berasIngredient.IngredientId] = Mathf.Max(0, GetStock(berasIngredient.IngredientId) - 1);
            }
            _isCookingRice = true;
            _riceCookTimer = 0f;
            RefreshRiceCookerUI();
            hud?.ShowToast("Memasak ulang Nasi (2 detik)...");
            UpdateHint();
        }

        private void HandleWokTap(CounterWokSlot wok)
        {
            if (wok == null) return;

            if (wok.State == CounterWokState.ReadyToCook)
            {
                HandleCookButtonOnWok(wok);
                return;
            }

            if (wok.State == CounterWokState.Cooked)
            {
                if (_carrySource == CarrySourceKind.Wok && _carrySourceIndex == wok.wokIndex)
                {
                    ClearCarrySelection();
                }
                else
                {
                    SelectCarryFromWok(wok);
                }
                UpdateHint();
                return;
            }

            // Otherwise select this wok as active target for ingredients (or trash)
            ClearCarrySelection();
            _activeWokIndex = wok.wokIndex;
            RefreshWokSelectionHighlights();
            UpdateHint();
        }

        private void HandlePrepRackTap()
        {
            if (prepRack == null) return;

            // If holding a cooked dish from a wok -> park it in PrepRack
            if (_carrySource == CarrySourceKind.Wok && _carrySourceIndex >= 0 && _carrySourceIndex < woks.Length)
            {
                CounterWokSlot srcWok = woks[_carrySourceIndex];
                if (srcWok != null && srcWok.State == CounterWokState.Cooked)
                {
                    if (!prepRack.HasEmptySlot())
                    {
                        hud?.ShowToast("PrepRack penuh (2/2)!", isError: true);
                        return;
                    }
                    RecipeDefinition dish = srcWok.TakeCookedRecipe();
                    prepRack.StoreDish(dish);
                    ClearCarrySelection();
                    _activeWokIndex = srcWok.wokIndex;
                    RefreshWokSelectionHighlights();
                    hud?.ShowToast($"{dish.DisplayName} ditaruh di PrepRack!");
                    UpdateHint();
                    return;
                }
            }

            // Otherwise cycle/select an occupied slot in PrepRack to serve
            if (!prepRack.HasAnyDish)
            {
                hud?.ShowToast("PrepRack kosong.");
                return;
            }

            int nextIdx = (_carrySource == CarrySourceKind.PrepRack)
                ? prepRack.GetNextOccupiedSlot(_carrySourceIndex)
                : prepRack.GetFirstOccupiedSlot();

            if (nextIdx >= 0)
            {
                SelectCarryFromRack(nextIdx);
                UpdateHint();
            }
        }

        private void HandleTrashBinTap()
        {
            if (_carrySource == CarrySourceKind.Wok && _carrySourceIndex >= 0 && _carrySourceIndex < woks.Length)
            {
                CounterWokSlot wok = woks[_carrySourceIndex];
                if (wok != null && wok.State != CounterWokState.Empty && wok.State != CounterWokState.Cooking)
                {
                    wok.ClearWok();
                    ClearCarrySelection();
                    hud?.ShowToast($"{wok.labelName} dikosongkan.");
                    UpdateHint();
                    return;
                }
            }
            if (_carrySource == CarrySourceKind.PrepRack && prepRack != null && _carrySourceIndex >= 0)
            {
                RecipeDefinition dumped = prepRack.TakeSlot(_carrySourceIndex);
                ClearCarrySelection();
                if (dumped != null) hud?.ShowToast($"{dumped.DisplayName} dibuang.");
                UpdateHint();
                return;
            }

            // Fallback: clear currently active wok if it has wrong/cooked contents
            if (_activeWokIndex >= 0 && _activeWokIndex < woks.Length)
            {
                CounterWokSlot active = woks[_activeWokIndex];
                if (active != null && (active.State == CounterWokState.Filling || active.State == CounterWokState.ReadyToCook || active.State == CounterWokState.Cooked))
                {
                    active.ClearWok();
                    hud?.ShowToast($"{active.labelName} dikosongkan.");
                    UpdateHint();
                }
            }
        }

        private void HandleCustomerTap(CounterCustomerEntry customer)
        {
            if (customer == null || !customer.isActive || customer.isLeavingHappy || customer.orderedRecipe == null) return;

            RecipeDefinition heldDish = GetSelectedCarryRecipe();
            if (heldDish == null)
            {
                hud?.ShowToast($"Pilih masakan matang dulu ({customer.orderedRecipe.DisplayName})!", isError: true);
                return;
            }

            if (heldDish != customer.orderedRecipe)
            {
                hud?.ShowToast($"Salah menu! Pesanan: {customer.orderedRecipe.DisplayName}", isError: true);
                return;
            }

            // Consume dish & reward money
            if (_carrySource == CarrySourceKind.Wok && _carrySourceIndex >= 0 && _carrySourceIndex < woks.Length)
            {
                woks[_carrySourceIndex].TakeCookedRecipe();
            }
            else if (_carrySource == CarrySourceKind.PrepRack && prepRack != null)
            {
                prepRack.TakeSlot(_carrySourceIndex);
            }

            int earned = Mathf.Max(5000, customer.orderedRecipe.SellPrice);
            _money += earned;
            hud?.SetMoney(_money);
            customerQueue?.CompleteCustomerHappy(customer);
            ClearCarrySelection();
            hud?.ShowToast($"+Rp {earned:N0} ({customer.orderedRecipe.DisplayName})!");
            UpdateHint();
        }

        private void OnCustomerTimedOut(CounterCustomerEntry customer)
        {
            if (customer != null && customer.orderedRecipe != null)
            {
                hud?.ShowToast($"{(customer.isOjol ? "Ojol" : "Pelanggan")} pergi menunggu {customer.orderedRecipe.DisplayName}!", isError: true);
            }
        }

        private void SelectCarryFromWok(CounterWokSlot wok)
        {
            ClearCarrySelection();
            _carrySource = CarrySourceKind.Wok;
            _carrySourceIndex = wok.wokIndex;
            wok.SetCarrySourceSelected(true);
            wok.RefreshVisuals();
            customerQueue?.HighlightMatching(wok.MatchedRecipe);
        }

        private void SelectCarryFromRack(int slotIdx)
        {
            ClearCarrySelection();
            _carrySource = CarrySourceKind.PrepRack;
            _carrySourceIndex = slotIdx;
            prepRack?.SetSelectedSlot(slotIdx);
            customerQueue?.HighlightMatching(prepRack != null ? prepRack.PeekSlot(slotIdx) : null);
        }

        private void ClearCarrySelection()
        {
            _carrySource = CarrySourceKind.None;
            _carrySourceIndex = -1;
            for (int i = 0; i < woks.Length; i++)
            {
                if (woks[i] != null && woks[i].IsCarrySourceSelected)
                {
                    woks[i].SetCarrySourceSelected(false);
                    woks[i].RefreshVisuals();
                }
            }
            prepRack?.SetSelectedSlot(-1);
            customerQueue?.HighlightMatching(null);
        }

        private RecipeDefinition GetSelectedCarryRecipe()
        {
            if (_carrySource == CarrySourceKind.Wok && _carrySourceIndex >= 0 && _carrySourceIndex < woks.Length)
            {
                return woks[_carrySourceIndex].State == CounterWokState.Cooked ? woks[_carrySourceIndex].MatchedRecipe : null;
            }
            if (_carrySource == CarrySourceKind.PrepRack && prepRack != null)
            {
                return prepRack.PeekSlot(_carrySourceIndex);
            }
            return null;
        }

        private int FindTargetWokIndex()
        {
            if (_activeWokIndex >= 0 && _activeWokIndex < woks.Length && woks[_activeWokIndex] != null && woks[_activeWokIndex].CanAcceptIngredient())
            {
                return _activeWokIndex;
            }
            return FindOtherFillableWok(_activeWokIndex);
        }

        private int FindOtherFillableWok(int excludeIndex)
        {
            for (int i = 0; i < woks.Length; i++)
            {
                if (i == excludeIndex) continue;
                if (woks[i] != null && woks[i].CanAcceptIngredient()) return i;
            }
            return -1;
        }

        private void RefreshWokSelectionHighlights()
        {
            for (int i = 0; i < woks.Length; i++)
            {
                if (woks[i] != null)
                {
                    woks[i].SetSelected(i == _activeWokIndex);
                    woks[i].RefreshVisuals();
                }
            }
        }

        private void RefreshRiceCookerUI()
        {
            if (riceProgressRoot != null) riceProgressRoot.SetActive(_isCookingRice);
            if (riceStatusText != null)
            {
                riceStatusText.text = _isCookingRice
                    ? "Masak Nasi..."
                    : (_ricePortions > 0 ? $"Nasi {_ricePortions}/{maxRicePortions}" : "HABIS!\nTap Masak");
            }
            if (riceStatusBg != null)
            {
                riceStatusBg.color = _isCookingRice
                    ? new Color32(255, 240, 198, 245)
                    : (_ricePortions > 0 ? new Color32(253, 246, 231, 240) : new Color32(250, 210, 204, 245));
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

        private void UpdateHint()
        {
            RecipeDefinition held = GetSelectedCarryRecipe();
            if (held != null)
            {
                hud?.SetHint($"Membawa {held.DisplayName} -> Tap Pelanggan / Ojol / PrepRack / Trash");
                return;
            }
            if (_activeWokIndex >= 0 && _activeWokIndex < woks.Length && woks[_activeWokIndex] != null)
            {
                CounterWokSlot w = woks[_activeWokIndex];
                if (w.State == CounterWokState.ReadyToCook && w.MatchedRecipe != null)
                {
                    hud?.SetHint($"{w.labelName} siap! Tap {w.labelName} untuk masak {w.MatchedRecipe.DisplayName}");
                }
                else
                {
                    hud?.SetHint($"Target: {w.labelName} — Tap bahan di baki bawah");
                }
            }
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
