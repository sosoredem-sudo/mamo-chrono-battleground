using MAMO.CameraSystem;
using MAMO.Combat;
using UnityEngine;

namespace MAMO.Player
{
    /// <summary>
    /// Mobile-first Third Person Character Controller supporting virtual joystick,
    /// camera-relative movement, aim facing, jump, gravity, and PC editor keyboard fallback.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        [SerializeField] private float moveSpeed = 6.8f;
        [SerializeField] private float aimMoveSpeed = 4.4f;
        [SerializeField] private float rotationSpeed = 14f;
        [SerializeField] private float jumpHeight = 1.45f;
        [SerializeField] private float gravity = -21f;

        [Header("References")]
        [SerializeField] private SmoothFollowCamera followCamera;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private DamageableActor damageableActor;
        [SerializeField] private MamoCharacterVisualAdapter visualAdapter;

        public Vector2 MoveInput { get; set; }
        public bool IsGrounded => _controller != null && _controller.isGrounded;

        private CharacterController _controller;
        private float _verticalVelocity;
        private bool _jumpQueued;
        private Vector3 _spawnPosition;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
            if (damageableActor == null) damageableActor = GetComponent<DamageableActor>();
            if (visualAdapter == null) visualAdapter = GetComponent<MamoCharacterVisualAdapter>();
            _spawnPosition = transform.position;
        }

        public void SetCamera(SmoothFollowCamera cam)
        {
            followCamera = cam;
        }

        public void QueueJump()
        {
            _jumpQueued = true;
        }

        public void ResetToSpawn(Vector3 spawnPos)
        {
            _spawnPosition = spawnPos;
            _verticalVelocity = 0f;
            _jumpQueued = false;
            MoveInput = Vector2.zero;

            if (_controller != null) _controller.enabled = false;
            transform.position = spawnPos;
            if (_controller != null) _controller.enabled = true;
        }

        private void Update()
        {
            if (damageableActor != null && !damageableActor.IsAlive) return;
            if (Time.timeScale <= 0f) return;

            if (followCamera == null && UnityEngine.Camera.main != null)
            {
                followCamera = UnityEngine.Camera.main.GetComponent<SmoothFollowCamera>();
            }

            Vector2 input = MoveInput;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (input.sqrMagnitude < 0.001f)
            {
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                if (Input.GetButtonDown("Jump")) _jumpQueued = true;
            }
#endif
            input = Vector2.ClampMagnitude(input, 1f);

            float camYaw = followCamera != null ? followCamera.Yaw : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 moveDir = yawRot * new Vector3(input.x, 0f, input.y);

            bool isAiming = weaponController != null && (weaponController.IsAiming || weaponController.IsFiringInputHeld);
            float activeSpeed = isAiming ? aimMoveSpeed : moveSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            if (_jumpQueued)
            {
                _jumpQueued = false;
                if (_controller.isGrounded)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * activeSpeed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            // Rotate toward camera yaw when aiming/firing, or toward movement direction otherwise.
            if (isAiming || moveDir.sqrMagnitude > 0.01f)
            {
                float targetYaw = isAiming
                    ? camYaw
                    : Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
                Quaternion targetRot = Quaternion.Euler(0f, targetYaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            if (weaponController != null)
            {
                weaponController.IsMoving = input.sqrMagnitude > 0.05f;
            }

            if (visualAdapter != null)
            {
                visualAdapter.UpdateLocomotion(input.magnitude, _controller.isGrounded, isAiming);
            }
        }
    }
}
