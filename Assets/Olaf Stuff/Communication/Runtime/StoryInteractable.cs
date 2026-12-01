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
        public StoryObjectKind Kind => kind;
        public Vector3 OrbPosition => transform.position + orbOffset;
        public bool ShowsOrb => kind == StoryObjectKind.Television;
        private Renderer screen;
        private MaterialPropertyBlock screenProperties;
        public void Configure(DaycareStory owner, StoryObjectKind objectKind) { story = owner; kind = objectKind; }
        public bool CanUse(Transform actor) => isActiveAndEnabled && actor != null && (transform.position - actor.position).sqrMagnitude <= useDistance * useDistance && story != null && story.CanUse(kind, actor);
        public bool TryUse(Transform actor) => CanUse(actor) && story.TryUse(kind, actor);
        private void OnTriggerEnter(Collider other)
        { if (kind == StoryObjectKind.Exit) TryUse(other.GetComponentInParent<CharacterController>()?.transform); }
        private void LateUpdate()
        {
            if (kind == StoryObjectKind.Television && story != null)
            {
                if (screen == null) screen = GetComponent<Renderer>();
                if (screen != null)
                {
                    if (screenProperties == null) screenProperties = new MaterialPropertyBlock();
                    screen.GetPropertyBlock(screenProperties);
                    screenProperties.SetColor("_BaseColor", story.Stage >= DaycareStage.PowerLearned ? new Color(.3f, .8f, 1) : new Color(.12f, .18f, .28f));
                    screen.SetPropertyBlock(screenProperties);
                }
            }
        }
    }
}
