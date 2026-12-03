using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Learn2Talk.Communication
{
    [DefaultExecutionOrder(300)]
    public sealed class GameCursor : MonoBehaviour
    {
        [SerializeField] private Texture2D image;
        [SerializeField] private Vector2 hotspot = new Vector2(26, 5);
        [SerializeField] private Texture2D selectImage;
        [SerializeField] private Vector2 selectHotspot = new Vector2(26, 5);
        [SerializeField] private WorldConversationInteraction interaction;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private PointerEventData pointer;
        private EventSystem pointerEvents;
        public bool IsSelecting { get; private set; }

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsSelecting = false;
            Cursor.SetCursor(image, hotspot, CursorMode.Auto);
        }
        private void LateUpdate()
        {
            var mouse = Mouse.current;
            bool selecting = selectImage != null && mouse != null && Application.isFocused && IsHoveringInteractable(mouse.position.ReadValue());
            if (selecting == IsSelecting) return;
            IsSelecting = selecting;
            Cursor.SetCursor(selecting ? selectImage : image, selecting ? selectHotspot : hotspot, CursorMode.Auto);
        }
        public bool IsHoveringInteractable(Vector2 position)
        {
            if (position.x < 0 || position.y < 0 || position.x > Screen.width || position.y > Screen.height) return false;
            var events = EventSystem.current;
            if (events != null)
            {
                if (pointer == null || pointerEvents != events) { pointer = new PointerEventData(events); pointerEvents = events; }
                pointer.position = position;
                uiHits.Clear(); events.RaycastAll(pointer, uiHits);
                if (uiHits.Count > 0)
                {
                    var target = uiHits[0].gameObject;
                    var npc = target.GetComponentInParent<NpcConversationOrb>();
                    if (npc != null) return npc.IsInteractable;
                    var story = target.GetComponentInParent<StoryInteractionOrb>();
                    if (story != null) return story.IsVisible;
                    var wheel = target.GetComponentInParent<DialogueWheel>();
                    if (wheel != null) return wheel.CanSelectAt(position, uiHits[0].module.eventCamera);
                    var button = target.GetComponentInParent<Selectable>();
                    return button != null && button.IsActive() && button.IsInteractable();
                }
            }
            return interaction != null && interaction.InteractionCamera != null && interaction.CanHoverStoryObject(interaction.InteractionCamera.ScreenPointToRay(position));
        }

        private void OnDisable()
        {
            IsSelecting = false;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
