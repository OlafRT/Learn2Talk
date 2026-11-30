using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    // Attach to any object or NPC and assign the word assets that refer to it.
    public sealed class ConversationReferent : MonoBehaviour
    {
        [SerializeField] private List<WordDefinition> words = new List<WordDefinition>();
        private static readonly HashSet<ConversationReferent> active = new HashSet<ConversationReferent>();
        public void Configure(params WordDefinition[] references)
        { words = new List<WordDefinition>(references); if (isActiveAndEnabled) active.Add(this); }
        private void OnEnable() { active.Add(this); }
        private void OnDisable() { active.Remove(this); }
        private bool Matches(WordDefinition word)
        {
            foreach (var reference in words)
                if (reference != null && word != null && reference.id == word.id) return true;
            return false;
        }
        public static Transform Resolve(IReadOnlyList<WordDefinition> sentence, Transform listener, float maximumDistance = 30)
        {
            if (listener == null || sentence == null) return null;
            active.RemoveWhere(item => item == null);
            Transform best = null; int bestPriority = -1; float nearest = maximumDistance * maximumDistance;
            int lastPreposition = -1;
            for (int i = 0; i < sentence.Count; i++)
                if (sentence[i] != null && sentence[i].category == WordCategory.Preposition) lastPreposition = i;
            foreach (var item in active)
            {
                if (!item.isActiveAndEnabled || item.transform == listener || item.transform.IsChildOf(listener)) continue;
                float distance = (item.transform.position - listener.position).sqrMagnitude;
                if (distance > maximumDistance * maximumDistance) continue;
                for (int i = 0; i < sentence.Count; i++)
                {
                    if (!item.Matches(sentence[i])) continue;
                    // A location after a preposition ("under table") takes precedence over a named subject.
                    int priority = lastPreposition >= 0 && i > lastPreposition ? 1 : 0;
                    if (priority > bestPriority || priority == bestPriority && distance < nearest)
                    { bestPriority = priority; nearest = distance; best = item.transform; }
                }
            }
            return best;
        }
    }
}
