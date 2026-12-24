using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	public enum OjolDriverState
	{
		WalkingToPickup,
		WaitingForDish,
		LeavingWithDish,
		LeavingEmpty
	}

	/// <summary>
	/// NPC driver ojol FSM (WalkingToPickup -> WaitingForDish -> LeavingWithDish / LeavingEmpty).
	/// Implements IInteractable so the player can hand over the matching cooked dish directly.
	/// </summary>
	public class OjolDriverAgent : MonoBehaviour, IInteractable
	{
		private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
		private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");

		private OjolOrderManager _manager;
		private OjolOrder _order;
		private OjolPickupCounterStation _pickupCounter;
		private int _counterSlotIndex = -1;
		private bool _isCounterPickupMode;
		private Transform _pickupPoint;
		private Transform _exitPoint;
		private Transform _visualRoot;
		private Transform _carryPoint;
		private bool _hasCustomCarryPoint;
		private Animator _animator;
		private Camera _mainCamera;

		private Transform _overheadCanvas;
		private Text _menuText;
		private Image _timerFill;
		private GameObject _carriedDishVisual;

		private float _walkSpeed = 1.95f;
		private float _groundOffsetY = 0.15f;
		private Vector3 _carryLocalOffset = new Vector3(0f, 1.05f, 0.45f);
		private float _carryItemScale = 1f;
		private float _happyBubbleTimer;

		public OjolDriverState State { get; private set; } = OjolDriverState.WalkingToPickup;
		public OjolOrder Order => _order;

		public void InitializeForCounterPickup(
			OjolOrderManager manager,
			OjolOrder order,
			OjolPickupCounterStation counter,
			int slotIndex,
			Transform pickupPoint,
			Transform exitPoint,
			Transform overheadCanvas,
			Text menuText,
			Image timerFill,
			float walkSpeed = 1.95f,
			float groundOffsetY = 0.15f)
		{
			_pickupCounter = counter;
			_counterSlotIndex = slotIndex;
			_isCounterPickupMode = true;
			Initialize(manager, order, pickupPoint, exitPoint, overheadCanvas, menuText, timerFill, walkSpeed, groundOffsetY);
			if (_overheadCanvas != null)
			{
				if (_menuText != null) _menuText.text = $"Ambil #{order.OrderId}";
				_overheadCanvas.gameObject.SetActive(true);
			}
		}

		public void Initialize(
			OjolOrderManager manager,
			OjolOrder order,
			Transform pickupPoint,
			Transform exitPoint,
			Transform overheadCanvas,
			Text menuText,
			Image timerFill,
			float walkSpeed = 1.95f,
			float groundOffsetY = 0.15f)
		{
			_manager = manager;
			_order = order;
			_pickupPoint = pickupPoint;
			_exitPoint = exitPoint;
			_overheadCanvas = overheadCanvas;
			_menuText = menuText;
			_timerFill = timerFill;
			_walkSpeed = Mathf.Max(0.5f, walkSpeed);
			_groundOffsetY = groundOffsetY;
			_mainCamera = Camera.main;

			_visualRoot = transform.Find("Body") ?? transform;
			_animator = GetComponentInChildren<Animator>();
			if (_visualRoot != null)
			{
				_carryPoint = FindChildRecursive(_visualRoot, "CarryPoint");
				_hasCustomCarryPoint = _carryPoint != null;
			}

			// Interaction trigger collider so PlayerCarryInteractor detects the driver reliably
			BoxCollider col = GetComponent<BoxCollider>();
			if (col == null)
			{
				col = gameObject.AddComponent<BoxCollider>();
			}
			col.isTrigger = true;
			col.center = new Vector3(0f, 0.9f, 0f);
			col.size = new Vector3(1.25f, 1.9f, 1.25f);

			if (_menuText != null && _order != null && _order.Recipe != null)
			{
				_menuText.text = $"{_order.Recipe.DisplayName}";
			}
			if (_overheadCanvas != null)
			{
				_overheadCanvas.gameObject.SetActive(false);
			}

			State = OjolDriverState.WalkingToPickup;
			BlobShadowFollower.AttachIfMissing(transform, 0.94f, 0.025f);
			UpdateAnimator();
			if (_animator != null && _animator.runtimeAnimatorController != null)
			{
				AnimatorStateInfo st = _animator.GetCurrentAnimatorStateInfo(0);
				if (st.fullPathHash != 0) _animator.Play(st.fullPathHash, 0, Random.Range(0f, 1f));
			}
		}

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (State != OjolDriverState.WaitingForDish || _order == null || _order.Recipe == null)
			{
				return false;
			}
			if (player == null || !player.HasItem)
			{
				return false;
			}

			KitchenItemInstance held = player.HeldItem;
			return held != null && held.State == KitchenItemState.Cooked && held.Recipe == _order.Recipe;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			return _order != null && _order.Recipe != null
				? $"SERAHKAN OJOL\n{_order.Recipe.DisplayName}"
				: "SERAHKAN OJOL";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			KitchenItemInstance dish = player.TakeHeldItem();
			if (dish == null)
			{
				return;
			}

			player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.0f);
			WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
			SpawnCarriedDishVisual(dish);

			if (_overheadCanvas != null)
			{
				_happyBubbleTimer = 2.0f;
				if (_menuText != null) _menuText.text = "Makasih bang!\nGas antar!";
				if (_timerFill != null)
				{
					_timerFill.fillAmount = 1f;
					_timerFill.color = new Color32(46, 158, 91, 255);
				}
				_overheadCanvas.gameObject.SetActive(true);
			}

			State = OjolDriverState.LeavingWithDish;
			UpdateAnimator();
			_manager?.CompleteOrder(_order, this, dish);
		}

		public void SetHighlighted(bool highlighted)
		{
			// Optional gentle scale hint on overhead bubble when player is close with matching dish
			if (_overheadCanvas != null && _overheadCanvas.gameObject.activeSelf)
			{
				float baseScale = 0.011f;
				_overheadCanvas.localScale = Vector3.one * (highlighted ? baseScale * 1.12f : baseScale);
			}
		}

		public void CancelAndLeave()
		{
			if (State == OjolDriverState.LeavingWithDish || State == OjolDriverState.LeavingEmpty)
			{
				return;
			}

			_happyBubbleTimer = 0f;
			if (_overheadCanvas != null)
			{
				_overheadCanvas.gameObject.SetActive(false);
			}

			State = OjolDriverState.LeavingEmpty;
			UpdateAnimator();
		}

		private void Update()
		{
			float dt = Time.deltaTime;
			ApplyGroundOffset();

			if (_happyBubbleTimer > 0f)
			{
				_happyBubbleTimer -= dt;
				if (_happyBubbleTimer <= 0f && _overheadCanvas != null)
				{
					_overheadCanvas.gameObject.SetActive(false);
				}
			}

			switch (State)
			{
				case OjolDriverState.WalkingToPickup:
					if (MoveTowards(_pickupPoint, dt))
					{
						if (_isCounterPickupMode && _pickupCounter != null)
						{
							KitchenItemInstance dish = _pickupCounter.ReleaseSlot(_counterSlotIndex, _order);
							if (dish == null) dish = _order?.ReadyDish;
							SpawnCarriedDishVisual(dish);
							if (_overheadCanvas != null)
							{
								_happyBubbleTimer = 2.0f;
								if (_menuText != null) _menuText.text = "Makasih bang!";
								_overheadCanvas.gameObject.SetActive(true);
							}
							State = OjolDriverState.LeavingWithDish;
							UpdateAnimator();
							_manager?.CompleteOrder(_order, this, dish);
						}
						else
						{
							State = OjolDriverState.WaitingForDish;
							if (_overheadCanvas != null) _overheadCanvas.gameObject.SetActive(true);
							UpdateAnimator();
						}
					}
					break;

				case OjolDriverState.WaitingForDish:
					if (_pickupPoint != null)
					{
						FaceDirection(_pickupPoint.forward, dt);
					}
					UpdateTimerBar();
					break;

				case OjolDriverState.LeavingWithDish:
					UpdateCarriedDishTransform();
					if (MoveTowards(_exitPoint, dt))
					{
						Destroy(gameObject);
					}
					break;

				case OjolDriverState.LeavingEmpty:
					if (MoveTowards(_exitPoint, dt))
					{
						Destroy(gameObject);
					}
					break;
			}
		}

		private void LateUpdate()
		{
			if (_overheadCanvas == null || !_overheadCanvas.gameObject.activeSelf)
			{
				return;
			}

			if (_mainCamera == null || !_mainCamera.isActiveAndEnabled)
			{
				_mainCamera = Camera.main;
			}

			if (_mainCamera != null)
			{
				_overheadCanvas.rotation = _mainCamera.transform.rotation;
			}
		}

		private void UpdateTimerBar()
		{
			if (_timerFill == null || _order == null || _order.MaxTime <= 0.01f)
			{
				return;
			}

			float ratio = Mathf.Clamp01(_order.TimeRemaining / _order.MaxTime);
			_timerFill.fillAmount = ratio;
			_timerFill.color = ratio > 0.45f
				? new Color32(46, 158, 91, 255)
				: (ratio > 0.22f ? new Color32(227, 155, 59, 255) : new Color32(201, 74, 56, 255));
		}

		private bool MoveTowards(Transform target, float dt)
		{
			if (target == null) return true;

			Vector3 dest = new Vector3(target.position.x, transform.position.y, target.position.z);
			Vector3 delta = dest - transform.position;
			float dist = delta.magnitude;
			float arriveDist = Mathf.Max(0.12f, _walkSpeed * dt);

			if (dist <= arriveDist)
			{
				transform.position = dest;
				return true;
			}

			Vector3 dir = delta / dist;
			transform.position = Vector3.MoveTowards(transform.position, dest, _walkSpeed * dt);
			FaceDirection(dir, dt);
			return false;
		}

		private void FaceDirection(Vector3 dir, float dt)
		{
			dir.y = 0f;
			if (dir.sqrMagnitude < 0.001f) return;
			Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
			transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 540f * dt);
		}

		private void ApplyGroundOffset()
		{
			if (_visualRoot != null && _visualRoot != transform)
			{
				Vector3 p = _visualRoot.localPosition;
				p.y = _groundOffsetY;
				_visualRoot.localPosition = p;
			}
		}

		private void UpdateAnimator()
		{
			if (_animator == null) return;
			bool walking = State == OjolDriverState.WalkingToPickup
				|| State == OjolDriverState.LeavingWithDish
				|| State == OjolDriverState.LeavingEmpty;
			bool carrying = State == OjolDriverState.LeavingWithDish;

			if (HasParam(_animator, IsWalkingHash)) _animator.SetBool(IsWalkingHash, walking);
			if (HasParam(_animator, IsCarryingHash)) _animator.SetBool(IsCarryingHash, carrying);
		}

		private static bool HasParam(Animator anim, int hash)
		{
			if (anim == null || anim.runtimeAnimatorController == null) return false;
			AnimatorControllerParameter[] pars = anim.parameters;
			for (int i = 0; i < pars.Length; i++)
			{
				if (pars[i].nameHash == hash) return true;
			}
			return false;
		}

		private void SpawnCarriedDishVisual(KitchenItemInstance dish)
		{
			if (_carriedDishVisual != null)
			{
				Destroy(_carriedDishVisual);
				_carriedDishVisual = null;
			}

			Transform parent = _hasCustomCarryPoint && _carryPoint != null ? _carryPoint : transform;
			GameObject prefab = dish != null && dish.Recipe != null ? dish.Recipe.CookedDishPrefab : null;
			if (prefab != null)
			{
				_carriedDishVisual = Instantiate(prefab, parent);
				_carriedDishVisual.name = "OjolCarriedDish";
				Collider[] cols = _carriedDishVisual.GetComponentsInChildren<Collider>(true);
				for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
			}
			else
			{
				_carriedDishVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
				_carriedDishVisual.name = "OjolCarriedDishFallback";
				_carriedDishVisual.transform.SetParent(parent, false);
				Collider c = _carriedDishVisual.GetComponent<Collider>();
				if (c != null) Destroy(c);
				Renderer r = _carriedDishVisual.GetComponent<Renderer>();
				if (r != null) r.material.color = new Color32(79, 138, 91, 255);
				_carriedDishVisual.transform.localScale = new Vector3(0.32f, 0.20f, 0.32f);
			}

			UpdateCarriedDishTransform();
		}

		private void UpdateCarriedDishTransform()
		{
			if (_carriedDishVisual == null) return;
			_carriedDishVisual.transform.localPosition = _hasCustomCarryPoint ? Vector3.zero : _carryLocalOffset;
			_carriedDishVisual.transform.localRotation = Quaternion.identity;
			if (_carriedDishVisual.name != "OjolCarriedDishFallback")
			{
				_carriedDishVisual.transform.localScale = Vector3.one * _carryItemScale;
			}
		}

		private static Transform FindChildRecursive(Transform root, string name)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (string.Equals(child.name, name, System.StringComparison.OrdinalIgnoreCase))
				{
					return child;
				}
				Transform nested = FindChildRecursive(child, name);
				if (nested != null) return nested;
			}
			return null;
		}
	}
}
