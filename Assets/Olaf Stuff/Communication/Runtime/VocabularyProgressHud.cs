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
        [SerializeField] private Text categoryNotification;
        [SerializeField] private CanvasGroup categoryNotificationGroup;
        [SerializeField, Min(.5f)] private float categoryNotificationSeconds = 2.8f;
        private readonly Queue<WordCategory> unlockedCategories = new Queue<WordCategory>();
        private float categoryRemaining;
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
            vocabulary.CategoryUnlocked += EnqueueCategory;
            vocabulary.ProgressReset += ClearNotifications;
            displayedLevel = vocabulary.Level; Refresh(); experienceBar.SetValueWithoutNotify(targetProgress);
            notification.text = ""; notificationGroup.alpha = 0;
            if (categoryNotification != null) categoryNotification.text = "";
            if (categoryNotificationGroup != null) categoryNotificationGroup.alpha = 0;
        }
        private void OnDisable()
        {
            if (vocabulary != null) { vocabulary.Changed -= Refresh; vocabulary.Learned -= EnqueueWord; }
            if (vocabulary != null) { vocabulary.CategoryUnlocked -= EnqueueCategory; vocabulary.ProgressReset -= ClearNotifications; }
            ClearNotifications();
        }
        private void ClearNotifications()
        {
            learned.Clear(); queuedWordIds.Clear(); notificationRemaining = 0;
            unlockedCategories.Clear(); categoryRemaining = 0;
            if (notificationGroup != null) notificationGroup.alpha = 0;
            if (categoryNotificationGroup != null) categoryNotificationGroup.alpha = 0;
        }
        private void EnqueueCategory(WordCategory category) { unlockedCategories.Enqueue(category); }
        private void UpdateCategoryNotification()
        {
            if (categoryNotification == null || categoryNotificationGroup == null) return;
            if (categoryRemaining <= 0 && unlockedCategories.Count > 0)
            {
                categoryNotification.text = "New category unlocked: " + unlockedCategories.Dequeue();
                categoryRemaining = categoryNotificationSeconds;
            }
            if (categoryRemaining <= 0) { categoryNotificationGroup.alpha = 0; return; }
            categoryRemaining = Mathf.Max(0, categoryRemaining - Time.unscaledDeltaTime);
            float elapsed = categoryNotificationSeconds - categoryRemaining;
            categoryNotificationGroup.alpha = Mathf.Min(1, Mathf.Min(elapsed / .15f, categoryRemaining / .25f));
            categoryNotification.rectTransform.localScale = Vector3.one * Mathf.Lerp(.92f, 1, Mathf.Clamp01(elapsed / .2f));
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
            if (Time.timeScale <= 0) return;
            if (vocabulary == null) return;
            UpdateCategoryNotification();
            experienceBar.SetValueWithoutNotify(Mathf.MoveTowards(experienceBar.value, targetProgress, Time.unscaledDeltaTime * 1.5f));
            levelFlash = Mathf.Max(0, levelFlash - Time.unscaledDeltaTime);
            experienceFill.color = Color.Lerp(new Color(.48f, .22f, .8f), new Color(.86f, .66f, 1), levelFlash / .7f);
            if (notificationRemaining <= 0 && learned.Count > 0)
            {
                var word = learned.Dequeue(); queuedWordIds.Remove(word.id);
                notification.text = !string.IsNullOrEmpty(word.discoveryMessage) ? word.discoveryMessage : "New word learned: " + char.ToUpperInvariant(word.text[0]) + word.text.Substring(1) + " (" + word.category + ")";
                currentNotificationSeconds = word.storyOnly ? Mathf.Max(8f, notificationSeconds) : notificationSeconds;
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
