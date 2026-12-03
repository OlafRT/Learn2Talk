using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Learn2Talk.Communication
{
    public sealed class WorldConversationInteraction : MonoBehaviour
    {
        [SerializeField] private ConversationController conversation;
        [SerializeField] private Camera interactionCamera;
        [SerializeField] private Transform playerOrigin;
        [SerializeField, Min(.1f)] private float interactionDistance = 3;
        [SerializeField] private LayerMask interactionLayers = ~0;
        private readonly Collider[] nearby = new Collider[64];
        private readonly RaycastHit[] visibilityHits = new RaycastHit[64];
        private ConversationPartner nearestPartner, activePartner;
        private float nextScan;
        public Camera InteractionCamera => interactionCamera;
        public ConversationPartner OrbPartner => conversation == null ? null : (conversation.State == ConversationState.Idle || conversation.State == ConversationState.Result) ?
            nearestPartner != null && nearestPartner.CanTalk ? nearestPartner : null :
            conversation.State == ConversationState.PlayerTurn && activePartner != null && activePartner.CanTalk ? activePartner : null;
        public void Configure(ConversationController controller, Camera camera, Transform origin = null)
        { conversation = controller; interactionCamera = camera; playerOrigin = origin; }
        private void Start() { if (interactionCamera == null) interactionCamera = Camera.main; }
        private Vector3 Origin => playerOrigin != null ? playerOrigin.position : interactionCamera != null ? interactionCamera.transform.position : transform.position;
        private void Update()
        {
            if (conversation == null) return;
            if (conversation.IsConversationActive)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) conversation.EndConversation();
                if (conversation.State == ConversationState.PlayerTurn) return;
            }
            activePartner = null;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && interactionCamera != null &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                var ray = interactionCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                var item = TryWorldHit(ray, 100, out var hit) ? hit.collider.GetComponentInParent<StoryInteractable>() : null;
                if (item != null) TryUseStoryObject(item);
            }
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + .1f; FindNearbyPartner(); }
        }
        public void FindNearbyPartner()
        {
            nearestPartner = null;
            int count = Physics.OverlapSphereNonAlloc(Origin, interactionDistance, nearby, interactionLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var partner = nearby[i].GetComponentInParent<ConversationPartner>();
                if (partner == null || partner.Controller != conversation || !partner.CanTalk || partner.Personality == null) continue;
                float distance = (nearby[i].ClosestPoint(Origin) - Origin).sqrMagnitude;
                if (distance < best && HasLineOfSight(partner)) { best = distance; nearestPartner = partner; }
            }
        }
        private bool HasLineOfSight(ConversationPartner partner)
        {
            if (interactionCamera == null) return true;
            Vector3 direction = partner.transform.position - interactionCamera.transform.position;
            return TryWorldHit(new Ray(interactionCamera.transform.position, direction.normalized), direction.magnitude + .1f, out var hit)
                && hit.collider.GetComponentInParent<ConversationPartner>() == partner;
        }
        private bool TryWorldHit(Ray ray, float distance, out RaycastHit nearestHit)
        {
            nearestHit = default; float nearestDistance = float.MaxValue;
            int count = Physics.RaycastNonAlloc(ray, visibilityHits, distance, interactionLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = visibilityHits[i];
                // The follow camera sees through its own player, but never through scenery or another NPC.
                if (playerOrigin != null && hit.collider.transform.IsChildOf(playerOrigin)) continue;
                if (hit.distance < nearestDistance) { nearestHit = hit; nearestDistance = hit.distance; }
            }
            return nearestDistance < float.MaxValue;
        }
        public bool CanUseStoryObject(StoryInteractable item)
        {
            if (!isActiveAndEnabled || conversation == null || conversation.State == ConversationState.PlayerTurn || item == null || !item.CanUse(playerOrigin)) return false;
            if (interactionCamera == null) return true;
            Vector3 direction = item.transform.position - interactionCamera.transform.position;
            return TryWorldHit(new Ray(interactionCamera.transform.position, direction.normalized), direction.magnitude + .1f, out var hit) &&
                hit.collider.GetComponentInParent<StoryInteractable>() == item;
        }
        public bool CanHoverStoryObject(Ray ray)
        {
            if (!TryWorldHit(ray, 100, out var hit)) return false;
            var item = hit.collider.GetComponentInParent<StoryInteractable>();
            return item != null && item.Kind != StoryObjectKind.Exit && CanUseStoryObject(item);
        }
        public bool TryUseStoryObject(StoryInteractable item)
        {
            if (!CanUseStoryObject(item)) return false;
            if (conversation.IsConversationActive) conversation.EndConversation();
            return item.TryUse(playerOrigin);
        }
        public bool BeginOrbHold(ConversationPartner partner)
        {
            if (conversation == null || partner == null || !partner.CanTalk || partner.Controller != conversation) return false;
            if (conversation.State == ConversationState.PlayerTurn) return activePartner == partner;
            if (conversation.State != ConversationState.Idle && conversation.State != ConversationState.Result) return false;
            FindNearbyPartner();
            if (nearestPartner != partner) return false;
            activePartner = partner; conversation.SetSpeaker(playerOrigin != null ? playerOrigin : interactionCamera != null ? interactionCamera.transform : transform); partner.Talk();
            return conversation.State == ConversationState.PlayerTurn;
        }
        // Explicit ray-based integration remains available, but raw NPC clicks no longer open the wheel.
        public bool TryInteract(Ray ray)
        {
            if (conversation == null || conversation.State == ConversationState.PlayerTurn) return false;
            if (!TryWorldHit(ray, 100, out var hit)) return false;
            var item = hit.collider.GetComponentInParent<StoryInteractable>();
            if (item != null) return TryUseStoryObject(item);
            if (conversation.State != ConversationState.Idle && conversation.State != ConversationState.Result) return false;
            var partner = hit.collider.GetComponentInParent<ConversationPartner>();
            if (partner == null || partner.Controller != conversation || !partner.CanTalk) return false;
            if ((hit.point - Origin).sqrMagnitude > interactionDistance * interactionDistance) return false;
            activePartner = partner; conversation.SetSpeaker(playerOrigin != null ? playerOrigin : interactionCamera != null ? interactionCamera.transform : transform); partner.Talk(); return conversation.IsConversationActive;
        }
    }
}
