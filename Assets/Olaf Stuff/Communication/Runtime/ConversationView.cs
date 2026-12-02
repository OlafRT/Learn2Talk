using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Learn2Talk.Communication
{
    public sealed class ConversationView : MonoBehaviour
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private DialogueWheel wheel;
        [SerializeField] private Slider timer;
        [SerializeField] private Text sentence, reply, feedback;
        [SerializeField] private Image[] orbs;
        [SerializeField] private Text[] categoryLabels;
        [SerializeField] private Text[] wordLabels = new Text[0];
        [SerializeField, Min(1)] private int wordFontSize = 28;
        [Header("Wheel sounds")]
        [SerializeField] private AudioSource wheelAudio;
        [SerializeField] private AudioClip wheelOpenSound, wordSelectedSound;
        [SerializeField, Range(0, 1)] private float wheelSoundVolume = .8f;
        [SerializeField] private Vector3 npcReplyOffset = new Vector3(0, 1.65f, 0);
        private WorldConversationInteraction worldInteraction;
        private Camera fallbackCamera;
        private Canvas canvas;
        private bool ownsCursor;
        private bool previousCursorVisible;
        private CursorLockMode previousCursorLock;
        private float[] popStarted;
        private int displayedWords;
        public bool IsPickingWord { get; private set; }
        public DialogueWheel Wheel => wheel;

        public void Configure(ConversationController controller, DialogueWheel radialWheel, Slider timeSlider,
            Text sentenceText, Text replyText, Text feedbackText, Image[] slotOrbs, Text[] labels, Text[] chosenWordLabels = null)
        {
            conversation = controller; wheel = radialWheel; timer = timeSlider;
            sentence = sentenceText; reply = replyText; feedback = feedbackText;
            orbs = slotOrbs; categoryLabels = labels;
            if (chosenWordLabels != null) wordLabels = chosenWordLabels;
        }
        private void OnEnable()
        {
            canvas = GetComponent<Canvas>();
            if (conversation == null) { if (canvas != null) canvas.enabled = false; return; }
            conversation.Vocabulary.Initialize();
            worldInteraction = conversation.GetComponent<WorldConversationInteraction>();
            fallbackCamera = Camera.main;
            conversation.Changed += Refresh;
            conversation.Vocabulary.Changed += Refresh;
            wheel.Released += OnWordReleased;
            popStarted = new float[orbs.Length];
            for (int i = 0; i < popStarted.Length; i++) popStarted[i] = -1;
            Refresh();
        }
        private void OnDisable()
        {
            if (conversation != null)
            {
                conversation.Changed -= Refresh;
                conversation.Vocabulary.Changed -= Refresh;
            }
            if (canvas != null) canvas.enabled = false;
            if (wheel != null) wheel.Released -= OnWordReleased;
            IsPickingWord = false;
            RestoreCursor();
        }
        private void Update()
        {
            PositionNpcReply();
            if (conversation != null && timer != null) timer.SetValueWithoutNotify(conversation.TimeFraction);
            if (popStarted == null) return;
            for (int i = 0; i < orbs.Length; i++)
            {
                float t = (Time.unscaledTime - popStarted[i]) / .22f;
                float scale = popStarted[i] >= 0 && t < 1 ? 1 + .5f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) : 1;
                orbs[i].rectTransform.localScale = Vector3.one * scale;
            }
        }
        private void PositionNpcReply()
        {
            if (conversation == null || reply == null) return;
            var camera = worldInteraction != null ? worldInteraction.InteractionCamera : fallbackCamera;
            var speaker = conversation.Partner;
            bool visible = conversation.State == ConversationState.Result && speaker != null && speaker.isActiveAndEnabled && camera != null && string.IsNullOrEmpty(speaker.AmbientReply);
            if (visible)
            {
                Vector3 point = camera.WorldToScreenPoint(speaker.transform.TransformPoint(npcReplyOffset));
                visible = point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
                if (visible)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)reply.rectTransform.parent, point,
                        canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
                    reply.rectTransform.localPosition = new Vector3(local.x, local.y, 0);
                }
            }
            reply.enabled = visible;
        }
        public bool BeginWordPick(PointerEventData data)
        {
            if (conversation.State != ConversationState.PlayerTurn || IsPickingWord) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)wheel.rectTransform.parent,
                data.position, data.pressEventCamera, out var localPoint);
            wheel.rectTransform.localPosition = new Vector3(localPoint.x, localPoint.y, 0);
            IsPickingWord = true; Refresh();
            if (wheel.BeginHold(data)) { PlayWheelSound(wheelOpenSound); return true; }
            IsPickingWord = false; Refresh(); return false;
        }
        private void OnWordReleased(bool accepted)
        { if (accepted) PlayWheelSound(wordSelectedSound); IsPickingWord = false; Refresh(); }
        private void PlayWheelSound(AudioClip clip)
        { if (wheelAudio != null && clip != null) wheelAudio.PlayOneShot(clip, wheelSoundVolume); }
        private void Refresh()
        {
            var state = conversation.State;
            bool visible = state != ConversationState.Idle;
            bool choosing = state == ConversationState.PlayerTurn;
            if (!choosing) IsPickingWord = false;
            if (conversation.Sentence.Count < displayedWords) displayedWords = 0;
            if (popStarted != null && conversation.Sentence.Count > displayedWords)
                for (int i = displayedWords; i < conversation.Sentence.Count && i < popStarted.Length; i++) popStarted[i] = Time.unscaledTime;
            displayedWords = conversation.Sentence.Count;
            if (canvas != null) canvas.enabled = visible;
            if (choosing && !ownsCursor)
            {
                previousCursorVisible = Cursor.visible; previousCursorLock = Cursor.lockState; ownsCursor = true;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
            else if (!choosing) RestoreCursor();
            wheel.gameObject.SetActive(choosing && IsPickingWord);
            timer.gameObject.SetActive(choosing);
            sentence.text = wordLabels.Length == 0 && visible && !choosing ? ConversationController.Format(conversation.Sentence) : "";
            reply.text = state == ConversationState.Result ? conversation.Npc.displayName + ": " + conversation.Reply : "";
            PositionNpcReply();
            if (feedback != null) { feedback.text = ""; feedback.gameObject.SetActive(false); }
            int slots = Mathf.Min(conversation.TurnWordSlots, orbs.Length);
            float rowWidth = Mathf.Max(1, ((RectTransform)transform).rect.width - 80);
            float minimumCellWidth = Mathf.Min(80, rowWidth / Mathf.Max(1, slots));
            var cellWidths = new float[slots];
            for (int i = 0; i < wordLabels.Length; i++)
            {
                wordLabels[i].resizeTextForBestFit = false;
                wordLabels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                wordLabels[i].verticalOverflow = VerticalWrapMode.Truncate;
                wordLabels[i].text = i < conversation.Sentence.Count ? conversation.Sentence[i].text.ToUpperInvariant() : "";
            }
            // Measure whole words, then shrink the entire row together only if it exceeds the available width.
            float totalWidth;
            int sharedFontSize = Mathf.Max(1, wordFontSize);
            do
            {
                totalWidth = 0;
                for (int i = 0; i < slots; i++)
                {
                    float width = 0;
                    if (i < wordLabels.Length)
                    {
                        wordLabels[i].fontSize = sharedFontSize;
                        width = wordLabels[i].preferredWidth;
                    }
                    cellWidths[i] = Mathf.Max(minimumCellWidth, width + 24);
                    totalWidth += cellWidths[i];
                }
                if (totalWidth <= rowWidth || sharedFontSize <= 1) break;
                sharedFontSize--;
            } while (true);
            float cellLeft = -totalWidth * .5f;
            for (int i = 0; i < orbs.Length; i++)
            {
                bool showSlot = visible && i < slots;
                float cellWidth = i < slots ? cellWidths[i] : minimumCellWidth;
                float x = cellLeft + cellWidth * .5f;
                if (i < slots) cellLeft += cellWidth;
                orbs[i].gameObject.SetActive(showSlot);
                orbs[i].rectTransform.anchorMin = orbs[i].rectTransform.anchorMax = new Vector2(.5f, 0);
                orbs[i].rectTransform.anchoredPosition = new Vector2(x, 76);
                orbs[i].color = i < conversation.Sentence.Count ? new Color(0.98f, 0.72f, 0.31f) : new Color(0.28f, 0.39f, 0.48f);
                if (i < wordLabels.Length)
                {
                    var label = wordLabels[i];
                    label.gameObject.SetActive(showSlot);
                    label.rectTransform.anchoredPosition = new Vector2(x, 128);
                    label.fontSize = sharedFontSize;
                    label.rectTransform.sizeDelta = new Vector2(cellWidth - 12, 48);
                }
            }
            for (int i = 0; i < categoryLabels.Length; i++)
                categoryLabels[i].color = conversation.Vocabulary.CanUseCategory((WordCategory)i) ? Color.white : new Color(0.4f, 0.46f, 0.52f);
            wheel.Refresh();
        }
        private void RestoreCursor()
        {
            if (!ownsCursor) return;
            Cursor.lockState = previousCursorLock; Cursor.visible = previousCursorVisible; ownsCursor = false;
        }
    }
}
