using UnityEngine;

namespace Learn2Talk.Communication
{
    [CreateAssetMenu(menuName = "Learn2Talk/Conversation Settings")]
    public sealed class ConversationSettings : ScriptableObject
    {
        [Min(1)] public float turnSeconds = 10;
        [Range(1, 12)] public int startingWordSlots = 1;
        [Range(1, 12)] public int maximumWordSlots = 9;
        [Min(1)] public int experiencePerNewSlot = 30;
        [Range(0.51f, 1)] public float structureWeight = 0.8f;
        [Min(0)] public int baseExperience = 0;
        [Min(0)] public int scoreExperience = 10;
        [Min(0.5f)] public float resultSeconds = 5;
        public static int UnlockLevel(WordCategory category)
        {
            switch(category)
            {
                case WordCategory.Noun: return 1;
                case WordCategory.Verb: return 2;
                case WordCategory.Adjective: return 3;
                case WordCategory.Preposition: return 4;
                case WordCategory.Pronoun: case WordCategory.Determiner: case WordCategory.Adverb: return 5;
                case WordCategory.Interjection: return 6;
                default: return 7;
            }
        }
    }
}
