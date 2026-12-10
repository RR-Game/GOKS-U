using UnityEngine;

namespace IsometricMobile.Vehicles
{
    /// <summary>
    /// Controller ringan untuk memutar roda & belok setang/roda depan pada FBX Kendaraan Voxel v4.
    /// Otomatis mendeteksi hierarki Wheel_FL_Steer / Wheel_FL / FrontFork_Steer / Wheel_Front / Wheel_Rear.
    /// </summary>
    public class VehicleWheelRigController : MonoBehaviour
    {
        [Header("Driving Input (Test atau hubungkan ke VehicleController)")]
        [Tooltip("Kecepatan maju/mundur dalam meter/detik")]
        public float currentSpeedMetersPerSec = 0f;

        [Tooltip("Sudut belok (-1 kiri penuh, +1 kanan penuh)")]
        [Range(-1f, 1f)]
        public float steerInput = 0f;

        [Header("Rig Settings")]
        public float maxSteerAngle = 28f;
        public float steerSmoothSpeed = 10f;
        public float wheelRadius = 0.30f;

        [Header("Auto-Detected Rig Nodes (Opsional isi manual)")]
        public Transform[] steerPivots;
        public Transform[] spinningWheels;

        private float _currentSteerAngle;

        private void Reset()
        {
            AutoBindRigNodes();
        }

        private void Awake()
        {
            if ((steerPivots == null || steerPivots.Length == 0) &&
                (spinningWheels == null || spinningWheels.Length == 0))
            {
                AutoBindRigNodes();
            }
        }

        [ContextMenu("Auto-Bind Rig Nodes")]
        public void AutoBindRigNodes()
        {
            var steers = new System.Collections.Generic.List<Transform>();
            var wheels = new System.Collections.Generic.List<Transform>();

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform) continue;
                string n = t.name;
                if (n.EndsWith("_Steer"))
                    steers.Add(t);
                else if (n.StartsWith("Wheel_"))
                    wheels.Add(t);
            }

            steerPivots = steers.ToArray();
            spinningWheels = wheels.ToArray();
        }

        private void Update()
        {
            // 1. Belokkan roda depan / setang motor pada sumbu lokal Y
            float targetAngle = steerInput * maxSteerAngle;
            _currentSteerAngle = Mathf.Lerp(_currentSteerAngle, targetAngle, Time.deltaTime * steerSmoothSpeed);

            if (steerPivots != null)
            {
                for (int i = 0; i < steerPivots.Length; i++)
                {
                    if (steerPivots[i] != null)
                        steerPivots[i].localRotation = Quaternion.Euler(0f, _currentSteerAngle, 0f);
                }
            }

            // 2. Putar semua roda pada sumbu lokal X sesuai kecepatan (depan kendaraan menghadap -Z)
            if (spinningWheels != null && Mathf.Abs(currentSpeedMetersPerSec) > 0.001f)
            {
                float radius = Mathf.Max(0.05f, wheelRadius);
                float angularDegPerSec = -(currentSpeedMetersPerSec / radius) * Mathf.Rad2Deg;
                float deltaRot = angularDegPerSec * Time.deltaTime;

                for (int i = 0; i < spinningWheels.Length; i++)
                {
                    if (spinningWheels[i] != null)
                        spinningWheels[i].Rotate(deltaRot, 0f, 0f, Space.Self);
                }
            }
        }
    }
}
