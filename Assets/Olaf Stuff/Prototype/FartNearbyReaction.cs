using System.Collections.Generic;
using Learn2Talk.Communication;
using UnityEngine;

namespace Learn2Talk.Prototype
{
    [RequireComponent(typeof(SimpleThirdPersonController))]
    public sealed class FartNearbyReaction : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float reactionRadius = 3;
        [SerializeField, Min(.1f)] private float replySeconds = 2.5f;
        [SerializeField, Min(0)] private float cooldownSeconds = 2;
        private SimpleThirdPersonController player;
        private float nextReaction;
        private readonly Collider[] nearby = new Collider[64];
        private readonly HashSet<ConversationPartner> reacted = new HashSet<ConversationPartner>();

        private void OnEnable()
        {
            player = GetComponent<SimpleThirdPersonController>();
            player.FartJumped += ReactNearby;
        }
        private void OnDisable() { if (player != null) player.FartJumped -= ReactNearby; }
        private void ReactNearby()
        {
            if (Time.time < nextReaction) return;
            nextReaction = Time.time + cooldownSeconds;
            reacted.Clear();
            int count = Physics.OverlapSphereNonAlloc(transform.position, reactionRadius, nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var partner = nearby[i].GetComponentInParent<ConversationPartner>();
                if (partner == null || !partner.isActiveAndEnabled || !reacted.Add(partner)) continue;
                var body = partner.GetComponent<NpcNonverbalResponse>();
                if (body != null && (body.IsIncapacitated || body.BodyState == NpcBodyState.Fleeing)) continue;
                partner.ReactTo(NpcReaction.Mean);
                partner.SayAmbient("Yuck", replySeconds);
            }
        }
    }
}
