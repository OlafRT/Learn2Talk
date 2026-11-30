using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn2Talk.Prototype
{
    public sealed class SimpleThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0, .7f, 0);
        [SerializeField, Min(1)] private float distance = 5;
        [SerializeField] private float pitch = 25;
        [SerializeField] private float yaw;
        [SerializeField, Min(0)] private float mouseSensitivity = .15f;
        [SerializeField, Min(.01f)] private float followSmoothTime = .08f;
        private Vector3 followVelocity;

        public void Configure(Transform followTarget, float initialYaw)
        { target = followTarget; yaw = initialYaw; SnapToTarget(); }
        public void SnapToTarget()
        {
            if (target == null) return;
            followVelocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            transform.position = target.position + targetOffset - transform.forward * distance;
        }
        private void Start() { SnapToTarget(); }
        private void OnEnable() { followVelocity = Vector3.zero; }
        private void LateUpdate()
        {
            if (target == null) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, 10, 65);
            }
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 desiredPosition = target.position + targetOffset - transform.forward * distance;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, followSmoothTime);
        }
    }
}
