using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn2Talk.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class SimpleThirdPersonController : MonoBehaviour
    {
        [SerializeField] private Transform movementCamera;
        [SerializeField, Min(0)] private float walkSpeed = 3;
        [SerializeField, Min(0)] private float turnSpeed = 12;
        [SerializeField] private float gravity = -20;
        private CharacterController character;
        private float verticalSpeed;

        public void Configure(Transform cameraTransform) { movementCamera = cameraTransform; }
        private void Awake() { character = GetComponent<CharacterController>(); }
        private void OnEnable() { verticalSpeed = 0; }
        private void Update()
        {
            var keyboard = Keyboard.current;
            Vector2 input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            }
            input = Vector2.ClampMagnitude(input, 1);
            Vector3 forward = movementCamera != null ? movementCamera.forward : Vector3.forward;
            forward.y = 0; forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
            if (character.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            verticalSpeed += gravity * Time.deltaTime;
            character.Move((direction * walkSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
