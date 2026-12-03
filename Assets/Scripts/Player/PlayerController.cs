using Farm3D.Core;
using Farm3D.UI;
using UnityEngine;

namespace Farm3D.Player
{
    /// <summary>
    /// Simple third-person controller for the Stage 1 capsule.
    /// Movement is relative to the camera yaw.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float _walkSpeed = 5f;
        [SerializeField] private float _runSpeed = 8f;
        [SerializeField] private float _turnSpeed = 12f;
        [SerializeField] private float _gravity = -20f;

        private CharacterController _controller;
        private CameraRig _cameraRig;
        private float _verticalVelocity;

        /// <summary>Actual horizontal speed after collision, used by the farmer animator.</summary>
        public float PlanarSpeed { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        public void Initialize(CameraRig cameraRig)
        {
            _cameraRig = cameraRig;
        }

        private void Update()
        {
            if (UIManager.IsModalOpen)
            {
                PlanarSpeed = 0f;
                return;
            }

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);

            float yaw = _cameraRig != null ? _cameraRig.Yaw : 0f;
            Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 forward = yawRotation * Vector3.forward;
            Vector3 right = yawRotation * Vector3.right;
            Vector3 move = forward * input.y + right * input.x;

            float speed = Input.GetKey(KeyCode.LeftShift) ? _runSpeed : _walkSpeed;

            if (move.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += _gravity * Time.deltaTime;
            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            Vector3 planar = _controller.velocity;
            planar.y = 0f;
            PlanarSpeed = planar.magnitude;
        }
    }
}
