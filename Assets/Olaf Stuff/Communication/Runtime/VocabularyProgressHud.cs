using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    public sealed class VocabularyProgressHud : MonoBehaviour
    {
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private Slider experienceBar;
        [SerializeField] private Image experienceFill;
        [SerializeField] private Text experienceLabel;
        [SerializeField] private Text notification;
        [SerializeField] private CanvasGroup notificationGroup;
        [SerializeField, Min(.5f)] private float notificationSeconds = 2.8f;
        private readonly Queue<WordDefinition> learned = new Queue<WordDefinition>();
        private readonly HashSet<string> queuedWordIds = new HashSet<string>();
        private float notificationRemaining;
        private float currentNotificationSeconds;
        private float targetProgress, levelFlash;
        private int displayedLevel;
        public void Configure(PlayerVocabulary player, Slider bar, Image fill, Text label, Text popup, CanvasGroup popupGroup)
        { vocabulary = player; experienceBar = bar; experienceFill = fill; experienceLabel = label; notification = popup; notificationGroup = popupGroup; }
        private void OnEnable()
        {
            if (vocabulary == null) return;
            vocabulary.Initialize(); vocabulary.Changed += Refresh; vocabulary.Learned += EnqueueWord;
            displayedLevel = vocabulary.Level; Refresh(); experienceBar.SetValueWithoutNotify(targetProgress);
            notification.text = ""; notificationGroup.alpha = 0;
        }
        private void OnDisable()
        {
            if (vocabulary != null) { vocabulary.Changed -= Refresh; vocabulary.Learned -= EnqueueWord; }
            learned.Clear(); queuedWordIds.Clear(); notificationRemaining = 0;
            if (notificationGroup != null) notificationGroup.alpha = 0;
        }
        private void Refresh()
        {
            if (vocabulary.Level > displayedLevel) { levelFlash = .7f; experienceBar.SetValueWithoutNotify(0); }
            displayedLevel = vocabulary.Level; targetProgress = vocabulary.LevelProgress;
            experienceLabel.text = vocabulary.AtMaximumLevel ? $"Level {vocabulary.Level} - Max" :
                $"Level {vocabulary.Level}     {vocabulary.ExperienceInLevel} / {vocabulary.ExperienceToNextLevel} XP";
        }
        private void EnqueueWord(WordDefinition word)
        {
            if (word != null && queuedWordIds.Add(word.id)) learned.Enqueue(word);
        }
        private void Update()
        {
            if (vocabulary == null) return;
            experienceBar.SetValueWithoutNotify(Mathf.MoveTowards(experienceBar.value, targetProgress, Time.unscaledDeltaTime * 1.5f));
            levelFlash = Mathf.Max(0, levelFlash - Time.unscaledDeltaTime);
            experienceFill.color = Color.Lerp(new Color(.48f, .22f, .8f), new Color(.86f, .66f, 1), levelFlash / .7f);
            if (notificationRemaining <= 0 && learned.Count > 0)
            {
                var word = learned.Dequeue(); queuedWordIds.Remove(word.id);
                notification.text = !string.IsNullOrEmpty(word.discoveryMessage) ? word.discoveryMessage : "New word learned: " + char.ToUpperInvariant(word.text[0]) + word.text.Substring(1) + " (" + word.category + ")";
                currentNotificationSeconds = word.storyOnly ? Mathf.Max(4.5f, notificationSeconds) : notificationSeconds;
                notificationRemaining = currentNotificationSeconds;
            }
            if (notificationRemaining > 0)
            {
                notificationRemaining = Mathf.Max(0, notificationRemaining - Time.unscaledDeltaTime);
                float elapsed = currentNotificationSeconds - notificationRemaining;
                notificationGroup.alpha = Mathf.Min(1, Mathf.Min(elapsed / .15f, notificationRemaining / .25f));
                notification.rectTransform.localScale = Vector3.one * Mathf.Lerp(.92f, 1, Mathf.Clamp01(elapsed / .2f));
            }
            else notificationGroup.alpha = 0;
        }
    }
}
