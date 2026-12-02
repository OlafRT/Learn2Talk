using UnityEngine;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(ConversationPartner))]
    public sealed class NpcBallReturn : MonoBehaviour
    {
        [SerializeField] private Rigidbody ball;
        [SerializeField] private Transform player;
        [SerializeField, Min(.1f)] private float returnSpeed = 5;
        [SerializeField, Min(0)] private float liftSpeed = 2;
        [SerializeField, Min(.1f)] private float cooldownSeconds = 1;
        private Collider npcCollider, ballCollider;
        private NpcNonverbalResponse body;
        private float nextKick;
        public void Configure(Rigidbody toy, Transform target) { ball = toy; player = target; }
        private void Awake()
        { npcCollider = GetComponent<CharacterController>(); body = GetComponent<NpcNonverbalResponse>(); }
        private void FixedUpdate() { TryReturnBall(); }
        public bool TryReturnBall()
        {
            if (ball == null || player == null || ball.isKinematic || Time.time < nextKick || body != null && body.IsIncapacitated) return false;
            if (npcCollider == null) npcCollider = GetComponent<Collider>();
            if (ballCollider == null) ballCollider = ball.GetComponent<Collider>();
            if (npcCollider == null || !npcCollider.enabled || ballCollider == null) return false;
            Vector3 center = ball.worldCenterOfMass;
            float radius = Mathf.Max(ballCollider.bounds.extents.x, ballCollider.bounds.extents.z);
            if ((npcCollider.ClosestPoint(center) - center).sqrMagnitude > (radius + .12f) * (radius + .12f)) return false;
            Vector3 incoming = transform.position - center; incoming.y = 0;
            if (Vector3.Dot(ball.linearVelocity, incoming.normalized) < .25f) return false;
            Vector3 direction = player.position - center; direction.y = 0;
            if (direction.sqrMagnitude < .01f) direction = transform.forward;
            direction.Normalize();
            ball.linearVelocity = direction * returnSpeed + Vector3.up * liftSpeed;
            ball.angularVelocity = Vector3.Cross(Vector3.up, direction) * (returnSpeed / Mathf.Max(.1f, radius));
            nextKick = Time.time + cooldownSeconds;
            return true;
        }
    }
}
