using System;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    public enum CustomerState
    {
        WalkingToQueue,
        WaitingInQueue,
        WalkingToSeat,
        Eating,
        Leaving
    }

    /// <summary>
    /// Customer state machine: queues at cashier, requests a recipe, waits with patience,
    /// picks up dish at counter, sits at a DiningTable to eat, and leaves.
    /// </summary>
    public class CustomerAgent : MonoBehaviour
    {
        [Header("Movement & Ground")]
        [SerializeField, Min(0.3f)] private float walkSpeed = 1.6f;
        [SerializeField, Min(0.2f)] private float walkAnimReferenceSpeed = 1.6f;
        [Tooltip("Naikkan nilai ini jika kaki NPC sedikit tenggelam di lantai.")]
        [SerializeField] private float groundOffsetY = 0.15f;
        [SerializeField, Min(5f)] private float maxPatience = 45f;
        [SerializeField, Min(2f)] private float eatDuration = 5f;
        [SerializeField] private bool faceQueueSlotForward = true;
        [SerializeField] private Vector3 fallbackQueueFacing = Vector3.forward;

        [Header("Sitting Alignment")]
        [Tooltip("Otomatis mencari child bernama 'SitPoint' di dalam prefab NPC.")]
        [SerializeField] private Transform sitPoint;
        [Tooltip("Offset posisi lokal saat duduk (X=kanan, Y=atas, Z=depan sesuai arah kursi).")]
        [SerializeField] private Vector3 sitPositionOffset = Vector3.zero;
        [Tooltip("Tambahan rotasi Y (derajat) saat duduk jika arah hadap kursi perlu diputar.")]
        [SerializeField] private float sitRotationOffsetY = 0f;

        [Header("Carry Visual")]
        [Tooltip("Opsional: child bernama 'CarryPoint' di dalam prefab NPC untuk titik pegang piring.")]
        [SerializeField] private Transform carryPoint;
        [Tooltip("Posisi pegang makanan jika prefab NPC tidak punya child 'CarryPoint' (atau offset tambahan).")]
        [SerializeField] private Vector3 carryLocalOffset = new Vector3(0f, 1.05f, 0.45f);
        [SerializeField, Min(0.1f)] private float carryItemScale = 1f;
        [Tooltip("Sembunyikan makanan di tangan saat mulai duduk makan.")]
        [SerializeField] private bool hideCarriedDishWhileEating = true;

        [Header("Overhead UI")]
        [SerializeField] private Transform overheadCanvas;
        [SerializeField] private Text requestText;
        [SerializeField] private Image requestBadge;
        [SerializeField] private Image patienceFill;

        private CustomerQueueManager _manager;
        private Transform _targetPoint;
        private Transform _exitPoint;
        private DiningTable _reservedTable;
        private Transform _reservedSeat;
        private Camera _mainCamera;

        private Transform _visualRoot;
        private Vector3 _defaultVisualLocalPos;
        private Quaternion _defaultVisualLocalRot;
        private bool _visualDefaultsCaptured;
        private bool _isSitPoseApplied;

        private GameObject _carriedDishVisual;
        private bool _hasCustomCarryPoint;

        private float _patienceRemaining;
        private float _effectiveMaxPatience = 45f;
        private float _eatTimer;

        public RecipeDefinition RequestedRecipe { get; private set; }
        public CustomerState State { get; private set; }
        public bool IsAtQueueDestination => State == CustomerState.WaitingInQueue;

        private Animator _animator;
        private static readonly int IsWalkingHash  = Animator.StringToHash("IsWalking");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int IsSittingHash  = Animator.StringToHash("IsSitting");

        public float PatienceRatio =>
            _effectiveMaxPatience > 0f
                ? Mathf.Clamp01(_patienceRemaining / _effectiveMaxPatience)
                : 0f;

        public void ConfigureMovementAndSitting(
            float moveSpeed,
            float animRefSpeed,
            float bodyGroundOffsetY,
            Vector3 sitOffset,
            float sitYawOffset,
            Vector3 carryOffset,
            float carriedScale,
            bool hideDishWhenEating = true)
        {
            walkSpeed = Mathf.Max(0.3f, moveSpeed);
            walkAnimReferenceSpeed = Mathf.Max(0.2f, animRefSpeed);
            groundOffsetY = bodyGroundOffsetY;
            sitPositionOffset = sitOffset;
            sitRotationOffsetY = sitYawOffset;
            carryLocalOffset = carryOffset;
            carryItemScale = Mathf.Max(0.1f, carriedScale);
            hideCarriedDishWhileEating = hideDishWhenEating;
        }

        public void Initialize(
            CustomerQueueManager manager,
            RecipeDefinition recipe,
            Transform queueSpot,
            Transform exitPoint,
            Transform canvasTransform,
            Text label,
            Image badge,
            Image patienceBar,
            float patienceMultiplier = 1f)
        {
            _manager = manager;
            RequestedRecipe = recipe;
            _targetPoint = queueSpot;
            _exitPoint = exitPoint;
            overheadCanvas = canvasTransform;
            requestText = label;
            requestBadge = badge;
            patienceFill = patienceBar;

            _effectiveMaxPatience = Mathf.Max(5f, maxPatience * Mathf.Clamp(patienceMultiplier, 0.25f, 3f));
            _patienceRemaining = _effectiveMaxPatience;
            State = CustomerState.WalkingToQueue;
            _mainCamera = Camera.main;

            CacheVisualAndAnchors();
            ApplyStandingGroundOffset();
            RefreshOverheadUI();
            UpdateAnimatorState();
        }

        public void AssignQueueSpot(Transform queueSpot)
        {
            _targetPoint = queueSpot;
            if (State == CustomerState.WaitingInQueue)
            {
                State = CustomerState.WalkingToQueue;
                UpdateAnimatorState();
            }
        }

        public void AcceptDishAndSeat(DiningTable table, Transform seat, KitchenItemInstance servedDish = null)
        {
            _reservedTable = table;
            _reservedSeat = seat;

            if (overheadCanvas != null)
            {
                overheadCanvas.gameObject.SetActive(false);
            }

            if (_reservedSeat != null)
            {
                SpawnCarriedDishVisual(servedDish);
                _targetPoint = _reservedSeat;
                State = CustomerState.WalkingToSeat;
                UpdateAnimatorState();
            }
            else
            {
                BeginLeaving();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            switch (State)
            {
                case CustomerState.WalkingToQueue:
                    ApplyStandingGroundOffset();
                    if (MoveTowardsTarget(dt))
                    {
                        State = CustomerState.WaitingInQueue;
                    }
                    break;

                case CustomerState.WaitingInQueue:
                    ApplyStandingGroundOffset();
                    Vector3 queueDir = (faceQueueSlotForward && _targetPoint != null)
                        ? _targetPoint.forward
                        : fallbackQueueFacing;
                    FaceDirection(queueDir, dt);

                    _patienceRemaining -= dt;
                    UpdatePatienceBar();
                    if (_patienceRemaining <= 0f)
                    {
                        _manager?.NotifyCustomerTimedOut(this);
                        BeginLeaving();
                    }
                    break;

                case CustomerState.WalkingToSeat:
                    ApplyStandingGroundOffset();
                    UpdateCarriedDishTransform();
                    if (MoveTowardsTarget(dt))
                    {
                        _eatTimer = eatDuration;
                        State = CustomerState.Eating;
                        if (hideCarriedDishWhileEating && _carriedDishVisual != null)
                        {
                            _carriedDishVisual.SetActive(false);
                        }
                        ApplySeatAlignment();
                    }
                    break;

                case CustomerState.Eating:
                    ApplySeatAlignment();

                    _eatTimer -= dt;
                    if (_eatTimer <= 0f)
                    {
                        if (_reservedTable != null && _reservedSeat != null)
                        {
                            _reservedTable.ReleaseSeat(_reservedSeat);
                        }

                        BeginLeaving();
                    }
                    break;

                case CustomerState.Leaving:
                    ApplyStandingGroundOffset();
                    if (MoveTowardsTarget(dt))
                    {
                        Destroy(gameObject);
                    }
                    break;
            }

            UpdateAnimatorState();
        }

        private void LateUpdate()
        {
            if (overheadCanvas == null || !overheadCanvas.gameObject.activeSelf)
            {
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera != null)
            {
                overheadCanvas.rotation = _mainCamera.transform.rotation;
            }
        }

        private void CacheVisualAndAnchors()
        {
            if (_visualRoot == null)
            {
                Transform body = transform.Find("Body");
                _visualRoot = body != null ? body : transform;
            }

            if (!_visualDefaultsCaptured && _visualRoot != null)
            {
                _defaultVisualLocalPos = _visualRoot.localPosition;
                _defaultVisualLocalRot = _visualRoot.localRotation;
                _visualDefaultsCaptured = true;
            }

            if (sitPoint == null && _visualRoot != null)
            {
                sitPoint = FindChildRecursive(_visualRoot, "SitPoint");
            }

            if (carryPoint == null && _visualRoot != null)
            {
                carryPoint = FindChildRecursive(_visualRoot, "CarryPoint");
                _hasCustomCarryPoint = carryPoint != null;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (string.Equals(child.name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }

                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private void ApplyStandingGroundOffset()
        {
            if (_visualRoot == null || _visualRoot == transform || !_visualDefaultsCaptured)
            {
                return;
            }

            Vector3 standingPos = _defaultVisualLocalPos + new Vector3(0f, groundOffsetY, 0f);
            if (_visualRoot.localPosition != standingPos)
            {
                _visualRoot.localPosition = standingPos;
            }
        }

        private void SpawnCarriedDishVisual(KitchenItemInstance servedDish)
        {
            ClearCarriedDishVisual();
            CacheVisualAndAnchors();

            RecipeDefinition recipe = servedDish != null && servedDish.Recipe != null
                ? servedDish.Recipe
                : RequestedRecipe;

            GameObject prefab = null;
            if (recipe != null)
            {
                if (servedDish != null && servedDish.State == KitchenItemState.Burned && recipe.BurnedDishPrefab != null)
                {
                    prefab = recipe.BurnedDishPrefab;
                }
                else if (recipe.CookedDishPrefab != null)
                {
                    prefab = recipe.CookedDishPrefab;
                }
                else if (recipe.RawDishPrefab != null)
                {
                    prefab = recipe.RawDishPrefab;
                }
            }

            Transform parent = _hasCustomCarryPoint && carryPoint != null
                ? carryPoint
                : (_visualRoot != null ? _visualRoot : transform);

            if (prefab != null)
            {
                _carriedDishVisual = Instantiate(prefab, parent);
                _carriedDishVisual.name = "CarriedDishVisual";

                Collider[] cols = _carriedDishVisual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    cols[i].enabled = false;
                }
            }
            else
            {
                // Fallback jika CookedDishPrefab di RecipeDefinition belum diisi
                _carriedDishVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _carriedDishVisual.name = "CarriedDishFallback";
                _carriedDishVisual.transform.SetParent(parent, false);
                Destroy(_carriedDishVisual.GetComponent<Collider>());

                Renderer r = _carriedDishVisual.GetComponent<Renderer>();
                if (r != null && recipe != null)
                {
                    r.material.color = recipe.DishColor;
                }

                _carriedDishVisual.transform.localScale = new Vector3(0.32f, 0.05f, 0.32f);
            }

            UpdateCarriedDishTransform();
        }

        private void UpdateCarriedDishTransform()
        {
            if (_carriedDishVisual == null)
            {
                return;
            }

            _carriedDishVisual.transform.localPosition = _hasCustomCarryPoint
                ? Vector3.zero
                : carryLocalOffset;
            _carriedDishVisual.transform.localRotation = Quaternion.identity;

            if (_carriedDishVisual.name != "CarriedDishFallback")
            {
                _carriedDishVisual.transform.localScale = Vector3.one * carryItemScale;
            }
        }

        private void ClearCarriedDishVisual()
        {
            if (_carriedDishVisual != null)
            {
                Destroy(_carriedDishVisual);
                _carriedDishVisual = null;
            }
        }

        private void ApplySeatAlignment()
        {
            if (_reservedSeat == null)
            {
                return;
            }

            CacheVisualAndAnchors();

            Vector3 seatForward = _reservedSeat.forward;
            seatForward.y = 0f;
            if (seatForward.sqrMagnitude > 0.001f)
            {
                Quaternion baseRot = Quaternion.LookRotation(seatForward.normalized, Vector3.up);
                transform.rotation = baseRot * Quaternion.Euler(0f, sitRotationOffsetY, 0f);
            }

            transform.position = new Vector3(_reservedSeat.position.x, transform.position.y, _reservedSeat.position.z);

            if (_visualRoot != null && _visualRoot != transform)
            {
                Vector3 desiredWorldSeatPos = _reservedSeat.position + transform.rotation * sitPositionOffset;

                if (sitPoint != null)
                {
                    _visualRoot.localPosition = _defaultVisualLocalPos;
                    _visualRoot.localRotation = _defaultVisualLocalRot;

                    Vector3 worldDelta = desiredWorldSeatPos - sitPoint.position;
                    _visualRoot.position += worldDelta;
                }
                else
                {
                    _visualRoot.localPosition = _defaultVisualLocalPos + sitPositionOffset;
                    _visualRoot.localRotation = _defaultVisualLocalRot;
                }
            }

            _isSitPoseApplied = true;
        }

        private void ResetSeatAlignment()
        {
            if (!_isSitPoseApplied)
            {
                return;
            }

            if (_visualRoot != null && _visualRoot != transform && _visualDefaultsCaptured)
            {
                _visualRoot.localPosition = _defaultVisualLocalPos + new Vector3(0f, groundOffsetY, 0f);
                _visualRoot.localRotation = _defaultVisualLocalRot;
            }

            _isSitPoseApplied = false;
        }

        private void UpdateAnimatorState()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
                if (_animator == null)
                {
                    return;
                }
            }

            bool isWalking = State == CustomerState.WalkingToQueue
                || State == CustomerState.WalkingToSeat
                || State == CustomerState.Leaving;
            bool isCarrying = State == CustomerState.WalkingToSeat;
            bool isSitting = State == CustomerState.Eating;

            _animator.SetBool(IsWalkingHash, isWalking);
            _animator.SetBool(IsCarryingHash, isCarrying);
            _animator.SetBool(IsSittingHash, isSitting);

            if (isWalking && walkAnimReferenceSpeed > 0.01f)
            {
                _animator.speed = Mathf.Clamp(walkSpeed / walkAnimReferenceSpeed, 0.5f, 2.5f);
            }
            else
            {
                _animator.speed = 1f;
            }
        }

        private bool MoveTowardsTarget(float dt)
        {
            if (_targetPoint == null)
            {
                return true;
            }

            Vector3 targetPos = new Vector3(_targetPoint.position.x, transform.position.y, _targetPoint.position.z);
            Vector3 toTarget = targetPos - transform.position;
            float dist = toTarget.magnitude;

            if (dist <= 0.08f)
            {
                transform.position = targetPos;
                return true;
            }

            Vector3 dir = toTarget / dist;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, walkSpeed * dt);
            FaceDirection(dir, dt);
            return false;
        }

        private void FaceDirection(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 540f * dt);
        }

        private void BeginLeaving()
        {
            ClearCarriedDishVisual();
            ResetSeatAlignment();

            if (overheadCanvas != null)
            {
                overheadCanvas.gameObject.SetActive(false);
            }

            _targetPoint = _exitPoint;
            State = CustomerState.Leaving;
            UpdateAnimatorState();
        }

        private void RefreshOverheadUI()
        {
            if (RequestedRecipe == null)
            {
                return;
            }

            if (requestText != null)
            {
                requestText.text = RequestedRecipe.DisplayName;
            }

            if (requestBadge != null)
            {
                requestBadge.color = RequestedRecipe.DishColor;
            }

            UpdatePatienceBar();
        }

        private void UpdatePatienceBar()
        {
            if (patienceFill == null)
            {
                return;
            }

            float ratio = Mathf.Clamp01(_patienceRemaining / _effectiveMaxPatience);
            patienceFill.fillAmount = ratio;
            patienceFill.color = ratio > 0.4f
                ? new Color(0.25f, 0.85f, 0.35f)
                : new Color(0.95f, 0.25f, 0.20f);
        }
    }
}