using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum NpcReaction { Listening, Confused, Friendly, Pleased, Hurt, Frightened, Amused, Neutral }
    [CreateAssetMenu(menuName = "Learn2Talk/NPC Personality")]
    public sealed class NpcPersonality : ScriptableObject
    {
        public string displayName = "Toddler";
        public Color color = new Color(0.5f, 0.8f, 0.7f);
        public EmotionValues preferences;
        [Range(0, 10)] public float fearTolerance = 4;
        [Range(0, 10)] public float meanTolerance = 4;
        [Tooltip("NPC's own known words. Empty means all words in the shared database, including words the player has not learned.")]
        public List<WordDefinition> vocabulary = new List<WordDefinition>();
        [Range(1, 12)] public int minimumReplyWords = 3;
        [Range(1, 12)] public int maximumReplyWords = 7;

        public NpcReaction React(SentenceResult result, bool hasWords)
        {
            if (!hasWords) return NpcReaction.Confused;
            if (result.emotions.scary > fearTolerance) return NpcReaction.Frightened;
            if (result.emotions.mean > meanTolerance && preferences.mean < 6) return NpcReaction.Hurt;
            if (result.emotions.silly > 0) return NpcReaction.Amused;
            if (result.structure < 65) return NpcReaction.Confused;
            if (result.emotionalFit >= 65) return NpcReaction.Pleased;
            if (result.emotions.kind + result.emotions.greeting > 0) return NpcReaction.Friendly;
            return NpcReaction.Neutral;
        }

        public List<WordDefinition> GenerateReply(WordDatabase database, NpcReaction reaction)
        { return NpcReplyGenerator.Generate(this, database, reaction); }
    }
}
