using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Rice cooker: player must carry raw rice (1 kg per item) from Pantry and load it here.
    /// Cooker level sets kg capacity (Lv1=1kg, Lv2=2kg, Lv3=3kg). Each 1 kg yields 5 cooked rice portions.
    /// </summary>
    public class RiceCookerStation : MonoBehaviour, IInteractable
    {
        [Header("Config")]
        [SerializeField] private IngredientDefinition riceIngredient;
        [SerializeField] private IngredientDefinition cookedRiceIngredient;
        [SerializeField] private int[] levelCapacitiesKg = { 1, 2, 3 };
        [SerializeField] private int[] upgradeCosts = { 50000, 120000 };
        [SerializeField, Min(1)] private int cookerLevel = 1;
        [SerializeField, Min(1)] private int portionsPerKg = 5;
        [SerializeField, Min(0.5f)] private float secondsPerKg = 4f;

        [Header("Visuals")]
        [SerializeField] private StationHighlightVisual highlightVisual;
        [SerializeField] private CarryItemVisual contentsVisual;
        [SerializeField] private GameObject progressBarRoot;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private Transform billboardTransform;

        private readonly List<KitchenItemInstance> _outputQueue = new List<KitchenItemInstance>();

        private int _loadedRiceKg;
        private bool _cooking;
        private int _cookingKg;
        private float _cookTimer;
        private float _cookDurationTotal;
        private Camera _mainCamera;

        public event Action OnCookerChanged;

        public int CookerLevel => cookerLevel;
        public int MaxLevel => levelCapacitiesKg != null && levelCapacitiesKg.Length > 0 ? levelCapacitiesKg.Length : 1;
        public bool IsMaxLevel => cookerLevel >= MaxLevel;
        public int PortionsPerKg => Mathf.Max(1, portionsPerKg);
        public int LoadedRiceKg => _loadedRiceKg;
        public int OutputCount => _outputQueue.Count;
        public bool IsCooking => _cooking;

        public int MaxCapacityKg
        {
            get
            {
                if (levelCapacitiesKg == null || levelCapacitiesKg.Length == 0)
                {
                    return cookerLevel;
                }

                int index = Mathf.Clamp(cookerLevel - 1, 0, levelCapacitiesKg.Length - 1);
                return Mathf.Max(1, levelCapacitiesKg[index]);
            }
        }

        public int NextUpgradeCost
        {
            get
            {
                if (IsMaxLevel || upgradeCosts == null || upgradeCosts.Length == 0)
                {
                    return 0;
                }

                int index = Mathf.Clamp(cookerLevel - 1, 0, upgradeCosts.Length - 1);
                return Mathf.Max(0, upgradeCosts[index]);
            }
        }

        private void Awake()
        {
            _mainCamera = Camera.main;
            RefreshVisuals();
        }

        private void Update()
        {
            if (_cooking)
            {
                _cookTimer += Time.deltaTime;
                if (_cookTimer >= _cookDurationTotal)
                {
                    FinishCooking();
                }

                UpdateProgressVisual();
            }
        }

        private void LateUpdate()
        {
            if (billboardTransform == null || !billboardTransform.gameObject.activeSelf)
            {
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera != null)
            {
                billboardTransform.rotation = _mainCamera.transform.rotation;
            }
        }

        public void Configure(
            IngredientDefinition beras,
            IngredientDefinition nasiMatang,
            StationHighlightVisual highlight,
            CarryItemVisual itemVisual,
            GameObject progressRoot,
            Image progressFill,
            Transform billboard,
            int level = 1,
            int[] capacitiesKg = null,
            int yieldPerKg = 5)
        {
            riceIngredient = beras;
            cookedRiceIngredient = nasiMatang;
            highlightVisual = highlight;
            contentsVisual = itemVisual;
            progressBarRoot = progressRoot;
            progressFillImage = progressFill;
            billboardTransform = billboard;
            cookerLevel = Mathf.Max(1, level);
            portionsPerKg = Mathf.Max(1, yieldPerKg);
            if (capacitiesKg != null && capacitiesKg.Length > 0)
            {
                levelCapacitiesKg = capacitiesKg;
            }

            RefreshVisuals();
        }

        public void SetCookerLevel(int level)
        {
            cookerLevel = Mathf.Clamp(level, 1, MaxLevel);
            RefreshVisuals();
            OnCookerChanged?.Invoke();
        }

        public bool TryUpgrade(CustomerQueueManager queueManager)
        {
            if (IsMaxLevel)
            {
                return false;
            }

            int cost = NextUpgradeCost;
            if (queueManager != null && !queueManager.TrySpendMoney(cost))
            {
                return false;
            }

            cookerLevel++;
            OnCookerChanged?.Invoke();
            return true;
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            if (player == null || _cooking)
            {
                return false;
            }

            if (_outputQueue.Count > 0)
            {
                return !player.HasItem;
            }

            if (player.HasItem)
            {
                return _loadedRiceKg < MaxCapacityKg
                    && player.HeldItem.State == KitchenItemState.Raw
                    && player.HeldItem.Ingredient == riceIngredient
                    && cookedRiceIngredient != null;
            }

            // Player with empty hands can manually start cooking a partial batch (e.g. 1 kg in a Lv2 cooker).
            return _loadedRiceKg > 0 && cookedRiceIngredient != null;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            if (_cooking)
            {
                int pct = Mathf.RoundToInt((_cookTimer / Mathf.Max(0.01f, _cookDurationTotal)) * 100f);
                return $"MASAK NASI\n{pct}%";
            }

            if (_outputQueue.Count > 0)
            {
                return $"AMBIL NASI\n({_outputQueue.Count} porsi)";
            }

            if (player != null && player.HasItem && player.HeldItem.Ingredient == riceIngredient)
            {
                if (_loadedRiceKg >= MaxCapacityKg)
                {
                    return $"PENUH\n({_loadedRiceKg}/{MaxCapacityKg} kg)";
                }

                int nextKg = _loadedRiceKg + 1;
                return nextKg >= MaxCapacityKg
                    ? $"MASUKKAN BERAS\n({nextKg}/{MaxCapacityKg} kg · MASAK)"
                    : $"MASUKKAN BERAS\n({nextKg}/{MaxCapacityKg} kg)";
            }

            if (_loadedRiceKg > 0)
            {
                int expectedPortions = _loadedRiceKg * PortionsPerKg;
                return $"MULAI MASAK\n({_loadedRiceKg} kg → {expectedPortions} nasi)";
            }

            return $"MASUKKAN BERAS\n(0/{MaxCapacityKg} kg)";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            if (_outputQueue.Count > 0)
            {
                KitchenItemInstance item = _outputQueue[0];
                _outputQueue.RemoveAt(0);
                if (player.TryGiveItem(item))
                {
                    player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.0f);
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPickup);
                    WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
                    RefreshVisuals();
                    OnCookerChanged?.Invoke();
                    PrologObjectiveManager.Instance?.NotifyRiceCooked();
                }
                else
                {
                    _outputQueue.Insert(0, item);
                }
                return;
            }

            if (player.HasItem)
            {
                player.TakeHeldItem();
                _loadedRiceKg++;
                WorldFloatingText.PunchScale(transform, 0.14f, 0.15f);

                if (_loadedRiceKg >= MaxCapacityKg)
                {
                    player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.0f);
                    StartBatchCook();
                }
                else
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPlace);
                    RefreshVisuals();
                    OnCookerChanged?.Invoke();
                }
                return;
            }

            if (_loadedRiceKg > 0)
            {
                player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.0f);
                StartBatchCook();
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlightVisual != null)
            {
                highlightVisual.SetHighlighted(highlighted);
            }
        }

        private void StartBatchCook()
        {
            if (_loadedRiceKg <= 0)
            {
                return;
            }

            _cooking = true;
            _cookingKg = _loadedRiceKg;
            _loadedRiceKg = 0;
            _cookTimer = 0f;
            _cookDurationTotal = Mathf.Max(1.5f, _cookingKg * secondsPerKg);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.riceCookerStart);
            WorldFloatingText.PunchScale(transform, 0.15f, 0.14f);
            RefreshVisuals();
            OnCookerChanged?.Invoke();
        }

        private void FinishCooking()
        {
            _cooking = false;
            int totalPortions = _cookingKg * PortionsPerKg;
            float maxFresh = cookedRiceIngredient != null ? cookedRiceIngredient.MaxFreshness : 100f;
            for (int i = 0; i < totalPortions; i++)
            {
                _outputQueue.Add(new KitchenItemInstance(cookedRiceIngredient, maxFresh));
            }

            _cookingKg = 0;
            _cookTimer = 0f;
            _cookDurationTotal = 0f;
            RefreshVisuals();
            OnCookerChanged?.Invoke();
            WorldFloatingText.PunchScale(transform, 0.18f, 0.15f);
            WorldFloatingText.Spawn(transform.position + Vector3.up * 1.45f, "Nasi Matang!", new Color(1f, 0.96f, 0.88f));
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.riceCookerDone);
            PrologObjectiveManager.Instance?.NotifyRiceCooked();
        }

        private void UpdateProgressVisual()
        {
            if (progressBarRoot == null || progressFillImage == null)
            {
                return;
            }

            bool show = _cooking;
            if (progressBarRoot.activeSelf != show)
            {
                progressBarRoot.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            float t = _cookDurationTotal <= 0.01f ? 0f : Mathf.Clamp01(_cookTimer / _cookDurationTotal);
            progressFillImage.fillAmount = t;
            progressFillImage.color = new Color(0.95f, 0.78f, 0.22f);
        }

        private void RefreshVisuals()
        {
            UpdateProgressVisual();
            if (contentsVisual == null)
            {
                return;
            }

            if (_outputQueue.Count > 0)
            {
                contentsVisual.Refresh(_outputQueue[0]);
            }
            else if (_loadedRiceKg > 0 || _cooking)
            {
                contentsVisual.Refresh(riceIngredient != null ? new KitchenItemInstance(riceIngredient, 100f) : null);
            }
            else
            {
                contentsVisual.Refresh(null);
            }
        }
    }
}
