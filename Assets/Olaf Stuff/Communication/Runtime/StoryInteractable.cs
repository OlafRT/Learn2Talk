using UnityEngine;

namespace Learn2Talk.Communication
{
    public enum StoryObjectKind { Remote, Television, Exit }
    public sealed class StoryInteractable : MonoBehaviour
    {
        [SerializeField] private DaycareStory story;
        [SerializeField] private StoryObjectKind kind;
        [SerializeField, Min(.1f)] private float useDistance = 3;
        [SerializeField] private Vector3 orbOffset = new Vector3(0, 1.4f, 0);
        [Header("Use sound")]
        [SerializeField] private AudioSource useAudio;
        [SerializeField] private AudioClip useSound;
        [SerializeField, Range(0, 1)] private float useSoundVolume = .8f;
        public StoryObjectKind Kind => kind;
        public Vector3 OrbPosition => transform.position + orbOffset;
        public bool ShowsOrb => kind == StoryObjectKind.Television;
        public void Configure(DaycareStory owner, StoryObjectKind objectKind) { story = owner; kind = objectKind; }
        public bool CanUse(Transform actor) => isActiveAndEnabled && actor != null && (transform.position - actor.position).sqrMagnitude <= useDistance * useDistance && story != null && story.CanUse(kind, actor);
        public bool TryUse(Transform actor)
        {
            if (!CanUse(actor) || !story.TryUse(kind, actor)) return false;
            if (useAudio != null && useSound != null) useAudio.PlayOneShot(useSound, useSoundVolume);
            return true;
        }
        private void OnTriggerEnter(Collider other)
        { TryExit(other); }
        private void OnTriggerStay(Collider other)
        { TryExit(other); }
        private void TryExit(Collider other)
        {
            if (kind != StoryObjectKind.Exit || other.isTrigger) return;
            TryUse(other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.GetComponentInParent<CharacterController>()?.transform);
        }
        private void LateUpdate()
        {
            if (kind == StoryObjectKind.Television && story != null && TryGetComponent<TelevisionPresentation>(out var television))
                television.SetPowered(story.IsTelevisionOn);
        }
    }
}
