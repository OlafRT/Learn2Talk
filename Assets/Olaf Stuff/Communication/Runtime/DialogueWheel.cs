using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DialogueWheel : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private Text centerLabel;
        [SerializeField] private Color normalColor = new Color(0.16f, 0.24f, 0.33f);
        [SerializeField] private Color highlightColor = new Color(0.98f, 0.72f, 0.31f);
        [SerializeField] private Color disabledColor = new Color(0.10f, 0.14f, 0.20f);
        private int highlighted = -1;
        private int pointerId = int.MinValue;
        private bool dragging;
        private Vector2 holdStart;
        private bool moved;
        public bool IsDragging => dragging;
        public event Action<bool> Released;
        public void Configure(ConversationController controller, Text label) { conversation = controller; centerLabel = label; }
        public void Refresh()
        {
            if (conversation == null || conversation.State != ConversationState.PlayerTurn)
            { dragging = false; highlighted = -1; pointerId = int.MinValue; }
            SetVerticesDirty(); UpdateLabel();
        }
        public static int CategoryAt(Vector2 localPoint, float outerRadius, float deadZone = 0.23f)
        {
            if (outerRadius <= 0 || localPoint.magnitude < outerRadius * deadZone || localPoint.magnitude > outerRadius * 1.12f) return -1;
            float clockwiseFromTop = Mathf.Repeat(Mathf.Atan2(localPoint.x, localPoint.y) * Mathf.Rad2Deg + 20, 360);
            return Mathf.FloorToInt(clockwiseFromTop / 40);
        }
        public void OnPointerDown(PointerEventData data)
        {
            // Holds originate on the NPC orb, which owns and forwards the complete pointer gesture.
        }
        public bool BeginHold(PointerEventData data)
        {
            if (conversation == null || conversation.State != ConversationState.PlayerTurn || dragging || data.button != PointerEventData.InputButton.Left) return false;
            dragging = true; moved = false; holdStart = data.position; pointerId = data.pointerId;
            highlighted = -1; SetVerticesDirty(); return true;
        }
        public void OnDrag(PointerEventData data)
        {
            if (!dragging || pointerId != data.pointerId) return;
            moved |= (data.position - holdStart).sqrMagnitude >= 64;
            if (moved) Track(data);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (!dragging || pointerId != data.pointerId) return;
            moved |= (data.position - holdStart).sqrMagnitude >= 64;
            if (moved) Track(data);
            int selected = moved ? highlighted : -1; dragging = false; highlighted = -1; pointerId = int.MinValue;
            bool accepted = selected >= 0 && conversation.State == ConversationState.PlayerTurn && conversation.SelectCategory((WordCategory)selected);
            SetVerticesDirty(); UpdateLabel();
            Released?.Invoke(accepted);
        }
        public void OnCancel(BaseEventData data) { CancelHold(); }
        private void OnApplicationFocus(bool focus) { if (!focus) CancelHold(); }
        public void CancelHold() { bool held = dragging; CancelDrag(); if (held) Released?.Invoke(false); }
        protected override void OnDisable() { CancelDrag(); base.OnDisable(); }
        private void CancelDrag()
        { dragging = false; highlighted = -1; pointerId = int.MinValue; SetVerticesDirty(); UpdateLabel(); }
        private void Track(PointerEventData data)
        {
            highlighted = CategoryAtScreenPoint(data.position, data.pressEventCamera);
            SetVerticesDirty(); UpdateLabel();
        }
        private int CategoryAtScreenPoint(Vector2 position, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, position, eventCamera, out var point);
            return CategoryAt(point - rectTransform.rect.center, Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f);
        }
        public bool CanSelectAt(Vector2 position, Camera eventCamera)
        {
            int category = CategoryAtScreenPoint(position, eventCamera);
            return isActiveAndEnabled && category >= 0 && conversation != null && conversation.State == ConversationState.PlayerTurn &&
                conversation.Vocabulary.CanUseCategory((WordCategory)category);
        }
        private void UpdateLabel()
        {
            if (centerLabel == null) return;
            centerLabel.text = "";
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            Vector2 center = rectTransform.rect.center;
            for (int sector = 0; sector < 9; sector++)
            {
                bool available = conversation != null && conversation.State == ConversationState.PlayerTurn && conversation.Vocabulary.CanUseCategory((WordCategory)sector);
                Color tint = !available ? disabledColor : sector == highlighted ? highlightColor : normalColor;
                for (int step = 0; step < 12; step++)
                {
                    float a = (sector * 40 - 19 + step * 38f / 12) * Mathf.Deg2Rad;
                    float b = (sector * 40 - 19 + (step + 1) * 38f / 12) * Mathf.Deg2Rad;
                    Vector2 da = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    Vector2 db = new Vector2(Mathf.Sin(b), Mathf.Cos(b));
                    int start = mesh.currentVertCount;
                    mesh.AddVert(center + da * radius * 0.26f, tint, Vector2.zero);
                    mesh.AddVert(center + da * radius, tint, Vector2.zero);
                    mesh.AddVert(center + db * radius, tint, Vector2.zero);
                    mesh.AddVert(center + db * radius * 0.26f, tint, Vector2.zero);
                    mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }
    }
}
