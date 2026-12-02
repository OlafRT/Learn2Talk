using System;
using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum DaycareStage { FindingWords, ClueGiven, RemoteFound, PowerLearned, Escaped, WatchingTelevision }

    // Story decisions use word identities, not the displayed/randomly punctuated sentence.
    public sealed class DaycareStory : MonoBehaviour
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private Transform player;
        [SerializeField] private ConversationPartner clueGiver, daycareWorker;
        [SerializeField] private GameObject remote;
        [SerializeField] private Transform remoteHand;
        [SerializeField] private Vector3 heldRemoteScale = new Vector3(.16f, .08f, .38f);
        [SerializeField] private HingedExitDoor exitDoor;
        [SerializeField] private WordDefinition powerWord;
        [SerializeField] private WinScreen winScreen;
        [SerializeField] private Behaviour[] disableOnEnding = new Behaviour[0];
        private readonly List<KeyValuePair<Behaviour, bool>> endingControls = new List<KeyValuePair<Behaviour, bool>>();
        private Transform remoteWorldParent;
        private Vector3 remoteWorldPosition, remoteWorldScale;
        private Quaternion remoteWorldRotation;
        private bool capturedRemote;
        public bool HasRemote => Stage >= DaycareStage.RemoteFound;
        public bool IsTelevisionOn => Stage == DaycareStage.WatchingTelevision || Stage == DaycareStage.PowerLearned || Stage == DaycareStage.Escaped;
        public DaycareStage Stage { get; private set; }
        public bool WorkerIsStunned => daycareWorker != null && daycareWorker.TryGetComponent<NpcNonverbalResponse>(out var body) && body.IsIncapacitated;
        public bool WorkerHasFainted => daycareWorker != null && daycareWorker.TryGetComponent<NpcNonverbalResponse>(out var body) && body.BodyState == NpcBodyState.Fainted;
        private void OnEnable() { if (vocabulary != null) vocabulary.ProgressReset += ResetStory; }
        private void OnDisable()
        {
            if (vocabulary != null) vocabulary.ProgressReset -= ResetStory;
            RestoreControls();
        }

        private void Start()
        {
            CaptureRemote();
            vocabulary.Initialize();
            Stage = DaycareStage.FindingWords;
            ApplyStage();
        }
        private void Update()
        {
            if (exitDoor != null) exitDoor.SetOpen(Stage == DaycareStage.Escaped || Stage == DaycareStage.PowerLearned && WorkerHasFainted);
        }
        public void ProcessSentence(ConversationController controller)
        {
            if (Stage == DaycareStage.Escaped) return;
            if (controller.Partner == daycareWorker && Stage == DaycareStage.PowerLearned && ContainsPowerWord(controller.Sentence))
            {
                if (daycareWorker.TryGetComponent<NpcNonverbalResponse>(out var body)) body.SetPanicOrigin(exitDoor != null ? exitDoor.transform : null);
                controller.SetReplyOverride(new List<WordDefinition>(), NpcReaction.Stunned);
                return;
            }
            bool asksRemote = false;
            foreach (var word in controller.Sentence)
            { asksRemote |= Is(word, "remote"); }
            if (controller.Partner != clueGiver || !asksRemote || HasRemote) return;
            if (Stage < DaycareStage.ClueGiven) Advance(DaycareStage.ClueGiven);
            var clue = new List<WordDefinition>();
            // Deliberately toddler-like, varied clues pointing at the real table.
            foreach (string text in UnityEngine.Random.value < .5f ? new[] { "remote", "under", "table" } : new[] { "remote", "sleep", "under", "table" })
            {
                var word = clueGiver.Personality.vocabulary.Find(w => w != null && Is(w, text));
                if (word != null) clue.Add(word);
            }
            controller.SetReplyOverride(clue, NpcReaction.Friendly);
        }
        public bool TryUse(StoryObjectKind kind, Transform actor)
        {
            if (!CanUse(kind, actor)) return false;
            if (kind == StoryObjectKind.Remote)
            { Advance(DaycareStage.RemoteFound); return true; }
            if (kind == StoryObjectKind.Television)
            {
                Advance(DaycareStage.WatchingTelevision); return true;
            }
            if (kind == StoryObjectKind.Exit)
            { conversation.EndConversation(); Advance(DaycareStage.Escaped); return true; }
            return false;
        }
        public bool CompleteTelevisionVideo()
        {
            if (Stage != DaycareStage.WatchingTelevision) return false;
            vocabulary.Learn(powerWord);
            foreach (var word in vocabulary.Database.words)
                if (word != powerWord && word.storyOnly && Is(word, powerWord.text)) vocabulary.Learn(word, false);
            if (player.TryGetComponent<WordVoicePlayer>(out var voice)) voice.PlayWord(powerWord);
            Advance(DaycareStage.PowerLearned); return true;
        }
        public void CancelTelevisionVideo()
        { if (Stage == DaycareStage.WatchingTelevision) Advance(DaycareStage.RemoteFound); }
        public bool CanUse(StoryObjectKind kind, Transform actor)
        {
            if (actor != player || Stage == DaycareStage.Escaped) return false;
            switch (kind)
            {
                case StoryObjectKind.Remote: return !HasRemote;
                case StoryObjectKind.Television: return Stage == DaycareStage.RemoteFound;
                case StoryObjectKind.Exit: return Stage == DaycareStage.PowerLearned && WorkerHasFainted && exitDoor != null && exitDoor.IsPassable;
                default: return false;
            }
        }
        private void Advance(DaycareStage stage)
        { Stage = stage; ApplyStage(); }
        private void ApplyStage()
        {
            PresentRemote();
            if (winScreen != null) { if (Stage == DaycareStage.Escaped) winScreen.Show(); else winScreen.Hide(); }
            if (Stage != DaycareStage.Escaped) { RestoreControls(); return; }
            if (endingControls.Count > 0) return;
            foreach (var behaviour in disableOnEnding)
            {
                if (behaviour == null || behaviour == this) continue;
                endingControls.Add(new KeyValuePair<Behaviour, bool>(behaviour, behaviour.enabled));
                behaviour.enabled = false;
            }
        }
        private void RestoreControls()
        {
            foreach (var state in endingControls) if (state.Key != null) state.Key.enabled = state.Value;
            endingControls.Clear();
        }
        private void CaptureRemote()
        {
            if (capturedRemote || remote == null) return;
            capturedRemote = true;
            remoteWorldParent = remote.transform.parent; remoteWorldPosition = remote.transform.localPosition;
            remoteWorldRotation = remote.transform.localRotation; remoteWorldScale = remote.transform.localScale;
        }
        private void PresentRemote()
        {
            if (remote == null) return;
            CaptureRemote(); remote.SetActive(true);
            foreach (var collider in remote.GetComponentsInChildren<Collider>()) collider.enabled = !HasRemote;
            if (HasRemote && remoteHand != null)
            {
                remote.transform.SetParent(remoteHand, false);
                remote.transform.localPosition = Vector3.zero;
                remote.transform.localRotation = Quaternion.Euler(65, 0, -20);
                remote.transform.localScale = heldRemoteScale;
            }
            else
            {
                remote.transform.SetParent(remoteWorldParent, false);
                remote.transform.localPosition = remoteWorldPosition;
                remote.transform.localRotation = remoteWorldRotation;
                remote.transform.localScale = remoteWorldScale;
            }
        }
        public void ResetStory()
        { Stage = DaycareStage.FindingWords; ApplyStage(); }
        private bool ContainsPowerWord(IReadOnlyList<WordDefinition> words)
        {
            foreach (var word in words) if (word == powerWord || word.storyOnly && Is(word, powerWord.text)) return true;
            return false;
        }
        private static bool Is(WordDefinition word, string text) => string.Equals(word.text, text, StringComparison.OrdinalIgnoreCase);
    }
}
