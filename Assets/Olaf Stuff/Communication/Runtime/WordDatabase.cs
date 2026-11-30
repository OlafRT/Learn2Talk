using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    [CreateAssetMenu(menuName = "Learn2Talk/Word Database")]
    public sealed class WordDatabase : ScriptableObject
    {
        public List<WordDefinition> words = new List<WordDefinition>();

        public bool Validate(out string error)
        {
            var ids = new HashSet<string>();
            foreach (var word in words)
            {
                if (word == null || string.IsNullOrWhiteSpace(word.id) || string.IsNullOrWhiteSpace(word.text))
                { error = "Every database entry needs a word, a permanent ID and text."; return false; }
                if (!ids.Add(word.id)) { error = "Duplicate word ID: " + word.id; return false; }
            }
            error = null;
            return true;
        }
    }
}
