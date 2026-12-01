using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(Image))]
    public sealed class StoryInteractionOrb : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private WorldConversationInteraction interaction;
        [SerializeField] private StoryInteractable target;
        private Image graphic;
        private RectTransform rect;
        public bool IsVisible => graphic != null && graphic.enabled;
        public void Configure(WorldConversationInteraction worldInteraction, StoryInteractable item)
        { interaction = worldInteraction; target = item; }
        private void Awake() { graphic = GetComponent<Image>(); rect = (RectTransform)transform; }
        private void LateUpdate()
        {
            bool visible = interaction != null && target != null && target.ShowsOrb && interaction.CanUseStoryObject(target) && interaction.InteractionCamera != null;
            if (visible)
            {
                Vector3 point = interaction.InteractionCamera.WorldToScreenPoint(target.OrbPosition);
                visible = point.z > 0 && point.x >= 0 && point.y >= 0 && point.x <= Screen.width && point.y <= Screen.height;
                if (visible)
                {
                    var canvas = GetComponentInParent<Canvas>();
                    var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, point, uiCamera, out var local);
                    rect.anchoredPosition = local;
                    rect.localScale = Vector3.one * (1 + .06f * Mathf.Sin(Time.unscaledTime * 4));
                }
            }
            graphic.enabled = visible; graphic.raycastTarget = visible;
        }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !IsVisible) return;
            if (interaction.TryUseStoryObject(target)) { graphic.enabled = false; graphic.raycastTarget = false; }
        }
        private void OnDisable()
        { if (graphic != null) { graphic.enabled = false; graphic.raycastTarget = false; } }
    }
}
