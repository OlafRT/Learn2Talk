using UnityEngine;

namespace Learn2Talk.Communication
{
    // Assign existing movement/look scripts here rather than coupling dialogue to a particular player controller.
    public sealed class ConversationGameplayGate : MonoBehaviour
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private Behaviour[] pauseDuringConversation = new Behaviour[0];
        private bool[] previousEnabled;
        private bool paused;
        public void Configure(ConversationController controller, Behaviour[] behaviours = null)
        {
            if (isActiveAndEnabled && conversation != null) conversation.Changed -= Refresh;
            Restore(); conversation = controller;
            if (behaviours != null) pauseDuringConversation = behaviours;
            if (isActiveAndEnabled && conversation != null) { conversation.Changed += Refresh; Refresh(); }
        }
        private void OnEnable() { if (conversation != null) { conversation.Changed += Refresh; Refresh(); } }
        private void OnDisable() { if (conversation != null) conversation.Changed -= Refresh; Restore(); }
        private void Refresh()
        {
            if (conversation.State != ConversationState.PlayerTurn) { Restore(); return; }
            if (paused) return;
            paused = true; previousEnabled = new bool[pauseDuringConversation.Length];
            for (int i = 0; i < pauseDuringConversation.Length; i++)
            {
                var behaviour = pauseDuringConversation[i];
                if (behaviour == null || behaviour == this || behaviour == conversation) continue;
                previousEnabled[i] = behaviour.enabled; behaviour.enabled = false;
            }
        }
        private void Restore()
        {
            if (!paused) return;
            paused = false;
            for (int i = 0; i < pauseDuringConversation.Length && i < previousEnabled.Length; i++)
                if (pauseDuringConversation[i] != null && pauseDuringConversation[i] != this && pauseDuringConversation[i] != conversation)
                    pauseDuringConversation[i].enabled = previousEnabled[i];
        }
    }
}
