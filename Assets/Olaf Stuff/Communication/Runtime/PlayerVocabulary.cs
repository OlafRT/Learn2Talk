using System;
using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public sealed class PlayerVocabulary : MonoBehaviour
    {
        [SerializeField] private WordDatabase database;
        [SerializeField] private ConversationSettings settings;
        private readonly HashSet<string> known = new HashSet<string>();
        private bool initialized;
        private int completedConversations;
        public event Action Changed;
        public event Action ProgressReset;
        public event Action<WordDefinition> Learned;
        public event Action<WordCategory> CategoryUnlocked;
        public int Experience { get; private set; }
        public int WordSlots => Mathf.Clamp(settings.startingWordSlots + Experience / Mathf.Max(1, settings.experiencePerNewSlot),
            settings.startingWordSlots, Mathf.Max(settings.startingWordSlots, settings.maximumWordSlots));
        public WordDatabase Database => database;
        public bool IsCategoryUnlocked(WordCategory category) => Level >= ConversationSettings.UnlockLevel(category);
        public bool CanUseCategory(WordCategory category) => IsCategoryUnlocked(category) && HasKnown(category);
        public int KnownCount => known.Count;
        public int MaximumLevel => 1 + Mathf.Max(0, settings.maximumWordSlots - settings.startingWordSlots);
        public int Level => Mathf.Min(MaximumLevel, 1 + Experience / ExperienceToNextLevel);
        public bool AtMaximumLevel => Level >= MaximumLevel;
        public int ExperienceToNextLevel => Mathf.Max(1, settings.experiencePerNewSlot);
        public int ExperienceInLevel => AtMaximumLevel ? ExperienceToNextLevel : Experience % ExperienceToNextLevel;
        public float LevelProgress => (float)ExperienceInLevel / ExperienceToNextLevel;
        public void Configure(WordDatabase words, ConversationSettings configuration)
        { database = words; settings = configuration; }
        private void Awake() { if (database != null && settings != null) Initialize(); }
        public void Initialize()
        {
            if (initialized) return;
            if (database == null || settings == null) throw new InvalidOperationException("Vocabulary needs a database and settings.");
            if (!database.Validate(out string error)) throw new InvalidOperationException(error);
            initialized = true;
            known.Clear(); Experience = 0; completedConversations = 0;
            foreach (var word in database.words) if (word.initiallyKnown) known.Add(word.id);
            EnsureUnlockedWords();
        }
        public bool Knows(WordDefinition word) => word != null && known.Contains(word.id);
        public bool Learn(WordDefinition word, bool notify = true)
        {
            Initialize();
            if (word == null || !database.words.Contains(word) || !known.Add(word.id)) return false;
            Changed?.Invoke(); if (notify) Learned?.Invoke(word); return true;
        }
        public int AwardConversationExperience(float sentenceScore)
        {
            Initialize();
            var targets = settings.conversationLevelTargets;
            int rawReward = settings.baseExperience + Mathf.RoundToInt(Mathf.Clamp01(sentenceScore / 100) * settings.scoreExperience);
            if (targets == null || targets.Length == 0 || AtMaximumLevel)
            { AwardExperience(rawReward); return rawReward; }
            int target = Mathf.Clamp(targets[Mathf.Min(completedConversations, targets.Length - 1)], Level, MaximumLevel);
            completedConversations++;
            // Score fills the bar within this step, while each conversation reaches exactly its intended category milestone.
            int progress = Mathf.RoundToInt(Mathf.Clamp01(sentenceScore / 100) * (ExperienceToNextLevel - 1));
            int targetExperience = (target - 1) * ExperienceToNextLevel + progress;
            int reward = Mathf.Max(0, targetExperience - Experience);
            AwardExperience(reward);
            return reward;
        }
        public void AwardExperience(int amount)
        {
            Initialize();
            int previousLevel = Level;
            Experience += Mathf.Max(0, amount);
            var starters = EnsureUnlockedWords();
            Changed?.Invoke();
            for (int level = previousLevel + 1; level <= Level; level++)
                foreach (WordCategory category in Enum.GetValues(typeof(WordCategory)))
                    if (ConversationSettings.UnlockLevel(category) == level) CategoryUnlocked?.Invoke(category);
            foreach (var starter in starters) Learned?.Invoke(starter);
        }
        private List<WordDefinition> EnsureUnlockedWords()
        {
            var learned = new List<WordDefinition>();
            foreach (WordCategory category in Enum.GetValues(typeof(WordCategory)))
            {
                if (!IsCategoryUnlocked(category) || HasKnown(category)) continue;
                WordDefinition starter = null;
                string preferred = ConversationSettings.StarterWord(category);
                foreach (var word in database.words)
                {
                    if (word.category != category || word.storyOnly) continue;
                    if (starter == null) starter = word;
                    if (string.Equals(word.text, preferred, StringComparison.OrdinalIgnoreCase)) { starter = word; break; }
                }
                if (starter != null && known.Add(starter.id)) learned.Add(starter);
            }
            return learned;
        }
        public void GetKnown(WordCategory category, List<WordDefinition> output)
        {
            Initialize(); output.Clear();
            foreach (var word in database.words) if (word.category == category && Knows(word)) output.Add(word);
        }
        public bool HasKnown(WordCategory category)
        {
            foreach (var word in database.words) if (word.category == category && Knows(word)) return true;
            return false;
        }
        [ContextMenu("Reset Player Progress (Play Mode)")]
        public void ResetProgress()
        {
            initialized = false;
            Initialize(); Changed?.Invoke(); ProgressReset?.Invoke();
        }
    }
}
