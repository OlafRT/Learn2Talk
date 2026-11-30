using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace Learn2Talk.Communication
{
    public enum ConversationState { Idle, PlayerTurn, NpcTurn, Result }
    [Serializable] public sealed class ReactionEvent : UnityEvent<NpcReaction> { }

    public sealed class ConversationController : MonoBehaviour
    {
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private ConversationSettings settings;
        [SerializeField, Min(0)] private float npcReplyDelay = 1.2f;
        [SerializeField] private ReactionEvent onNpcReaction = new ReactionEvent();
        private readonly List<WordDefinition> sentence = new List<WordDefinition>();
        private readonly List<WordDefinition> candidates = new List<WordDefinition>();
        private float replyRemaining;
        private float resultRemaining;
        private string previousReply;
        public bool IsConversationActive => State != ConversationState.Idle;
        public event Action Changed;
        public ConversationState State { get; private set; }
        public IReadOnlyList<WordDefinition> Sentence => sentence;
        public PlayerVocabulary Vocabulary => vocabulary;
        public NpcPersonality Npc { get; private set; }
        public ConversationPartner Partner { get; private set; }
        public Transform Speaker { get; private set; }
        public void SetSpeaker(Transform speaker) { Speaker = speaker; }
        public SentenceResult Result { get; private set; }
        public NpcReaction Reaction { get; private set; }
        public float TimeRemaining { get; private set; }
        public float TimeFraction => TimeRemaining / Mathf.Max(1, settings.turnSeconds);
        public string Reply { get; private set; } = "";
        public string LearnedWords { get; private set; } = "";
        public int AwardedExperience { get; private set; }
        public int TurnWordSlots { get; private set; }
        public void Configure(PlayerVocabulary playerVocabulary, ConversationSettings configuration)
        { vocabulary = playerVocabulary; settings = configuration; }

        public void BeginConversation(NpcPersonality npc, ConversationPartner partner = null)
        {
            if (npc == null || State == ConversationState.PlayerTurn || State == ConversationState.NpcTurn) return;
            if (partner != null && !partner.CanTalk) return;
            Partner = partner;
            vocabulary.Initialize(); Npc = npc; sentence.Clear(); Result = null; Reply = ""; LearnedWords = "";
            TurnWordSlots = vocabulary.WordSlots;
            Reaction = NpcReaction.Listening; AwardedExperience = 0;
            TimeRemaining = Mathf.Max(1, settings.turnSeconds); State = ConversationState.PlayerTurn; Changed?.Invoke();
        }
        public bool SelectCategory(WordCategory category)
        {
            if (State != ConversationState.PlayerTurn || sentence.Count >= TurnWordSlots) return false;
            vocabulary.GetKnown(category, candidates);
            if (candidates.Count == 0) return false;
            // Deliberately sample all known words uniformly; no hidden grammar correction or reroll.
            sentence.Add(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
            Changed?.Invoke();
            if (sentence.Count >= TurnWordSlots) Submit();
            return true;
        }
        public void Submit()
        {
            if (State != ConversationState.PlayerTurn) return;
            Result = SentenceScorer.Evaluate(sentence, Npc.preferences, settings.structureWeight);
            Reaction = Npc.React(Result, sentence.Count > 0);
            State = ConversationState.NpcTurn; replyRemaining = npcReplyDelay; TimeRemaining = 0;
            AwardedExperience = sentence.Count == 0 ? 0 : settings.baseExperience + Mathf.RoundToInt(Result.total / 100 * settings.scoreExperience);
            if (AwardedExperience > 0) vocabulary.AwardExperience(AwardedExperience);
            Changed?.Invoke(); onNpcReaction.Invoke(Reaction);
        }
        private void Update()
        {
            if (State == ConversationState.PlayerTurn)
            {
                TimeRemaining = Mathf.Max(0, TimeRemaining - Time.deltaTime);
                if (TimeRemaining <= 0) Submit();
            }
            else if (State == ConversationState.NpcTurn)
            {
                replyRemaining -= Time.deltaTime;
                if (replyRemaining <= 0) CompleteReply();
            }
            else if (State == ConversationState.Result)
            {
                resultRemaining -= Time.deltaTime;
                if (resultRemaining <= 0) EndConversation();
            }
        }
        private void CompleteReply()
        {
            var words = Npc.GenerateReply(vocabulary.Database, Reaction);
            for (int attempt = 0; attempt < 8 && Format(words) == previousReply; attempt++)
                words = Npc.GenerateReply(vocabulary.Database, Reaction);
            var learned = new List<string>();
            if (words.Count > 0)
            {
                Reply = Format(words);
                foreach (var word in words) if (vocabulary.Learn(word)) learned.Add(word.text);
            }
            else Reply = "...";
            previousReply = Reply;
            LearnedWords = string.Join(", ", learned);
            resultRemaining = Mathf.Max(0.5f, settings.resultSeconds);
            State = ConversationState.Result; Changed?.Invoke();
        }
        public void EndConversation()
        {
            State = ConversationState.Idle; Npc = null; Partner = null; TimeRemaining = 0; sentence.Clear(); Changed?.Invoke();
        }
        private void OnDisable() { if (IsConversationActive) EndConversation(); }
        public static string Format(IReadOnlyList<WordDefinition> words)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < words.Count; i++)
            {
                if (i > 0) builder.Append(' ');
                string value = words[i].text;
                builder.Append(i == 0 && value.Length > 0 ? char.ToUpperInvariant(value[0]) + value.Substring(1) : value);
                if (words[i].category == WordCategory.Interjection) builder.Append('!');
            }
            if (words.Count > 0 && words[words.Count - 1].category != WordCategory.Interjection) builder.Append('.');
            return builder.ToString();
        }
    }
}
