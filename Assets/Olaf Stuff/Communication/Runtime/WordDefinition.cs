using System;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum WordCategory { Noun, Verb, Adjective, Adverb, Pronoun, Determiner, Preposition, Conjunction, Interjection }
    public enum Emotion { Kind, Mean, Scary, Greeting, Sad, Silly }
    [Flags] public enum VerbUse { Intransitive = 1, Transitive = 2, Linking = 4 }
    public enum PronounCase { Both, Subject, Object }
    public enum GrammaticalNumber { Any, Singular, Plural }

    [Serializable]
    public struct EmotionValues
    {
        [Range(0, 10)] public float kind, mean, scary, greeting, sad, silly;
        public float this[Emotion emotion]
        {
            get
            {
                switch (emotion)
                {
                    case Emotion.Kind: return kind;
                    case Emotion.Mean: return mean;
                    case Emotion.Scary: return scary;
                    case Emotion.Greeting: return greeting;
                    case Emotion.Sad: return sad;
                    default: return silly;
                }
            }
        }
        public float Sum => kind + mean + scary + greeting + sad + silly;
        public static EmotionValues operator +(EmotionValues a, EmotionValues b) => new EmotionValues
        { kind = a.kind + b.kind, mean = a.mean + b.mean, scary = a.scary + b.scary,
          greeting = a.greeting + b.greeting, sad = a.sad + b.sad, silly = a.silly + b.silly };
    }

    [CreateAssetMenu(menuName = "Learn2Talk/Word")]
    public sealed class WordDefinition : ScriptableObject
    {
        [Tooltip("Permanent unique save ID. Keep this unchanged after players learn the word.")]
        public string id;
        public string text;
        public WordCategory category;
        public bool initiallyKnown;
        public EmotionValues emotions;
        [Header("Voice and discovery")]
        public AudioClip voiceClip;
        [Tooltip("Never included in ordinary NPC vocabularies; unlocked by story interactions.")]
        public bool storyOnly;
        public string discoveryMessage;
        [Header("Grammar (only used by the relevant category)")]
        public VerbUse verbUse = VerbUse.Transitive;
        public PronounCase pronounCase;
        public GrammaticalNumber number;
        [Tooltip("For nouns such as curiosity or names that can stand without a determiner.")]
        public bool canStandAlone;
        [Tooltip("For singular determiners such as a, or plural determiners such as many.")]
        public GrammaticalNumber determinerNumber;
        [Tooltip("Subject forms accepted by this verb, e.g. I|you|we|they. Empty accepts any.")]
        public string acceptedSubjects;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString("N");
        }
    }
}
