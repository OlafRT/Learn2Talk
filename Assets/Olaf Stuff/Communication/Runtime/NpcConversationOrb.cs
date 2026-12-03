using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(Image))]
    public sealed class NpcConversationOrb : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private WorldConversationInteraction interaction;
        [SerializeField] private ConversationView view;
        private Image graphic;
        private RectTransform rect;
        private ConversationPartner displayedPartner;
        private int heldPointer = int.MinValue;
        private bool held;
        public bool IsInteractable => graphic != null && graphic.enabled && graphic.raycastTarget &&
            displayedPartner != null && displayedPartner.CanTalk;
        public void Configure(WorldConversationInteraction worldInteraction, ConversationView dialogueView)
        { interaction = worldInteraction; view = dialogueView; }
        private void Awake() { graphic = GetComponent<Image>(); rect = (RectTransform)transform; }
        private void LateUpdate()
        {
            if (interaction == null || view == null) { graphic.enabled = false; return; }
            if (held && !view.IsPickingWord) { held = false; heldPointer = int.MinValue; }
            if (!held) displayedPartner = interaction.OrbPartner;
            bool visible = !held && displayedPartner != null && !view.IsPickingWord && interaction.InteractionCamera != null;
            if (visible)
            {
                Vector3 point = interaction.InteractionCamera.WorldToScreenPoint(displayedPartner.OrbPosition);
                visible = point.z > 0 && point.x >= 0 && point.y >= 0 && point.x <= Screen.width && point.y <= Screen.height;
                if (visible)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, point, null, out var local);
                    rect.anchoredPosition = local;
                    rect.localScale = Vector3.one * (1 + .06f * Mathf.Sin(Time.unscaledTime * 4));
                }
            }
            graphic.enabled = visible; graphic.raycastTarget = visible;
        }
        public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData data)
        {
            if (held || data.button != PointerEventData.InputButton.Left || displayedPartner == null) return;
            if (!interaction.BeginOrbHold(displayedPartner)) return;
            held = true; heldPointer = data.pointerId;
            if (!view.BeginWordPick(data)) { held = false; heldPointer = int.MinValue; return; }
            graphic.enabled = false; graphic.raycastTarget = false;
        }
        public void OnDrag(PointerEventData data)
        { if (held && data.pointerId == heldPointer) view.Wheel.OnDrag(data); }
        public void OnPointerUp(PointerEventData data)
        {
            if (!held || data.pointerId != heldPointer) return;
            held = false; heldPointer = int.MinValue;
            view.Wheel.OnPointerUp(data);
        }
        private void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
        private void OnDisable() { Cancel(); }
        private void Cancel()
        {
            if (!held) return;
            held = false; heldPointer = int.MinValue;
            if (view != null) view.Wheel.CancelHold();
        }
    }
}
