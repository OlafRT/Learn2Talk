using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum NpcBodyState { Idle, JoyJump, Fleeing, TurnedAway, Stunned, RunningToFaint, Fainting, Fainted }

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
        [Header("Power word panic")]
        [SerializeField, Min(.1f)] private float panicRunSeconds = 1.2f;
        [SerializeField, Min(.1f)] private float panicRunDistance = 3;
        [SerializeField, Min(.1f)] private float collapseSeconds = .4f;
        [SerializeField, Min(.1f)] private float faintedSeconds = 10;
        private ConversationPartner partner;
        private CharacterController character;
        private float verticalSpeed, remaining, desiredFearDistance;
        private Vector3 lastFearPosition;
        private Transform turnAwayFrom;
        private Transform panicOrigin;
        private Vector3 panicDirection, panicStart;
        private float standingHeight, standingRadius, standingStep;
        private Vector3 standingCenter;
        private bool capsuleCaptured, capsuleLowered;
        private readonly RaycastHit[] probes = new RaycastHit[16];
        private static readonly float[] steerAngles = { 0, 35, -35, 70, -70 };
        public NpcBodyState BodyState { get; private set; }
        public Transform FearSource { get; private set; }
        public bool IsIncapacitated => BodyState == NpcBodyState.Stunned || BodyState == NpcBodyState.RunningToFaint ||
            BodyState == NpcBodyState.Fainting || BodyState == NpcBodyState.Fainted;
        public float CollapseProgress => BodyState == NpcBodyState.Fainted ? 1 : BodyState == NpcBodyState.Fainting ?
            Mathf.Clamp01(1 - remaining / collapseSeconds) : 0;
        public void SetPanicOrigin(Transform doorway) { panicOrigin = doorway; }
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
            RestoreCapsule();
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
            RestoreCapsule();
            FearSource = null; turnAwayFrom = null;
            switch (reaction)
            {
                case NpcReaction.Stunned:
                    Vector3 origin = panicOrigin != null ? panicOrigin.position : speaker != null ? speaker.position : transform.position - transform.forward;
                    panicDirection = transform.position - origin; panicDirection.y = 0;
                    if (panicDirection.sqrMagnitude < .001f) panicDirection = transform.forward;
                    panicDirection.Normalize();
                    // Head into the room and sideways, rather than back through the doorway or into the player.
                    panicDirection = (panicDirection + Vector3.Cross(Vector3.up, panicDirection) * .9f).normalized;
                    panicStart = transform.position; remaining = panicRunSeconds;
                    BodyState = NpcBodyState.RunningToFaint; partner.SetBusy(true); break;
                case NpcReaction.Mean:
                    remaining = 2; turnAwayFrom = speaker; BodyState = NpcBodyState.TurnedAway; partner.SetBusy(true); break;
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
            if (BodyState == NpcBodyState.RunningToFaint)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0 || FlatDistance(transform.position, panicStart) >= panicRunDistance)
                { BodyState = NpcBodyState.Fainting; remaining = collapseSeconds; }
                else { movement = SafeFleeDirection(panicDirection) * runSpeed; Face(movement); }
            }
            else if (BodyState == NpcBodyState.Fainting)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0) { BodyState = NpcBodyState.Fainted; remaining = faintedSeconds; LowerCapsule(); }
            }
            else if (BodyState == NpcBodyState.Fainted)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0) FinishMotion();
            }
            else if (BodyState == NpcBodyState.Fleeing)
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
            else if (BodyState == NpcBodyState.TurnedAway || BodyState == NpcBodyState.Stunned)
            {
                if (BodyState == NpcBodyState.TurnedAway && turnAwayFrom != null) Face(transform.position - turnAwayFrom.position);
                if (!partner.RefusesConversation) { remaining -= Time.deltaTime; if (remaining <= 0) FinishMotion(); }
            }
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
        private void LowerCapsule()
        {
            if (!capsuleCaptured)
            {
                capsuleCaptured = true; standingHeight = character.height; standingRadius = character.radius;
                standingCenter = character.center; standingStep = character.stepOffset;
            }
            character.stepOffset = .05f;
            character.radius = Mathf.Min(.12f, standingRadius);
            character.height = Mathf.Max(.25f, character.radius * 2);
            character.center = standingCenter - Vector3.up * ((standingHeight - character.height) * .5f);
            capsuleLowered = true;
        }
        private void RestoreCapsule()
        {
            if (!capsuleLowered || character == null) return;
            character.height = standingHeight; character.radius = standingRadius;
            character.center = standingCenter; character.stepOffset = standingStep; capsuleLowered = false;
        }
        private void FinishMotion() { RestoreCapsule(); BodyState = NpcBodyState.Idle; if (partner != null) partner.SetBusy(false); }
        private static float FlatDistance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}
