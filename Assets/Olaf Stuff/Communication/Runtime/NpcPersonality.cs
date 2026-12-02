using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum NpcReaction { Listening, Confused, Friendly, Pleased, Hurt, Frightened, Amused, Neutral, Mean, Stunned }
    [CreateAssetMenu(menuName = "Learn2Talk/NPC Personality")]
    public sealed class NpcPersonality : ScriptableObject
    {
        public string displayName = "Toddler";
        public Color color = new Color(0.5f, 0.8f, 0.7f);
        public EmotionValues preferences;
        [Tooltip("How strongly the NPC's own personality biases random word choices.")]
        [Range(0, 6)] public float personalityStrength = 5;
        [Tooltip("How much the player's tone influences wording, in addition to the NPC's personality.")]
        [Range(0, 6)] public float reactionStrength = 1.5f;
        [Range(0, 10)] public float fearTolerance = 4;
        [Range(0, 10)] public float meanTolerance = 4;
        public bool isAdult;
        [Min(1)] public int vocabularyLimit = 24;
        [Range(0, 3)] public int newWordsPerReply = 1;
        [Tooltip("NPC's own vocabulary. Empty uses a limited database subset, never story-only words.")]
        public List<WordDefinition> vocabulary = new List<WordDefinition>();
        [Range(1, 12)] public int minimumReplyWords = 3;
        [Range(1, 12)] public int maximumReplyWords = 7;

        public NpcReaction React(SentenceResult result, bool hasWords)
        {
            if (!hasWords) return NpcReaction.Confused;
            if (result.emotions.scary > fearTolerance) return NpcReaction.Frightened;
            if (result.emotions.mean > 0 && result.emotions.mean > result.emotions.kind) return NpcReaction.Mean;
            if (result.emotions.kind + result.emotions.greeting > 0) return NpcReaction.Pleased;
            if (result.emotions.silly > 0) return NpcReaction.Amused;
            if (result.structure < 65) return NpcReaction.Confused;
            if (result.emotionalFit >= 65) return NpcReaction.Pleased;
            if (result.emotions.kind + result.emotions.greeting > 0) return NpcReaction.Friendly;
            return NpcReaction.Neutral;
        }

        public List<WordDefinition> GenerateReply(WordDatabase database, NpcReaction reaction, IReadOnlyList<WordDefinition> playerSentence = null)
        { return NpcReplyGenerator.Generate(this, database, reaction, playerSentence); }
    }
}
