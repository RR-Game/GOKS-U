using IsometricMobile.Kitchen;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IsometricMobile
{
	/// <summary>
	/// 3D isometric character controller built on Unity's CharacterController.
	/// Reads touch input from MobileVirtualJoystick and supports keyboard/gamepad fallback in the Editor.
	/// </summary>
	[RequireComponent(typeof(CharacterController))]
	public class IsometricCharacterController : MonoBehaviour
	{
		[Header("References")]
		[SerializeField] private MobileVirtualJoystick virtualJoystick;
		[SerializeField] private Transform cameraTransform;
		[SerializeField] private Animator animator;

		[Header("Movement")]
		[SerializeField, Min(0.1f)] private float moveSpeed = 6.5f;
		[SerializeField, Min(1f)] private float acceleration = 22f;
		[SerializeField, Min(1f)] private float deceleration = 28f;
		[SerializeField, Min(1f)] private float rotationSpeed = 1080f;

		[Header("Jump & Gravity")]
		[SerializeField, Min(0.1f)] private float jumpHeight = 1.6f;
		[SerializeField] private float gravity = -24f;
		[SerializeField] private float groundedStickForce = -2f;

		[Header("Animation")]
		[SerializeField] private string isWalkingParam = "IsWalking";
		[SerializeField] private string isCarryingParam = "IsCarrying";
		[SerializeField] private string isCookingParam = "IsCooking";
		[SerializeField] private string speedParam = "Speed";
		[SerializeField, Range(0.01f, 0.5f)] private float walkThreshold = 0.08f;
		[SerializeField, Min(0f)] private float animDampTime = 0.08f;

		[Header("Audio")]
		[SerializeField, Min(0.1f)] private float footstepInterval = 0.36f;
		[SerializeField, Range(0f, 1f)] private float footstepVolume = 0.16f;

		private PlayerCarryInteractor _carryInteractor;
		private float _footstepTimer;
		private int _isCarryingHash;
		private int _isCookingHash;
		private bool _hasIsCarryingParam;
		private bool _hasIsCookingParam;
		private Transform _cookingLookTarget;

		/// <summary>True saat player sedang memasak di kompor dan geraknya dikunci.</summary>
		public bool IsCooking { get; private set; }

		/// <summary>Dipanggil oleh WokCookingStation untuk mengunci/melepas gerak player saat memasak.</summary>
		public void SetCookingLock(bool cooking, Transform lookTarget = null)
		{
			IsCooking = cooking;
			_cookingLookTarget = cooking ? lookTarget : null;

			if (cooking)
			{
				_horizontalVelocity = Vector3.zero;
			}
		}

		private CharacterController _controller;
		private Vector3 _horizontalVelocity;
		private float _verticalVelocity;

		private int _isWalkingHash;
		private int _speedHash;
		private bool _hasIsWalkingParam;
		private bool _hasSpeedParam;

		/// <summary>Multiplier applied to walk speed by player needs such as exhaustion.</summary>
		public float SpeedMultiplier { get; set; } = 1f;

		/// <summary>Current normalized horizontal movement speed [0, 1] for driving animations.</summary>
		public float NormalizedSpeed => Mathf.Clamp01(_horizontalVelocity.magnitude / Mathf.Max(0.1f, moveSpeed));

		/// <summary>True when the CharacterController is resting on ground.</summary>
		public bool IsGrounded => _controller != null && _controller.isGrounded;

		private void Awake()
		{
			_controller = GetComponent<CharacterController>();
			_carryInteractor = GetComponent<PlayerCarryInteractor>();
			if (cameraTransform == null && Camera.main != null)
			{
				cameraTransform = Camera.main.transform;
			}

			if (animator == null)
			{
				animator = GetComponentInChildren<Animator>();
			}

			CacheAnimatorParameters();
			IsometricMobile.Kitchen.BlobShadowFollower.AttachIfMissing(transform, 0.98f, 0.025f);
		}

		private void Update()
		{
			float dt = Time.deltaTime;

			if (IsCooking)
			{
				_horizontalVelocity = Vector3.zero;
				UpdateVerticalMovement(dt);

				if (_cookingLookTarget != null)
				{
					Vector3 toStove = _cookingLookTarget.position - transform.position;
					RotateTowardDirection(toStove, dt);
				}

				_controller.Move(Vector3.up * _verticalVelocity * dt);
				UpdateAnimation(dt);
				return;
			}

			Vector2 rawInput = ReadCombinedInput();
			HandleEditorActionShortcuts();

			Vector3 moveDirection = ToIsometricWorldDirection(rawInput);

			UpdateHorizontalMovement(moveDirection, dt);
			UpdateVerticalMovement(dt);
			RotateTowardDirection(moveDirection, dt);

			Vector3 totalVelocity = _horizontalVelocity + Vector3.up * _verticalVelocity;
			_controller.Move(totalVelocity * dt);

			UpdateFootstepAudio(dt);
			UpdateAnimation(dt);
		}

		private void UpdateFootstepAudio(float dt)
		{
			if (IsGrounded && !IsCooking && NormalizedSpeed > 0.25f)
			{
				_footstepTimer -= dt;
				if (_footstepTimer <= 0f)
				{
					_footstepTimer = footstepInterval;
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.footstepSoft, footstepVolume);
				}
			}
			else if (_footstepTimer > 0.08f)
			{
				_footstepTimer = 0.08f;
			}
		}
		/// <summary>Assigns scene references programmatically (used by editor setup tools).</summary>
		public void ConfigureReferences(MobileVirtualJoystick joystick, Transform camTransform)
		{
			virtualJoystick = joystick;
			cameraTransform = camTransform;
		}

		/// <summary>Triggers a jump if the character is currently grounded. Wire to a mobile UI button.</summary>
		public void TriggerJump()
		{
			if (_controller != null && _controller.isGrounded)
			{
				_verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
			}
		}

		private void CacheAnimatorParameters()
		{
			_isWalkingHash = Animator.StringToHash(isWalkingParam);
			_isCarryingHash = Animator.StringToHash(isCarryingParam);
			_isCookingHash = Animator.StringToHash(isCookingParam);
			_speedHash = Animator.StringToHash(speedParam);

			_hasIsWalkingParam = false;
			_hasIsCarryingParam = false;
			_hasIsCookingParam = false;
			_hasSpeedParam = false;

			if (animator == null || animator.runtimeAnimatorController == null)
			{
				return;
			}

			foreach (AnimatorControllerParameter param in animator.parameters)
			{
				if (param.nameHash == _isWalkingHash && param.type == AnimatorControllerParameterType.Bool)
					_hasIsWalkingParam = true;
				else if (param.nameHash == _isCarryingHash && param.type == AnimatorControllerParameterType.Bool)
					_hasIsCarryingParam = true;
				else if (param.nameHash == _isCookingHash && param.type == AnimatorControllerParameterType.Bool)
					_hasIsCookingParam = true;
				else if (param.nameHash == _speedHash && param.type == AnimatorControllerParameterType.Float)
					_hasSpeedParam = true;
			}
		}

		private void UpdateAnimation(float dt)
		{
			if (animator == null || !animator.isActiveAndEnabled)
			{
				return;
			}

			float speed = IsCooking ? 0f : NormalizedSpeed;
			bool isWalking = !IsCooking && speed > walkThreshold;
			bool isCarrying = !IsCooking && _carryInteractor != null && _carryInteractor.HasItem;

			if (_hasIsWalkingParam) animator.SetBool(_isWalkingHash, isWalking);
			if (_hasIsCarryingParam) animator.SetBool(_isCarryingHash, isCarrying);
			if (_hasIsCookingParam) animator.SetBool(_isCookingHash, IsCooking);
			if (_hasSpeedParam) animator.SetFloat(_speedHash, speed, animDampTime, dt);
		}

		private Vector2 ReadCombinedInput()
		{
			if (IsometricMobile.Kitchen.CozyDialogueUI.IsDialogueOpen)
			{
				return Vector2.zero;
			}

			Vector2 input = virtualJoystick != null ? virtualJoystick.InputVector : Vector2.zero;

#if ENABLE_INPUT_SYSTEM
			if (Keyboard.current != null)
			{
				Vector2 keyInput = Vector2.zero;
				if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) keyInput.x -= 1f;
				if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) keyInput.x += 1f;
				if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) keyInput.y -= 1f;
				if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) keyInput.y += 1f;

				if (keyInput.sqrMagnitude > input.sqrMagnitude)
				{
					input = keyInput;
				}
			}

			if (Gamepad.current != null)
			{
				Vector2 stick = Gamepad.current.leftStick.ReadValue();
				if (stick.sqrMagnitude > input.sqrMagnitude)
				{
					input = stick;
				}
			}
#elif ENABLE_LEGACY_INPUT_MANAGER
			Vector2 legacyInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
			if (legacyInput.sqrMagnitude > input.sqrMagnitude)
			{
			input = legacyInput;
			}
#endif

			if (input.sqrMagnitude > 1f)
			{
				input.Normalize();
			}

			return input;
		}

		private void HandleEditorActionShortcuts()
		{
#if ENABLE_INPUT_SYSTEM
			if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
			{
				TriggerJump();
			}
#elif ENABLE_LEGACY_INPUT_MANAGER
			if (Input.GetKeyDown(KeyCode.Space))
			{
			TriggerJump();
			}
#endif
		}

		private Vector3 ToIsometricWorldDirection(Vector2 input)
		{
			if (input.sqrMagnitude < 0.0001f)
			{
				return Vector3.zero;
			}

			if (cameraTransform == null)
			{
				// Fallback to standard 45-degree isometric axes when no camera is assigned.
				Quaternion isoYaw = Quaternion.Euler(0f, 45f, 0f);
				return isoYaw * new Vector3(input.x, 0f, input.y);
			}

			Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
			Vector3 camRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;

			return camForward * input.y + camRight * input.x;
		}

		private void UpdateHorizontalMovement(Vector3 moveDirection, float dt)
		{
			Vector3 targetVelocity = moveDirection * moveSpeed * Mathf.Clamp(SpeedMultiplier, 0.1f, 1f);
			float rate = moveDirection.sqrMagnitude > 0.001f ? acceleration : deceleration;
			_horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, rate * dt);
		}

		private void UpdateVerticalMovement(float dt)
		{
			if (_controller.isGrounded && _verticalVelocity < 0f)
			{
				_verticalVelocity = groundedStickForce;
			}

			_verticalVelocity += gravity * dt;
		}

		private void RotateTowardDirection(Vector3 direction, float dt)
		{
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.001f)
			{
				return;
			}

			Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
			transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * dt);
		}
	}
}