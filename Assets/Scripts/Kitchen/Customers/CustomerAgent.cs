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
	/// Customer state machine: walks to queue, thinks briefly ("..."), orders with Indonesian
	/// warung dialogue (1+ portions), picks up dish, sits to eat, and leaves.
	/// </summary>
	public class CustomerAgent : MonoBehaviour
	{
		[Header("Movement & Ground")]
		[SerializeField, Min(0.3f)] private float walkSpeed = 1.6f;
		[SerializeField, Min(0.2f)] private float walkAnimReferenceSpeed = 1.6f;
		[SerializeField] private float groundOffsetY = 0.15f;
		[SerializeField, Min(5f)] private float maxPatience = 45f;
		[SerializeField, Min(2f)] private float eatDuration = 5f;
		[SerializeField] private bool faceQueueSlotForward = true;
		[SerializeField] private Vector3 fallbackQueueFacing = Vector3.forward;

		[Header("Sitting Alignment")]
		[SerializeField] private Transform sitPoint;
		[SerializeField] private Vector3 sitPositionOffset = Vector3.zero;
		[SerializeField] private float sitRotationOffsetY = 0f;

		[Header("Carry Visual")]
		[SerializeField] private Transform carryPoint;
		[SerializeField] private Vector3 carryLocalOffset = new Vector3(0f, 1.05f, 0.45f);
		[SerializeField, Min(0.1f)] private float carryItemScale = 1f;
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

		// Thinking / order delay state
		private float _thinkTimer;
		private float _dotAnimTimer;
		private int _dotCount = 1;
		private bool _hasPlacedOrder;
		private bool _isFrontOfQueue;
		private bool _shownImpatientChatter;
		private string _impatientChatterLine = string.Empty;
		private float _happyBubbleTimer;

		private static readonly string[] HappyChatterLines =
		{
			"Mantap, pas di lidah!",
			"Wuih enak banget bang, makasih!",
			"Juara! Besok mampir lagi ah.",
			"Mantul! Cepet banget nyajinya.",
			"Sedap! Worth it banget nih."
		};

		private static readonly string[] ImpatientChatterLines =
		{
			"Lama amat bang, keburu telat!",
			"Mas, udah mau hangus nih perutku...",
			"Waduh, antreannya panjang bener.",
			"Buru-buru nih bang, tolong ya!"
		};

		public RecipeDefinition RequestedRecipe { get; private set; }
		public int RequestedQuantity { get; private set; } = 1;
		public int DeliveredQuantity { get; private set; }
		public int RemainingQuantity => Mathf.Max(0, RequestedQuantity - DeliveredQuantity);
		public string OrderDialogText { get; private set; } = string.Empty;
		public bool HasPlacedOrder => _hasPlacedOrder;
		public bool IsThinkingOrder => State == CustomerState.WaitingInQueue && _isFrontOfQueue && !_hasPlacedOrder;
		public bool IsReadyToBeServed => State == CustomerState.WaitingInQueue && _isFrontOfQueue && _hasPlacedOrder;

		public CustomerState State { get; private set; }
		public bool IsAtQueueDestination => IsReadyToBeServed;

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
			float patienceMultiplier = 1f,
			int orderQuantity = 1,
			string orderDialog = "",
			float thinkDuration = 2f,
			bool isFrontOfQueue = false)
		{
			_manager = manager;
			_isFrontOfQueue = isFrontOfQueue;
			RequestedRecipe = recipe;
			RequestedQuantity = Mathf.Max(1, orderQuantity);
			DeliveredQuantity = 0;
			OrderDialogText = string.IsNullOrWhiteSpace(orderDialog)
				? (recipe != null ? $"{recipe.DisplayName} {RequestedQuantity}, Mas!" : "Pesan 1, Mas!")
				: orderDialog;

			_thinkTimer = Mathf.Max(0f, thinkDuration);
			_hasPlacedOrder = _thinkTimer <= 0.01f;
			_dotAnimTimer = 0f;
			_dotCount = 1;

			_targetPoint = queueSpot;
			_exitPoint = exitPoint;
			overheadCanvas = canvasTransform;
			requestText = label;
			requestBadge = badge;
			patienceFill = patienceBar;

			float qtyPatienceBoost = 1f + (RequestedQuantity - 1) * 0.25f;
			_effectiveMaxPatience = Mathf.Max(5f, maxPatience * qtyPatienceBoost * Mathf.Clamp(patienceMultiplier, 0.25f, 3f));
			_patienceRemaining = _effectiveMaxPatience;
			State = CustomerState.WalkingToQueue;
			_mainCamera = Camera.main;

			CacheVisualAndAnchors();
			ApplyStandingGroundOffset();
			BlobShadowFollower.AttachIfMissing(transform, 0.92f, 0.025f);

			// Sembunyikan bubble saat masih berjalan masuk antrean
			if (overheadCanvas != null)
			{
				overheadCanvas.gameObject.SetActive(false);
			}

			UpdateAnimatorState();
			ApplyRandomAnimatorOffset();
		}

		private void ApplyRandomAnimatorOffset()
		{
			if (_animator == null || _animator.runtimeAnimatorController == null) return;
			AnimatorStateInfo st = _animator.GetCurrentAnimatorStateInfo(0);
			if (st.fullPathHash != 0)
			{
				_animator.Play(st.fullPathHash, 0, UnityEngine.Random.Range(0f, 1f));
			}
		}

		/// <summary>
		/// Menerima 1 porsi masakan. Mengembalikan true jika semua porsi sudah lengkap.
		/// </summary>
		public bool TryReceiveDishPortion(float patienceBonusRatio = 0.35f)
		{
			DeliveredQuantity++;
			WorldFloatingText.PunchScale(transform, 0.09f, 0.14f);

			if (DeliveredQuantity < RequestedQuantity)
			{
				_patienceRemaining = Mathf.Min(
					_effectiveMaxPatience,
					_patienceRemaining + _effectiveMaxPatience * Mathf.Clamp01(patienceBonusRatio));
				RefreshOverheadUI();
				return false;
			}

			return true;
		}

		public void AssignQueueSpot(Transform queueSpot, bool isFrontOfQueue = false)
		{
			_targetPoint = queueSpot;
			_isFrontOfQueue = isFrontOfQueue;

			if (State == CustomerState.WaitingInQueue)
			{
				State = CustomerState.WalkingToQueue;
				if (overheadCanvas != null)
				{
					overheadCanvas.gameObject.SetActive(false);
				}
				UpdateAnimatorState();
			}
		}

		public void AcceptDishAndSeat(DiningTable table, Transform seat, KitchenItemInstance servedDish = null)
		{
			_reservedTable = table;
			_reservedSeat = seat;
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.customerHappy);
			WorldFloatingText.PunchScale(transform, 0.10f, 0.15f);

			if (overheadCanvas != null)
			{
				_happyBubbleTimer = 2.2f;
				if (requestText != null)
				{
					requestText.text = HappyChatterLines[UnityEngine.Random.Range(0, HappyChatterLines.Length)];
				}
				if (patienceFill != null)
				{
					patienceFill.fillAmount = 1f;
					patienceFill.color = new Color32(79, 138, 91, 255);
				}
				overheadCanvas.gameObject.SetActive(true);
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
					EnterWaitingInQueue();
				}
				break;

			case CustomerState.WaitingInQueue:
				ApplyStandingGroundOffset();
				Vector3 queueDir = (faceQueueSlotForward && _targetPoint != null)
					? _targetPoint.forward
					: fallbackQueueFacing;
				FaceDirection(queueDir, dt);

				// NPC yang masih antre di belakang tidak memicu dialog, mikir, atau timer kesabaran
				if (!_isFrontOfQueue)
				{
					if (overheadCanvas != null && overheadCanvas.gameObject.activeSelf)
					{
						overheadCanvas.gameObject.SetActive(false);
					}
					break;
				}

				if (!_hasPlacedOrder)
				{
					UpdateThinkingOrder(dt);
					break;
				}

				_patienceRemaining -= dt;
				UpdatePatienceBar();
				if (_patienceRemaining <= 0f)
				{
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.customerAngry);
					_manager?.NotifyCustomerTimedOut(this);
					BeginLeaving();
				}
				break;

			case CustomerState.WalkingToSeat:
				ApplyStandingGroundOffset();
				UpdateCarriedDishTransform();
				UpdateHappyBubbleTimer(dt);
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
				UpdateHappyBubbleTimer(dt);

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

		private void EnterWaitingInQueue()
		{
			if (!_isFrontOfQueue)
			{
				if (overheadCanvas != null)
				{
					overheadCanvas.gameObject.SetActive(false);
				}
				return;
			}

			if (overheadCanvas != null)
			{
				overheadCanvas.gameObject.SetActive(true);
			}

			if (_hasPlacedOrder)
			{
				RefreshOverheadUI();
			}
			else
			{
				RefreshThinkingUI();
			}
		}

		private void UpdateThinkingOrder(float dt)
		{
			_thinkTimer -= dt;
			_dotAnimTimer += dt;

			if (_dotAnimTimer >= 0.35f)
			{
				_dotAnimTimer = 0f;
				_dotCount = (_dotCount % 5) + 1; // . .. ... .... .....
				RefreshThinkingUI();
			}

			if (_thinkTimer <= 0f)
			{
				_hasPlacedOrder = true;
				RefreshOverheadUI();
				_manager?.NotifyCustomerOrderReady();
			}
		}

		private void RefreshThinkingUI()
		{
			if (requestText != null)
			{
				requestText.text = new string('.', _dotCount);
			}

			if (requestBadge != null)
			{
				requestBadge.sprite = null;
				requestBadge.color = new Color32(230, 213, 184, 255);
			}

			if (patienceFill != null)
			{
				patienceFill.fillAmount = 1f;
				patienceFill.color = new Color32(91, 155, 213, 255);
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
				string baseOrder = (RequestedQuantity > 1 && DeliveredQuantity > 0)
					? $"{OrderDialogText} ({DeliveredQuantity}/{RequestedQuantity})"
					: OrderDialogText;
				requestText.text = (_shownImpatientChatter && !string.IsNullOrEmpty(_impatientChatterLine))
					? $"{baseOrder}\n<size=14><color=#c94a38><i>\"{_impatientChatterLine}\"</i></color></size>"
					: baseOrder;
			}

			if (requestBadge != null)
			{
				Sprite menuIcon = RequestedRecipe.Icon;
				requestBadge.sprite = menuIcon;
				requestBadge.color = menuIcon != null ? Color.white : RequestedRecipe.DishColor;
				requestBadge.preserveAspect = menuIcon != null;
			}

			UpdatePatienceBar();
		}

		private void UpdateHappyBubbleTimer(float dt)
		{
			if (_happyBubbleTimer <= 0f) return;
			_happyBubbleTimer -= dt;
			if (_happyBubbleTimer <= 0f && overheadCanvas != null)
			{
				overheadCanvas.gameObject.SetActive(false);
			}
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
				? new Color32(79, 138, 91, 255)
				: new Color32(201, 74, 56, 255);

			if (!_shownImpatientChatter && ratio <= 0.35f && _hasPlacedOrder && State == CustomerState.WaitingInQueue)
			{
				_shownImpatientChatter = true;
				_impatientChatterLine = ImpatientChatterLines[UnityEngine.Random.Range(0, ImpatientChatterLines.Length)];
				RefreshOverheadUI();
			}
		}
	}
}