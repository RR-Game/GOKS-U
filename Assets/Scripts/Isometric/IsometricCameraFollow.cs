using UnityEngine;

namespace IsometricMobile
{
	/// <summary>
	/// Smooth 3D isometric camera supporting both follow mode (outdoor / large interior)
	/// and static/still mode (small interior like Kios & Warung Kelontong).
	/// </summary>
	[RequireComponent(typeof(Camera))]
	public class IsometricCameraFollow : MonoBehaviour
	{
		[Header("Follow Mode")]
		[Tooltip("Matikan di interior kecil (Kios, Warung Kelontong) agar kamera diam (still). Nyalakan di Kota atau interior luas.")]
		[SerializeField] private bool followTarget = true;
		[Tooltip("Jika dimatikan, skrip lain (seperti TownHudBootstrap) tidak akan otomatis mengisi Target saat Start.")]
		[SerializeField] private bool allowAutoAssignTarget = true;

		[Header("Target")]
		[SerializeField] private Transform target;
		[SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);

		[Header("Isometric Rig")]
		[SerializeField, Range(15f, 75f)] private float pitchAngle = 35.264f;
		[SerializeField, Range(-180f, 180f)] private float yawAngle = 45f;
		[SerializeField, Min(4f)] private float followDistance = 16f;
		[SerializeField, Min(0f)] private float smoothTime = 0.14f;

		[Header("Projection")]
		[SerializeField] private bool useOrthographic = true;
		[SerializeField, Min(2f)] private float orthographicSize = 6.5f;
		[SerializeField, Range(15f, 60f)] private float perspectiveFov = 32f;

		private Camera _camera;
		private Vector3 _followVelocity;
		private float _zoomMultiplier = 1f;

		public bool IsFollowingTarget => followTarget;
		public bool AllowAutoAssignTarget => allowAutoAssignTarget;
		public float PitchAngle => pitchAngle;
		public float YawAngle => yawAngle;
		public float OrthographicSize => orthographicSize;

		/// <summary>Snaps the camera straight-on to a fixed focus point (useful for PlateUp! room framing).</summary>
		public void SnapToFocusPoint(Vector3 focusPoint)
		{
			ApplyCameraProjection();
			transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
			transform.position = CalculateDesiredPosition(focusPoint);
		}

		private void Awake()
		{
			_camera = GetComponent<Camera>();
			ApplyCameraProjection();
		}

		private void OnValidate()
		{
			if (_camera == null)
			{
				_camera = GetComponent<Camera>();
			}

			ApplyCameraProjection();
			if (followTarget && target != null)
			{
				SnapToTarget();
			}
		}

		private void LateUpdate()
		{
			if (!followTarget || target == null)
			{
				return;
			}

			Vector3 desiredPosition = CalculateDesiredPosition(target.position + targetOffset);
			transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _followVelocity, smoothTime);
			transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
		}

		/// <summary>Dipanggil oleh skrip otomatis (seperti TownHudBootstrap). Menghormati setting followTarget & allowAutoAssignTarget.</summary>
		public void TryAutoSetTarget(Transform followTargetTransform)
		{
			if (!followTarget || !allowAutoAssignTarget)
			{
				return;
			}

			SetTarget(followTargetTransform);
		}

		/// <summary>Assigns follow target manually and snaps camera immediately if followTarget is enabled.</summary>
		public void SetTarget(Transform followTargetTransform)
		{
			target = followTargetTransform;
			ApplyCameraProjection();
			if (followTarget && target != null)
			{
				SnapToTarget();
			}
		}

		/// <summary>Mengaktifkan atau mematikan mode follow saat runtime.</summary>
		public void SetFollowEnabled(bool enabled, bool snapImmediately = false)
		{
			followTarget = enabled;
			if (followTarget && snapImmediately && target != null)
			{
				SnapToTarget();
			}
		}

		/// <summary>Applies orthographic or perspective projection settings to the Camera component.</summary>
		public void ApplyCameraProjection()
		{
			if (_camera == null)
			{
				return;
			}

			_camera.orthographic = useOrthographic;
			if (useOrthographic)
			{
				_camera.orthographicSize = orthographicSize * _zoomMultiplier;
			}
			else
			{
				_camera.fieldOfView = perspectiveFov;
			}
		}

		public void SetEditModeZoom(bool active, float multiplier = 1.35f)
		{
			_zoomMultiplier = active ? Mathf.Max(1f, multiplier) : 1f;
			if (_camera != null && useOrthographic)
			{
				_camera.orthographicSize = orthographicSize * _zoomMultiplier;
			}
		}

		private void SnapToTarget()
		{
			if (!followTarget || target == null)
			{
				return;
			}

			transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
			transform.position = CalculateDesiredPosition(target.position + targetOffset);
		}

		private Vector3 CalculateDesiredPosition(Vector3 focusPoint)
		{
			Quaternion rigRotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
			return focusPoint - (rigRotation * Vector3.forward) * (followDistance * _zoomMultiplier);
		}
	}
}