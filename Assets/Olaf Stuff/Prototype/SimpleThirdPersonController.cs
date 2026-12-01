using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn2Talk.Prototype
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SimpleThirdPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform movementCamera;

        [Header("Movement")]
        [SerializeField, Min(0)] private float moveForce = 30f;
        [SerializeField, Min(0)] private float airMoveForce = 15f;
        [SerializeField, Min(0)] private float maxSpeed = 5f;
        [SerializeField, Min(0)] private float turnSpeed = 12f;

        [Header("Jump")]
        [SerializeField, Min(0)] private float jumpForce = 7f;
        [SerializeField] public bool canDoubleJump = true;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField, Min(0)] private float groundCheckRadius = 0.2f;
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private float groundResetDelay = 0.15f;

        private float lastJumpTime;

        private Rigidbody body;

        private Vector2 movementInput;
        private bool isGrounded;
        private int jumpsRemaining;

        public void Configure(Transform cameraTransform)
        {
            movementCamera = cameraTransform;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();

            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            ResetJumps();
        }

        private void Update()
        {
            ReadInput();
        }

        private void FixedUpdate()
        {
            CheckGrounded();
            HandleMovement();
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;

            movementInput = Vector2.zero;

            if (keyboard == null)
                return;

            movementInput.x =
                (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);

            movementInput.y =
                (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);

            movementInput = Vector2.ClampMagnitude(movementInput, 1);

            if (keyboard.spaceKey.wasPressedThisFrame)
                Jump();
        }

        private void CheckGrounded()
        {
            if (groundCheck != null)
            {
                isGrounded = Physics.CheckSphere(
                    groundCheck.position,
                    groundCheckRadius,
                    groundLayers,
                    QueryTriggerInteraction.Ignore
                );
            }
            else
            {
                isGrounded = Physics.Raycast(
                    transform.position + Vector3.up * 0.1f,
                    Vector3.down,
                    0.3f,
                    groundLayers,
                    QueryTriggerInteraction.Ignore
                );
            }

            if (isGrounded &&
                body.linearVelocity.y <= 0.1f &&
                Time.time - lastJumpTime > groundResetDelay)
            {
                ResetJumps();
            }
        }

        private void ResetJumps()
        {
            if (!canDoubleJump) {
                jumpsRemaining = 1; 
            }
            else {
                jumpsRemaining = 2;
            }
        }

        private void HandleMovement()
        {
            Vector3 forward = movementCamera != null
                ? movementCamera.forward
                : Vector3.forward;

            forward.y = 0;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward);

            Vector3 direction =
                forward * movementInput.y +
                right * movementInput.x;

            direction = Vector3.ClampMagnitude(direction, 1);

            Vector3 horizontalVelocity = new Vector3(
                body.linearVelocity.x,
                0,
                body.linearVelocity.z
            );

            float currentMoveForce = isGrounded
                ? moveForce
                : airMoveForce;

            if (horizontalVelocity.magnitude < maxSpeed ||
                Vector3.Dot(horizontalVelocity, direction) < 0)
            {
                body.AddForce(
                    direction * currentMoveForce,
                    ForceMode.Acceleration
                );
            }
        }

        private void Jump()
        {
            if (jumpsRemaining <= 0)
                return;

            jumpsRemaining--;
            lastJumpTime = Time.time;

            Vector3 velocity = body.linearVelocity;
            velocity.y = 0;
            body.linearVelocity = velocity;

            body.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }
    }
}