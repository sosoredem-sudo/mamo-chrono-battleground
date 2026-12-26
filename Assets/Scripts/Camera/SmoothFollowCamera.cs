using MAMO.Save;
using UnityEngine;

namespace MAMO.CameraSystem
{
    /// <summary>
    /// Smooth over-the-shoulder Third Person Shooter follow camera with touch drag orbit,
    /// ADS zoom, wall-collision spherecast avoidance, and subtle recoil kick.
    /// </summary>
    public sealed class SmoothFollowCamera : MonoBehaviour
    {
        [Header("Target & Offsets")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 normalOffset = new Vector3(0.85f, 1.85f, -4.4f);
        [SerializeField] private Vector3 aimOffset = new Vector3(0.72f, 1.65f, -2.5f);
        [SerializeField] private float normalFov = 62f;
        [SerializeField] private float aimFov = 46f;

        [Header("Smoothing & Limits")]
        [SerializeField] private float positionSmoothSpeed = 14f;
        [SerializeField] private float minPitch = -32f;
        [SerializeField] private float maxPitch = 58f;
        [SerializeField] private float touchSensitivity = 0.24f;
        [SerializeField] private float collisionRadius = 0.26f;
        [SerializeField] private LayerMask collisionMask = ~0;

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public bool IsAiming { get; set; }

        private UnityEngine.Camera _cam;
        private float _yaw;
        private float _pitch = 12f;
        private float _recoilPitch;
        private Vector3 _currentOffset;
        private Vector3 _smoothedPivot;

        private void Awake()
        {
            _cam = GetComponent<UnityEngine.Camera>();
            _currentOffset = normalOffset;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
                _smoothedPivot = target.position;
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
                _smoothedPivot = target.position;
            }
        }

        public void AddLookDelta(Vector2 pixelDelta)
        {
            float savedSens = LocalSaveSystem.Current.aimSensitivity;
            float invert = LocalSaveSystem.Current.invertY ? 1f : -1f;
            float scale = touchSensitivity * savedSens * (IsAiming ? 0.65f : 1f);

            _yaw += pixelDelta.x * scale;
            _pitch = Mathf.Clamp(_pitch + pixelDelta.y * scale * invert, minPitch, maxPitch);
        }

        public void AddRecoilKick(float kickDegrees)
        {
            _recoilPitch = Mathf.Clamp(_recoilPitch + kickDegrees, 0f, 3.5f);
        }

        private void LateUpdate()
        {
            if (target == null) return;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButton(1))
            {
                AddLookDelta(new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f));
            }
#endif

            _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, Time.deltaTime * 11f);
            Vector3 desiredOffset = IsAiming ? aimOffset : normalOffset;
            _currentOffset = Vector3.Lerp(_currentOffset, desiredOffset, Time.deltaTime * 10f);

            if (_cam != null)
            {
                float targetFov = IsAiming ? aimFov : normalFov;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 10f);
            }

            _smoothedPivot = Vector3.Lerp(_smoothedPivot, target.position, Time.deltaTime * positionSmoothSpeed);
            Quaternion orbit = Quaternion.Euler(_pitch - _recoilPitch, _yaw, 0f);
            Vector3 focusPoint = _smoothedPivot + new Vector3(0f, _currentOffset.y, 0f) + orbit * new Vector3(_currentOffset.x, 0f, 0f);
            Vector3 desiredCamPos = focusPoint + orbit * new Vector3(0f, 0f, _currentOffset.z);

            Vector3 dir = desiredCamPos - focusPoint;
            float maxDist = dir.magnitude;
            if (maxDist > 0.05f &&
                Physics.SphereCast(focusPoint, collisionRadius, dir.normalized, out RaycastHit hit, maxDist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(target))
                {
                    desiredCamPos = focusPoint + dir.normalized * Mathf.Max(0.75f, hit.distance - 0.1f);
                }
            }

            transform.position = desiredCamPos;
            transform.rotation = orbit;
        }
    }
}
