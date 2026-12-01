using UnityEngine;

namespace Learn2Talk.Prototype
{
    // CharacterController.Move does not transfer momentum to dynamic toys on its own.
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterRigidbodyPush : MonoBehaviour
    {
        [SerializeField, Min(0)] private float maximumPushSpeed = 3;
        [SerializeField] private LayerMask pushableLayers = ~0;
        private Rigidbody pendingBody;
        private Vector3 pendingDirection;
        private float pendingSpeed;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            if (body == null || body.isKinematic || hit.normal.y > .5f ||
                (pushableLayers.value & (1 << body.gameObject.layer)) == 0) return;
            Vector3 direction = hit.moveDirection; direction.y = 0;
            float horizontalAmount = direction.magnitude;
            if (horizontalAmount < .001f) return;
            direction /= horizontalAmount;
            float approachSpeed = hit.moveLength * horizontalAmount / Mathf.Max(Time.deltaTime, .001f);
            pendingBody = body; pendingDirection = direction;
            pendingSpeed = Mathf.Min(maximumPushSpeed, approachSpeed);
        }
        private void FixedUpdate()
        {
            var body = pendingBody; pendingBody = null;
            if (body == null || body.isKinematic) return;
            float deltaSpeed = pendingSpeed - Vector3.Dot(body.linearVelocity, pendingDirection);
            if (deltaSpeed <= 0) return;
            // Apply once per physics step; floor friction supplies the rolling torque.
            body.AddForce(pendingDirection * (deltaSpeed * body.mass), ForceMode.Impulse);
        }
        private void OnDisable() { pendingBody = null; }
    }
}
