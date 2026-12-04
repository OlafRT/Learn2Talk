using System.Collections.Generic;
using UnityEngine;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class WordVoicePlayer : MonoBehaviour
    {
        [SerializeField] private ConversationSettings settings;
        private readonly Queue<WordDefinition> pending = new Queue<WordDefinition>();
        private AudioSource source;
        public bool IsBusy => pending.Count > 0 || source != null && source.isPlaying;
        private void Awake()
        {
            source = GetComponent<AudioSource>(); source.playOnAwake = false; source.loop = false;
        }
        public void PlayWord(WordDefinition word)
        {
            if (word != null && word.voiceClip != null) pending.Enqueue(word);
        }
        public float PlayWords(IReadOnlyList<WordDefinition> words)
        {
            float duration = 0;
            foreach (var word in words)
                if (word != null && word.voiceClip != null) { PlayWord(word); duration += word.voiceClip.length; }
            return duration;
        }
        private void Update()
        {
            if (Time.timeScale <= 0 || source == null || source.isPlaying || pending.Count == 0) return;
            source.clip = pending.Dequeue().voiceClip;
            float gain = settings != null ? Mathf.Pow(10, settings.voiceGainDecibels / 20) : 1;
            source.PlayOneShot(source.clip, gain);
        }
        public void StopSpeech() { pending.Clear(); if (source != null) source.Stop(); }
        private void OnDisable() { StopSpeech(); }
    }
}
