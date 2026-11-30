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
        public event Action Changed;
        public event Action<WordDefinition> Learned;
        public int Experience { get; private set; }
        public int WordSlots => Mathf.Clamp(settings.startingWordSlots + Experience / Mathf.Max(1, settings.experiencePerNewSlot),
            settings.startingWordSlots, Mathf.Max(settings.startingWordSlots, settings.maximumWordSlots));
        public WordDatabase Database => database;
        public int KnownCount => known.Count;
        public int MaximumLevel => 1 + Mathf.Max(0, settings.maximumWordSlots - settings.startingWordSlots);
        public int Level => Mathf.Min(MaximumLevel, 1 + Experience / ExperienceToNextLevel);
        public bool AtMaximumLevel => Level >= MaximumLevel;
        public int ExperienceToNextLevel => Mathf.Max(1, settings.experiencePerNewSlot);
        public int ExperienceInLevel => AtMaximumLevel ? ExperienceToNextLevel : Experience % ExperienceToNextLevel;
        public float LevelProgress => (float)ExperienceInLevel / ExperienceToNextLevel;
        [Serializable] private sealed class SaveData
        {
            public int version = 1;
            public int experience;
            public List<string> knownIds = new List<string>();
        }
        public void Configure(WordDatabase words, ConversationSettings configuration)
        { database = words; settings = configuration; }
        private void Awake() { if (database != null && settings != null) Initialize(); }
        public void Initialize()
        {
            if (initialized) return;
            if (database == null || settings == null) throw new InvalidOperationException("Vocabulary needs a database and settings.");
            if (!database.Validate(out string error)) throw new InvalidOperationException(error);
            initialized = true;
            string json = PlayerPrefs.GetString(settings.saveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data == null || data.version != 1 || data.knownIds == null)
                        throw new FormatException("Unsupported vocabulary save format.");
                    Experience = Mathf.Max(0, data.experience);
                    foreach (string id in data.knownIds) if (!string.IsNullOrEmpty(id)) known.Add(id);
                }
                catch (Exception exception)
                {
                    // Preserve the original before a later successful learning event writes a fresh save.
                    PlayerPrefs.SetString(settings.saveKey + ".recovery", json);
                    Debug.LogWarning("Vocabulary save could not be read; original preserved in recovery. " + exception.Message, this);
                }
            }
            foreach (var word in database.words) if (word.initiallyKnown) known.Add(word.id);
        }
        public bool Knows(WordDefinition word) => word != null && known.Contains(word.id);
        public bool Learn(WordDefinition word)
        {
            Initialize();
            if (word == null || !database.words.Contains(word) || !known.Add(word.id)) return false;
            Save(); Changed?.Invoke(); Learned?.Invoke(word); return true;
        }
        public void AwardExperience(int amount)
        {
            Initialize(); Experience += Mathf.Max(0, amount); Save(); Changed?.Invoke();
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
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(settings.saveKey); known.Clear(); Experience = 0; initialized = false;
            Initialize(); Save(); Changed?.Invoke();
        }
        private void Save()
        {
            var data = new SaveData { experience = Experience, knownIds = new List<string>(known) };
            PlayerPrefs.SetString(settings.saveKey, JsonUtility.ToJson(data)); PlayerPrefs.Save();
        }
    }
}
