using UnityEngine;

namespace Learn2Talk.Communication
{
    [CreateAssetMenu(menuName = "Learn2Talk/Conversation Settings")]
    public sealed class ConversationSettings : ScriptableObject
    {
        public const int MaximumLanguageLevel = 9;
        [Min(1)] public float turnSeconds = 10;
        [Range(1, 12)] public int startingWordSlots = 1;
        [Range(1, 12)] public int maximumWordSlots = 7;
        [Min(1)] public int experiencePerNewSlot = 5;
        [Range(0.51f, 1)] public float structureWeight = 0.8f;
        [Min(0)] public int baseExperience = 10;
        [Min(0)] public int scoreExperience = 10;
        [Tooltip("Target levels after each non-empty conversation; the last target repeats.")]
        public int[] conversationLevelTargets = { 2, 4, 6, 9 };
        [Min(0.5f)] public float resultSeconds = 4;
        [Header("Word voices")]
        [Tooltip("Gain for player and NPC word recordings. Applies to the next spoken word; +8 dB is about 2.5 times the signal amplitude.")]
        [Range(-12, 12)] public float voiceGainDecibels = 8;
        public static int UnlockLevel(WordCategory category)
        {
            switch(category)
            {
                case WordCategory.Noun: return 1;
                case WordCategory.Verb: return 2;
                case WordCategory.Adjective: return 3;
                case WordCategory.Preposition: return 4;
                case WordCategory.Pronoun: return 5;
                case WordCategory.Interjection: return 6;
                case WordCategory.Determiner: return 7;
                case WordCategory.Adverb: return 8;
                default: return 9;
            }
        }
        public static string StarterWord(WordCategory category)
        {
            switch (category)
            {
                case WordCategory.Noun: return "dog";
                case WordCategory.Verb: return "jump";
                case WordCategory.Adjective: return "happy";
                case WordCategory.Preposition: return "under";
                case WordCategory.Pronoun: return "you";
                case WordCategory.Interjection: return "hey";
                case WordCategory.Determiner: return "the";
                case WordCategory.Adverb: return "slowly";
                default: return "and";
            }
        }
    }
}
