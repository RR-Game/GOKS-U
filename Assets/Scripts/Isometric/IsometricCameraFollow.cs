using UnityEngine;

namespace IsometricMobile
{
    /// <summary>
    /// Smooth 3D isometric follow camera supporting both orthographic and narrow-FOV perspective modes.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsometricCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);

        [Header("Isometric Rig")]
        [SerializeField, Range(15f, 75f)] private float pitchAngle = 35.264f;
        [SerializeField, Range(-180f, 180f)] private float yawAngle = 45f;
        [SerializeField, Min(4f)] private float followDistance = 16f;
        [SerializeField, Min(0f)] private float smoothTime = 0.14f;

        [Header("Projection")]
        [SerializeField] private bool useOrthographic = false;
        [SerializeField, Min(2f)] private float orthographicSize = 6.5f;
        [SerializeField, Range(15f, 60f)] private float perspectiveFov = 32f;

        private Camera _camera;
        private Vector3 _followVelocity;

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
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = CalculateDesiredPosition(target.position + targetOffset);
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _followVelocity, smoothTime);
            transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
        }

        /// <summary>Assigns follow target and snaps camera immediately.</summary>
        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
            ApplyCameraProjection();
            SnapToTarget();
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
                _camera.orthographicSize = orthographicSize;
            }
            else
            {
                _camera.fieldOfView = perspectiveFov;
            }
        }

        private void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
            transform.position = CalculateDesiredPosition(target.position + targetOffset);
        }

        private Vector3 CalculateDesiredPosition(Vector3 focusPoint)
        {
            Quaternion rigRotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
            return focusPoint - (rigRotation * Vector3.forward) * followDistance;
        }
    }
}
