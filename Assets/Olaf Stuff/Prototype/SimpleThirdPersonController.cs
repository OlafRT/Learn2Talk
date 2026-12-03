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

        [Header("Footsteps")]
        [SerializeField] private AudioSource footstepAudio;
        [SerializeField] private AudioClip[] footstepSounds;
        [SerializeField, Range(0, 1)] private float footstepVolume = 0.6f;
        [SerializeField, Min(0.05f)] private float footstepInterval = 0.4f;
        [SerializeField, Min(0)] private float footstepMinSpeed = 0.2f;

        private float nextFootstepTime;

        [Header("Jump")]
        [SerializeField, Min(0)] private float jumpForce = 7f;
        [SerializeField] public bool canDoubleJump = false;
        [SerializeField, Min(.01f)] private float fartPoseSeconds = .3f;

        [Header("Normal jump sound")]
        [SerializeField] private AudioSource jumpAudio;
        [SerializeField] private AudioClip jumpSound;
        [SerializeField, Range(0, 1)] private float jumpVolume = .8f;

        [Header("Double jump sound")]
        [SerializeField] private AudioSource doubleJumpAudio;
        [SerializeField] private AudioClip doubleJumpSound;
        [SerializeField, Range(0, 1)] private float doubleJumpVolume = .8f;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField, Min(0)] private float groundCheckRadius = 0.2f;
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private float groundResetDelay = 0.15f;

        private float lastJumpTime = float.NegativeInfinity;
        private float fartPoseUntil = float.NegativeInfinity;

        private Rigidbody body;

        private Vector2 movementInput;
        private bool isGrounded;
        private bool airJumpUsed;
        private readonly Collider[] groundHits = new Collider[32];
        private Collider bodyCollider;
        public bool IsGrounded => IsSupported();
        public bool IsFartJumping => Time.time < fartPoseUntil;
        public event System.Action FartJumped;
        public void SetDoubleJumpUnlocked(bool unlocked) { canDoubleJump = unlocked; }

        public void Configure(Transform cameraTransform)
        {
            movementCamera = cameraTransform;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            bodyCollider = GetComponent<CapsuleCollider>();

            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            airJumpUsed = false;
        }

        private void Update()
        {
            ReadInput();
        }
        private void OnDisable() { movementInput = Vector2.zero; }

        private void FixedUpdate()
        {
            CheckGrounded();
            HandleMovement();
            HandleFootsteps();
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
                TryJump();
        }

        private void CheckGrounded()
        {
            isGrounded = IsSupported();
            if (isGrounded) { airJumpUsed = false; fartPoseUntil = float.NegativeInfinity; }
        }
        private bool IsSupported()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (body == null || body.linearVelocity.y > .1f || Time.time - lastJumpTime < groundResetDelay) return false;
            Vector3 point = groundCheck != null ? groundCheck.position : bodyCollider != null ?
                bodyCollider.bounds.center - Vector3.up * (bodyCollider.bounds.extents.y - .1f) : transform.position;
            int count = Physics.OverlapSphereNonAlloc(point, groundCheckRadius, groundHits, groundLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (groundHits[i].attachedRigidbody != body && !groundHits[i].transform.IsChildOf(transform)) return true;
            return false;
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

        private void HandleFootsteps()
        {
            if (!isGrounded || movementInput.sqrMagnitude < 0.01f)
                return;

            Vector3 horizontalVelocity = new Vector3(
                body.linearVelocity.x,
                0,
                body.linearVelocity.z
            );

            if (horizontalVelocity.magnitude < footstepMinSpeed)
                return;

            if (Time.time < nextFootstepTime)
                return;

            if (footstepAudio == null || footstepSounds == null || footstepSounds.Length == 0)
                return;

            AudioClip clip = footstepSounds[
                Random.Range(0, footstepSounds.Length)
            ];

            footstepAudio.PlayOneShot(clip, footstepVolume);

            nextFootstepTime = Time.time + footstepInterval;
        }

        public bool TryJump()
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0) return false;
            CheckGrounded();
            bool fartJump = !isGrounded;
            if (fartJump && (!canDoubleJump || airJumpUsed)) return false;
            if (fartJump) airJumpUsed = true;
            lastJumpTime = Time.time;
            isGrounded = false;

            Vector3 velocity = body.linearVelocity;
            velocity.y = 0;
            body.linearVelocity = velocity;

            body.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );
            if (fartJump)
            {
                fartPoseUntil = Time.time + fartPoseSeconds;
                if (doubleJumpAudio != null && doubleJumpSound != null) doubleJumpAudio.PlayOneShot(doubleJumpSound, doubleJumpVolume);
                FartJumped?.Invoke();
            }
            else if (jumpAudio != null && jumpSound != null)
                jumpAudio.PlayOneShot(jumpSound, jumpVolume);
            return true;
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
