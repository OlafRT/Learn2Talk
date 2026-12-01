using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public static class NpcReplyGenerator
    {
        // Only category sequences are authored. Every spoken word is sampled anew, just like a player pick.
        private static readonly WordCategory[][] Patterns =
        {
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Pronoun },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Adjective },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Adverb },
            new[] { WordCategory.Interjection, WordCategory.Pronoun, WordCategory.Verb, WordCategory.Pronoun },
            new[] { WordCategory.Determiner, WordCategory.Noun, WordCategory.Verb, WordCategory.Adverb },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Determiner, WordCategory.Noun },
            new[] { WordCategory.Pronoun, WordCategory.Adverb, WordCategory.Verb, WordCategory.Pronoun },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Determiner, WordCategory.Adjective, WordCategory.Noun },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Preposition, WordCategory.Determiner, WordCategory.Noun },
            new[] { WordCategory.Determiner, WordCategory.Adjective, WordCategory.Noun, WordCategory.Verb, WordCategory.Pronoun },
            new[] { WordCategory.Interjection, WordCategory.Pronoun, WordCategory.Verb, WordCategory.Adjective, WordCategory.Noun },
            new[] { WordCategory.Pronoun, WordCategory.Verb, WordCategory.Pronoun, WordCategory.Conjunction, WordCategory.Pronoun, WordCategory.Verb, WordCategory.Pronoun }
        };

        public static List<WordDefinition> Generate(NpcPersonality npc, WordDatabase database, NpcReaction reaction)
        {
            var result = new List<WordDefinition>();
            if (npc == null || database == null) return result;
            var categories = new List<WordDefinition>[9];
            for (int i = 0; i < categories.Length; i++) categories[i] = new List<WordDefinition>();
            var source = npc.vocabulary.Count > 0 ? npc.vocabulary : database.words;
            int included = 0;
            foreach (var word in source)
                if (word != null && !word.storyOnly && database.words.Contains(word) && !categories[(int)word.category].Contains(word))
                {
                    if (included >= Mathf.Max(1, npc.vocabularyLimit)) break;
                    categories[(int)word.category].Add(word); included++;
                }
            int minimum = Mathf.Clamp(npc.minimumReplyWords, 1, 12);
            int maximum = Mathf.Clamp(npc.maximumReplyWords, minimum, 12);
            var patterns = new List<WordCategory[]>();
            foreach (var pattern in Patterns)
            {
                if (pattern.Length < minimum || pattern.Length > maximum) continue;
                bool available = true;
                foreach (var category in pattern) if (categories[(int)category].Count == 0) { available = false; break; }
                if (available) patterns.Add(pattern);
            }
            if (patterns.Count > 0)
            {
                var pattern = patterns[Random.Range(0, patterns.Count)];
                foreach (var category in pattern) result.Add(Pick(categories[(int)category], npc.preferences, reaction));
            }
            else
            {
                // Small/custom vocabularies still speak, without silently borrowing unknown NPC words.
                var available = new List<int>();
                for (int i = 0; i < categories.Length; i++) if (categories[i].Count > 0) available.Add(i);
                if (available.Count == 0) return result;
                int count = Random.Range(minimum, maximum + 1);
                for (int i = 0; i < count; i++)
                    result.Add(Pick(categories[available[Random.Range(0, available.Count)]], npc.preferences, reaction));
            }
            // Guarantee an emotional response when the NPC knows a matching word, while
            // sampling both the word and its position freshly from its own vocabulary.
            bool mirrorMean = reaction == NpcReaction.Mean;
            bool mirrorKind = reaction == NpcReaction.Friendly || reaction == NpcReaction.Pleased;
            if (mirrorMean || mirrorKind)
            {
                var matching = new List<WordDefinition>();
                foreach (var pool in categories) foreach (var word in pool)
                    if (mirrorMean ? word.emotions.mean > word.emotions.kind : word.emotions.kind > word.emotions.mean) matching.Add(word);
                bool already = result.Exists(w => mirrorMean ? w.emotions.mean > w.emotions.kind : w.emotions.kind > w.emotions.mean);
                if (!already && matching.Count > 0 && result.Count > 0)
                {
                    var word = matching[Random.Range(0, matching.Count)];
                    int slot = result.FindIndex(w => w.category == word.category);
                    result[slot >= 0 ? slot : result.Count - 1] = word;
                }
            }
            return result;
        }

        private static WordDefinition Pick(List<WordDefinition> pool, EmotionValues preferences, NpcReaction reaction)
        {
            float total = 0;
            foreach (var word in pool) total += Weight(word, preferences, reaction);
            float roll = Random.value * total;
            foreach (var word in pool)
            {
                roll -= Weight(word, preferences, reaction);
                if (roll <= 0) return word;
            }
            return pool[pool.Count - 1];
        }
        private static float Weight(WordDefinition word, EmotionValues preferences, NpcReaction reaction)
        {
            float score = 1;
            for (int i = 0; i < 6; i++) score += word.emotions[(Emotion)i] * preferences[(Emotion)i] * 0.1f;
            switch (reaction)
            {
                case NpcReaction.Frightened: score += (word.emotions.scary + word.emotions.sad) * .5f; break;
                case NpcReaction.Hurt: score += word.emotions.sad * .7f; break;
                case NpcReaction.Mean: score += word.emotions.mean * 5; score /= 1 + word.emotions.kind * 2; break;
                case NpcReaction.Pleased: case NpcReaction.Friendly: score += (word.emotions.kind + word.emotions.greeting) * 5; score /= 1 + word.emotions.mean * 2; break;
                case NpcReaction.Amused: case NpcReaction.Confused: score += word.emotions.silly * .4f; break;
            }
            return Mathf.Max(.01f, score);
        }
    }
}
