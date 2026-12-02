using System;
using UnityEngine;

namespace Learn2Talk.Communication
{
    // Attach to an NPC and connect Talk() to the game's interaction system.
    public sealed class ConversationPartner : MonoBehaviour
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private NpcPersonality personality;
        [SerializeField] private ReactionEvent onReaction = new ReactionEvent();
        private ConversationState previousState;
        [SerializeField] private Vector3 orbOffset = new Vector3(0, 1.35f, 0);
        public Vector3 OrbPosition => transform.TransformPoint(orbOffset);
        public NpcPersonality Personality => personality;
        public ConversationController Controller => conversation;
        public bool RefusesConversation { get; private set; }
        private bool busy;
        public bool CanTalk => isActiveAndEnabled && !RefusesConversation && !busy;
        public event Action<NpcReaction> Reacted;
        private string ambientReply;
        private float ambientReplyUntil;
        public string AmbientReply => Time.time < ambientReplyUntil ? ambientReply : "";
        public void SayAmbient(string text, float seconds) { ambientReply = text; ambientReplyUntil = Time.time + seconds; }
        public void ReactTo(NpcReaction reaction) { Reacted?.Invoke(reaction); onReaction.Invoke(reaction); }
        public void SetBusy(bool value) { busy = value; }
        public void RefuseConversation() { RefusesConversation = true; }
        [ContextMenu("Allow Conversation Again")]
        public void AllowConversation() { RefusesConversation = false; }
        public void Configure(ConversationController controller, NpcPersonality npc)
        {
            if (isActiveAndEnabled && conversation != null) conversation.Changed -= Observe;
            conversation = controller; personality = npc; previousState = ConversationState.Idle;
            if (isActiveAndEnabled && conversation != null) conversation.Changed += Observe;
        }
        public void Talk() { if (CanTalk && conversation != null && (conversation.State == ConversationState.Idle || conversation.State == ConversationState.Result)) conversation.BeginConversation(personality, this); }
        private void OnEnable() { if (conversation != null) conversation.Changed += Observe; }
        private void OnDisable() { if (conversation != null) conversation.Changed -= Observe; ambientReplyUntil = 0; }
        private void Observe()
        {
            if (conversation.Partner == this && conversation.State == ConversationState.NpcTurn && previousState != ConversationState.NpcTurn)
            { ReactTo(conversation.Reaction); }
            previousState = conversation.State;
        }
    }
}
