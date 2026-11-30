using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum NpcBodyState { Idle, JoyJump, Fleeing, TurnedAway }

    [RequireComponent(typeof(ConversationPartner), typeof(CharacterController))]
    public sealed class NpcNonverbalResponse : MonoBehaviour
    {
        [SerializeField] private Transform defaultSpeaker;
        [SerializeField, Min(.1f)] private float jumpHeight = .8f;
        [SerializeField, Min(.1f)] private float runSpeed = 3.5f;
        [SerializeField, Min(.1f)] private float fleeDistance = 4;
        [SerializeField, Min(.1f)] private float maximumFleeSeconds = 3;
        [SerializeField, Min(0)] private float referenceRange = 30;
        [SerializeField] private LayerMask movementLayers = ~0;
        private ConversationPartner partner;
        private CharacterController character;
        private float verticalSpeed, remaining, desiredFearDistance;
        private Vector3 lastFearPosition;
        private Transform turnAwayFrom;
        private readonly RaycastHit[] probes = new RaycastHit[16];
        private static readonly float[] steerAngles = { 0, 35, -35, 70, -70 };
        public NpcBodyState BodyState { get; private set; }
        public Transform FearSource { get; private set; }
        public void Configure(Transform player) { defaultSpeaker = player; }
        private void Awake() { partner = GetComponent<ConversationPartner>(); character = GetComponent<CharacterController>(); }
        private void OnEnable()
        {
            if (partner == null) partner = GetComponent<ConversationPartner>();
            partner.Reacted += Respond;
        }
        private void OnDisable()
        {
            if (partner != null) { partner.Reacted -= Respond; partner.SetBusy(false); }
            BodyState = NpcBodyState.Idle; verticalSpeed = 0;
        }
        private void Respond(NpcReaction reaction)
        {
            var conversation = partner.Controller;
            Transform speaker = conversation.Speaker != null ? conversation.Speaker : defaultSpeaker;
            Transform referenced = reaction == NpcReaction.Frightened ? ConversationReferent.Resolve(conversation.Sentence, transform, referenceRange) : null;
            ApplyReaction(reaction, speaker, referenced);
        }
        public void ApplyReaction(NpcReaction reaction, Transform speaker, Transform referencedObject = null)
        {
            if (character == null) character = GetComponent<CharacterController>();
            if (partner == null) partner = GetComponent<ConversationPartner>();
            FearSource = null; turnAwayFrom = null;
            switch (reaction)
            {
                case NpcReaction.Amused: case NpcReaction.Pleased:
                    BodyState = NpcBodyState.JoyJump; verticalSpeed = Mathf.Sqrt(40 * jumpHeight); partner.SetBusy(true); break;
                case NpcReaction.Frightened:
                    FearSource = referencedObject != null ? referencedObject : speaker;
                    if (FearSource == null) { FinishMotion(); return; }
                    lastFearPosition = FearSource.position;
                    desiredFearDistance = FlatDistance(transform.position, lastFearPosition) + fleeDistance;
                    remaining = maximumFleeSeconds; BodyState = NpcBodyState.Fleeing; partner.SetBusy(true); break;
                case NpcReaction.Hurt:
                    partner.RefuseConversation(); turnAwayFrom = speaker; BodyState = NpcBodyState.TurnedAway; partner.SetBusy(false); break;
                default: FinishMotion(); break;
            }
        }
        private void Update()
        {
            if (character == null || !character.enabled) return;
            bool grounded = character.isGrounded;
            if (grounded && verticalSpeed < 0)
            {
                verticalSpeed = -2;
                if (BodyState == NpcBodyState.JoyJump) FinishMotion();
            }
            Vector3 movement = Vector3.zero;
            if (BodyState == NpcBodyState.Fleeing)
            {
                if (FearSource != null) lastFearPosition = FearSource.position;
                remaining -= Time.deltaTime;
                if (remaining <= 0 || FlatDistance(transform.position, lastFearPosition) >= desiredFearDistance) FinishMotion();
                else
                {
                    Vector3 away = transform.position - lastFearPosition; away.y = 0;
                    if (away.sqrMagnitude < .001f) away = transform.forward;
                    movement = SafeFleeDirection(away.normalized) * runSpeed;
                    Face(away);
                }
            }
            else if (BodyState == NpcBodyState.TurnedAway && turnAwayFrom != null) Face(transform.position - turnAwayFrom.position);
            verticalSpeed -= 20 * Time.deltaTime;
            character.Move((movement + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
        private Vector3 SafeFleeDirection(Vector3 away)
        {
            Vector3 feet = transform.TransformPoint(character.center) - Vector3.up * (character.height * transform.lossyScale.y * .5f);
            foreach (float angle in steerAngles)
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * away;
                int count = Physics.RaycastNonAlloc(feet + direction * .7f + Vector3.up * .5f, Vector3.down, probes, 1, movementLayers, QueryTriggerInteraction.Ignore);
                bool floor = false;
                for (int i = 0; i < count; i++)
                    if (!probes[i].collider.transform.IsChildOf(transform) && probes[i].normal.y > .5f) { floor = true; break; }
                if (!floor) continue;
                count = Physics.SphereCastNonAlloc(transform.TransformPoint(character.center), character.radius * .85f,
                    direction, probes, .8f, movementLayers, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < count; i++) if (!probes[i].collider.transform.IsChildOf(transform)) { blocked = true; break; }
                if (!blocked) return direction;
            }
            return Vector3.zero;
        }
        private void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360 * Time.deltaTime);
        }
        private void FinishMotion() { BodyState = NpcBodyState.Idle; if (partner != null) partner.SetBusy(false); }
        private static float FlatDistance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}
