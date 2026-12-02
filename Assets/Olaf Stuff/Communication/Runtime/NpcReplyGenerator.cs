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

        public static List<WordDefinition> Generate(NpcPersonality npc, WordDatabase database, NpcReaction reaction, IReadOnlyList<WordDefinition> playerSentence = null)
        {
            var result = new List<WordDefinition>();
            if (npc == null || database == null) return result;
            WordDefinition echo = ChooseEcho(playerSentence, database);
            int echoSlot = -1;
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
                if (echo != null && System.Array.IndexOf(pattern, echo.category) < 0) continue;
                bool available = true;
                bool usedEcho = false;
                foreach (var category in pattern)
                {
                    if (categories[(int)category].Count > 0) continue;
                    if (echo != null && category == echo.category && !usedEcho) usedEcho = true;
                    else { available = false; break; }
                }
                if (available) patterns.Add(pattern);
            }
            if (patterns.Count > 0)
            {
                var pattern = patterns[Random.Range(0, patterns.Count)];
                if (echo != null)
                {
                    var slots = new List<int>();
                    for (int i = 0; i < pattern.Length; i++) if (pattern[i] == echo.category) slots.Add(i);
                    echoSlot = slots[Random.Range(0, slots.Count)];
                }
                for (int i = 0; i < pattern.Length; i++)
                    result.Add(i == echoSlot ? echo : Pick(categories[(int)pattern[i]], npc, reaction));
            }
            else
            {
                // Only the one heard word can be imitated outside the NPC's own vocabulary.
                var available = new List<int>();
                for (int i = 0; i < categories.Length; i++) if (categories[i].Count > 0) available.Add(i);
                if (available.Count == 0)
                {
                    if (echo != null) result.Add(echo);
                    return result;
                }
                int count = Random.Range(minimum, maximum + 1);
                if (echo != null) echoSlot = Random.Range(0, count);
                for (int i = 0; i < count; i++)
                    result.Add(i == echoSlot ? echo : Pick(categories[available[Random.Range(0, available.Count)]], npc, reaction));
            }
            // Keep a response to the player's tone and a signature personality word, without replacing the topic.
            Emotion? responseEmotion = reaction == NpcReaction.Mean ? Emotion.Mean :
                reaction == NpcReaction.Friendly || reaction == NpcReaction.Pleased ? Emotion.Kind :
                reaction == NpcReaction.Frightened ? Emotion.Scary :
                reaction == NpcReaction.Hurt ? Emotion.Sad :
                reaction == NpcReaction.Amused ? Emotion.Silly : (Emotion?)null;
            int responseSlot = responseEmotion.HasValue ? EnsureEmotion(result, categories, npc, reaction, responseEmotion.Value, echoSlot, -1) : -1;
            Emotion? signature = null; float strongest = 0;
            for (int i = 0; i < 6; i++)
                if (npc.preferences[(Emotion)i] > strongest) { strongest = npc.preferences[(Emotion)i]; signature = (Emotion)i; }
            if (signature.HasValue && npc.personalityStrength > 0 && reaction != NpcReaction.Frightened && reaction != NpcReaction.Hurt)
                EnsureEmotion(result, categories, npc, reaction, signature.Value, echoSlot, responseSlot);
            return result;
        }

        private static bool Expresses(WordDefinition word, Emotion emotion)
        {
            if (word.emotions[emotion] < 4) return false;
            if (emotion == Emotion.Kind) return word.emotions.kind > word.emotions.mean;
            if (emotion == Emotion.Mean) return word.emotions.mean > word.emotions.kind;
            return true;
        }

        private static int EnsureEmotion(List<WordDefinition> result, List<WordDefinition>[] categories,
            NpcPersonality npc, NpcReaction reaction, Emotion emotion, int echoSlot, int protectedSlot)
        {
            for (int i = 0; i < result.Count; i++)
                if (i != echoSlot && Expresses(result[i], emotion)) return i;
            var matching = new List<WordDefinition>();
            foreach (var pool in categories) foreach (var word in pool)
                if (Expresses(word, emotion)) matching.Add(word);
            if (matching.Count == 0) return -1;
            // Prefer a substitution that retains the sampled sentence's categories.
            var fitting = matching.FindAll(word =>
            {
                for (int i = 0; i < result.Count; i++)
                    if (i != echoSlot && i != protectedSlot && result[i].category == word.category) return true;
                return false;
            });
            var selected = Pick(fitting.Count > 0 ? fitting : matching, npc, reaction);
            int slot = -1;
            for (int i = 0; i < result.Count; i++)
                if (i != echoSlot && i != protectedSlot && result[i].category == selected.category) { slot = i; break; }
            if (slot < 0)
                for (int i = result.Count - 1; i >= 0; i--) if (i != echoSlot && i != protectedSlot) { slot = i; break; }
            if (slot >= 0) result[slot] = selected;
            return slot;
        }

        private static WordDefinition ChooseEcho(IReadOnlyList<WordDefinition> sentence, WordDatabase database)
        {
            if (sentence == null) return null;
            var candidates = new List<WordDefinition>();
            int bestPriority = -1;
            foreach (var word in sentence)
            {
                if (word == null || word.storyOnly || !database.words.Contains(word)) continue;
                int priority = word.category == WordCategory.Noun ? 2 :
                    word.category == WordCategory.Verb || word.category == WordCategory.Adjective ? 1 : 0;
                if (priority < bestPriority) continue;
                if (priority > bestPriority) { candidates.Clear(); bestPriority = priority; }
                if (!candidates.Contains(word)) candidates.Add(word);
            }
            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        private static WordDefinition Pick(List<WordDefinition> pool, NpcPersonality npc, NpcReaction reaction)
        {
            float total = 0;
            foreach (var word in pool) total += Weight(word, npc, reaction);
            float roll = Random.value * total;
            foreach (var word in pool)
            {
                roll -= Weight(word, npc, reaction);
                if (roll <= 0) return word;
            }
            return pool[pool.Count - 1];
        }
        private static float Weight(WordDefinition word, NpcPersonality npc, NpcReaction reaction)
        {
            float affinity = 0;
            for (int i = 0; i < 6; i++) affinity += word.emotions[(Emotion)i] * npc.preferences[(Emotion)i] / 100;
            float conflict = (word.emotions.kind * npc.preferences.mean + word.emotions.mean * npc.preferences.kind) / 100;
            float response = 0;
            switch (reaction)
            {
                case NpcReaction.Frightened: response = (word.emotions.scary + word.emotions.sad) / 10; break;
                case NpcReaction.Hurt: response = word.emotions.sad / 10; break;
                case NpcReaction.Mean: response = (word.emotions.mean - word.emotions.kind) / 10; break;
                case NpcReaction.Pleased: case NpcReaction.Friendly: response = (word.emotions.kind + word.emotions.greeting - word.emotions.mean) / 10; break;
                case NpcReaction.Amused: response = word.emotions.silly / 10; break;
            }
            bool distressed = reaction == NpcReaction.Frightened || reaction == NpcReaction.Hurt;
            float personality = npc.personalityStrength * (distressed ? .25f : 1);
            return Mathf.Exp(Mathf.Clamp(personality * (affinity - conflict) + npc.reactionStrength * response * (distressed ? 4 : 1), -8, 8));
        }
    }
}
