using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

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
        [Header("Look and collision")]
        [SerializeField] private bool rotateWithoutButton = false;
        [SerializeField] private float minimumPitch = -30;
        [SerializeField] private float maximumPitch = 70;
        [SerializeField, Min(.05f)] private float collisionRadius = .25f;
        [SerializeField, Min(0)] private float collisionPadding = .05f;
        [SerializeField] private LayerMask obstructionLayers = ~0;
        private Vector3 followVelocity;
        private readonly RaycastHit[] obstructionHits = new RaycastHit[64];
        private Camera view;

        public void Configure(Transform followTarget, float initialYaw)
        { target = followTarget; yaw = initialYaw; SnapToTarget(); }
        public void SnapToTarget()
        {
            if (target == null) return;
            followVelocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = target.position + targetOffset;
            transform.position = ResolveObstruction(pivot, pivot - transform.forward * distance);
        }
        private void Start() { SnapToTarget(); }
        private void OnEnable()
        {
            followVelocity = Vector3.zero; view = GetComponent<Camera>();
        }
        private void LateUpdate()
        {
            if (target == null) return;
            var mouse = Mouse.current;
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            if (mouse != null && Time.timeScale > 0 && Application.isFocused &&
                pointer.x >= 0 && pointer.y >= 0 && pointer.x <= Screen.width && pointer.y <= Screen.height &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()) &&
                (rotateWithoutButton || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minimumPitch, maximumPitch);
            }
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = target.position + targetOffset;
            Vector3 desiredPosition = ResolveObstruction(pivot, pivot - transform.forward * distance);
            Vector3 smooth = Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, followSmoothTime);
            Vector3 resolved = ResolveObstruction(pivot, smooth);
            if ((resolved - smooth).sqrMagnitude > .0001f) followVelocity = Vector3.zero;
            transform.position = resolved;
        }
        private Vector3 ResolveObstruction(Vector3 pivot, Vector3 desired)
        {
            Vector3 offset = desired - pivot; float length = offset.magnitude;
            if (length < .001f) return pivot;
            float radius = collisionRadius;
            if (view == null) view = GetComponent<Camera>();
            if (view != null)
            {
                float halfHeight = view.nearClipPlane * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
                radius = Mathf.Max(radius, Mathf.Sqrt(view.nearClipPlane * view.nearClipPlane + halfHeight * halfHeight * (1 + view.aspect * view.aspect)));
            }
            int count = Physics.SphereCastNonAlloc(pivot, radius, offset / length, obstructionHits, length, obstructionLayers, QueryTriggerInteraction.Ignore);
            float allowed = length;
            for (int i = 0; i < count; i++)
            {
                var hit = obstructionHits[i]; var collider = hit.collider;
                if (target != null && collider.transform.IsChildOf(target) || collider is CharacterController ||
                    collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0, hit.distance - collisionPadding));
            }
            return pivot + offset / length * allowed;
        }
    }
}
