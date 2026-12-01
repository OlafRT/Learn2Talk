using System;
using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public sealed class SentenceResult
    {
        public float structure, emotionalFit, total;
        public EmotionValues emotions;
        public string feedback;
    }

    // A small English grammar, not a semantic/AI language model. Absurd grammatical sentences are intentional.
    public static class SentenceScorer
    {
        public static SentenceResult Evaluate(IReadOnlyList<WordDefinition> words, EmotionValues preferences, float structureWeight, int languageLevel = 9)
        {
            var result = new SentenceResult();
            if (words.Count == 0) { result.feedback = "No words this turn."; return result; }
            foreach (var word in words) if (word == null) throw new ArgumentException("Sentence contains a missing word.");
            var parser = new Parser(words);
            bool complete = parser.Sentence();
            result.structure = complete ? (words.Count == 1 ? 80 : 100) : Mathf.Min(60, 60f * parser.Furthest / words.Count);
            if (languageLevel <= 4 && IsDevelopmentalPhrase(words, languageLevel)) result.structure = 100;
            result.feedback = complete ? "Recognizable sentence structure." : "Try a subject + verb, then what or where. Check verb forms too.";
            foreach (var word in words) result.emotions += word.emotions;
            float emotionTotal = result.emotions.Sum;
            float fit = 0;
            if (emotionTotal > 0)
                for (int i = 0; i < 6; i++) fit += result.emotions[(Emotion)i] * preferences[(Emotion)i];
            result.emotionalFit = emotionTotal > 0 ? Mathf.Clamp(fit / emotionTotal * 10, 0, 100) : 50;
            float weight = Mathf.Clamp(structureWeight, 0.51f, 1);
            result.total = result.structure * weight + result.emotionalFit * (1 - weight);
            return result;
        }
        private static bool IsDevelopmentalPhrase(IReadOnlyList<WordDefinition> words, int level)
        {
            int preposition = -1;
            for (int i = 0; i < words.Count; i++)
            {
                if (ConversationSettings.UnlockLevel(words[i].category) > level) return false;
                if (words[i].category != WordCategory.Preposition) continue;
                if (preposition >= 0) return false;
                preposition = i;
            }
            return preposition < 0 ? EarlyClause(words, 0, words.Count) :
                EarlyClause(words, 0, preposition) && EarlyNounPhrase(words, preposition + 1, words.Count);
        }
        private static bool EarlyClause(IReadOnlyList<WordDefinition> words, int start, int end)
        {
            int verb = -1;
            for (int i = start; i < end; i++)
                if (words[i].category == WordCategory.Verb) { if (verb >= 0) return false; verb = i; }
            if (verb < 0) return EarlyNounPhrase(words, start, end);
            return EarlyNounPhrase(words, start, verb) && (verb + 1 == end || EarlyNounPhrase(words, verb + 1, end));
        }
        private static bool EarlyNounPhrase(IReadOnlyList<WordDefinition> words, int start, int end)
        {
            int nouns = 0;
            for (int i = start; i < end; i++)
            {
                if (words[i].category == WordCategory.Noun) nouns++;
                else if (words[i].category != WordCategory.Adjective) return false;
            }
            return nouns == 1;
        }

        private sealed class Parser
        {
            private readonly IReadOnlyList<WordDefinition> words;
            private int position;
            public int Furthest { get; private set; }
            public Parser(IReadOnlyList<WordDefinition> input) { words = input; }
            private bool Is(WordCategory category) => position < words.Count && words[position].category == category;
            private WordDefinition Take() { var word = words[position++]; Furthest = Math.Max(Furthest, position); return word; }
            public bool Sentence()
            {
                if (Is(WordCategory.Interjection)) { Take(); if (position == words.Count) return true; }
                if (!Clause()) return false;
                while (Is(WordCategory.Conjunction)) { Take(); if (!Clause()) return false; }
                return position == words.Count;
            }
            private bool Clause()
            {
                if (!NounPhrase(true, out var subject)) return false;
                while (Is(WordCategory.Adverb)) Take();
                if (!Is(WordCategory.Verb)) return false;
                var verb = Take();
                if (!AcceptsSubject(verb, subject)) return false;
                while (Is(WordCategory.Adverb)) Take();
                int afterVerb = position;
                if ((verb.verbUse & VerbUse.Transitive) != 0 && NounPhrase(false, out _))
                { if (FinishPredicate()) return true; }
                position = afterVerb;
                if ((verb.verbUse & VerbUse.Linking) != 0)
                {
                    bool complement = false;
                    if (Is(WordCategory.Adjective)) { while (Is(WordCategory.Adjective)) Take(); complement = true; }
                    else if (Is(WordCategory.Preposition)) complement = PrepositionalPhrase();
                    else complement = NounPhrase(false, out _);
                    if (complement && FinishPredicate()) return true;
                }
                position = afterVerb;
                return (verb.verbUse & VerbUse.Intransitive) != 0 && FinishPredicate();
            }
            private bool FinishPredicate()
            {
                while (Is(WordCategory.Adverb)) Take();
                while (Is(WordCategory.Preposition)) if (!PrepositionalPhrase()) return false;
                while (Is(WordCategory.Adverb)) Take();
                return position == words.Count || Is(WordCategory.Conjunction);
            }
            private bool PrepositionalPhrase()
            { Take(); return NounPhrase(false, out _); }
            private bool NounPhrase(bool subject, out WordDefinition head)
            {
                head = null;
                if (Is(WordCategory.Pronoun))
                {
                    head = Take();
                    return head.pronounCase == PronounCase.Both || head.pronounCase == (subject ? PronounCase.Subject : PronounCase.Object);
                }
                WordDefinition determiner = Is(WordCategory.Determiner) ? Take() : null;
                while (Is(WordCategory.Adjective)) Take();
                if (!Is(WordCategory.Noun)) return false;
                head = Take();
                if (determiner == null) return head.canStandAlone || head.number == GrammaticalNumber.Plural;
                return determiner.determinerNumber == GrammaticalNumber.Any || head.number == GrammaticalNumber.Any ||
                    determiner.determinerNumber == head.number;
            }
            private static bool AcceptsSubject(WordDefinition verb, WordDefinition subject)
            {
                if (string.IsNullOrWhiteSpace(verb.acceptedSubjects)) return true;
                foreach (string accepted in verb.acceptedSubjects.Split('|'))
                {
                    if (string.Equals(accepted.Trim(), subject.text, StringComparison.OrdinalIgnoreCase)) return true;
                    if (accepted.Trim() == "singular" && subject.number == GrammaticalNumber.Singular) return true;
                    if (accepted.Trim() == "plural" && subject.number == GrammaticalNumber.Plural) return true;
                }
                return false;
            }
        }
    }
}
