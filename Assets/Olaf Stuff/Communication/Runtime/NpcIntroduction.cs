using UnityEngine;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(ConversationPartner))]
    public sealed class NpcIntroduction : MonoBehaviour
    {
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private WordDefinition wordToTeach;
        [SerializeField, TextArea] private string reply = "With fart jump twice";
        private bool delivered;
        public bool IsPending => isActiveAndEnabled && !delivered && wordToTeach != null;
        private void OnEnable() { if (vocabulary != null) vocabulary.ProgressReset += ResetLesson; }
        private void OnDisable() { if (vocabulary != null) vocabulary.ProgressReset -= ResetLesson; }
        private void ResetLesson() { delivered = false; }
        public bool TryDeliver(PlayerVocabulary recipient, out string text, out WordDefinition word, out bool learned)
        {
            text = reply; word = wordToTeach; learned = false;
            if (!IsPending) return false;
            learned = recipient.Learn(wordToTeach); delivered = true; return true;
        }
    }
}
