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
        [SerializeField, Min(1f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(5f)] private float maxPatience = 45f;
        [SerializeField, Min(2f)] private float eatDuration = 5f;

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

	    private void UpdateAnimatorState()
	    {
		    if (_animator == null)
		    {
			    _animator = GetComponentInChildren<Animator>();
			    if (_animator == null) return;
		    }

		    bool isWalking  = State == CustomerState.WalkingToQueue
			    || State == CustomerState.WalkingToSeat
			    || State == CustomerState.Leaving;
		    bool isCarrying = State == CustomerState.WalkingToSeat;
		    bool isSitting  = State == CustomerState.Eating;

		    _animator.SetBool(IsWalkingHash,  isWalking);
		    _animator.SetBool(IsCarryingHash, isCarrying);
		    _animator.SetBool(IsSittingHash,  isSitting);
	    }

        public float PatienceRatio =>
            _effectiveMaxPatience > 0f
                ? Mathf.Clamp01(_patienceRemaining / _effectiveMaxPatience)
                : 0f;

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

            RefreshOverheadUI();
        }

        public void AssignQueueSpot(Transform queueSpot)
        {
            _targetPoint = queueSpot;
            if (State == CustomerState.WaitingInQueue)
            {
                State = CustomerState.WalkingToQueue;
            }
        }

        public void AcceptDishAndSeat(DiningTable table, Transform seat)
        {
            _reservedTable = table;
            _reservedSeat = seat;

            if (overheadCanvas != null)
            {
                overheadCanvas.gameObject.SetActive(false);
            }

            if (_reservedSeat != null)
            {
                _targetPoint = _reservedSeat;
                State = CustomerState.WalkingToSeat;
            }
            else
            {
                // Fallback if all seats are temporarily occupied: take away immediately.
                BeginLeaving();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            switch (State)
            {
                case CustomerState.WalkingToQueue:
                    if (MoveTowardsTarget(dt))
                    {
                        State = CustomerState.WaitingInQueue;
                    }
                    break;

                case CustomerState.WaitingInQueue:
                    FaceDirection(Vector3.back, dt);
                    _patienceRemaining -= dt;
                    UpdatePatienceBar();
                    if (_patienceRemaining <= 0f)
                    {
                        _manager?.NotifyCustomerTimedOut(this);
                        BeginLeaving();
                    }
                    break;

                case CustomerState.WalkingToSeat:
                    if (MoveTowardsTarget(dt))
                    {
                        _eatTimer = eatDuration;
                        State = CustomerState.Eating;
                    }
                    break;

                case CustomerState.Eating:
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
                    if (MoveTowardsTarget(dt))
                    {
                        Destroy(gameObject);
                    }
                    break;
            }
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
            if (overheadCanvas != null)
            {
                overheadCanvas.gameObject.SetActive(false);
            }

            _targetPoint = _exitPoint;
            State = CustomerState.Leaving;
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
