using UnityEngine;

namespace Learn2Talk.Communication
{
    public sealed class ItemBillboardDisplay : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer artwork;
        [SerializeField] private Camera viewingCamera;
        [SerializeField] private Transform carrier;
        [SerializeField, Min(.01f)] private float worldHeight = .55f;
        [SerializeField, Min(.01f)] private float heldHeight = .35f;
        [SerializeField] private float worldVerticalOffset = .18f;
        public void Configure(SpriteRenderer renderer, Camera camera, Transform player)
        { artwork = renderer; viewingCamera = camera; carrier = player; }
        private void LateUpdate()
        {
            if (artwork == null || artwork.sprite == null) return;
            if (viewingCamera == null) viewingCamera = Camera.main;
            if (viewingCamera == null) return;
            bool held = carrier != null && transform.IsChildOf(carrier);
            float scale = (held ? heldHeight : worldHeight) / Mathf.Max(.001f, artwork.sprite.bounds.size.y);
            Vector3 parentScale = artwork.transform.parent.lossyScale;
            artwork.transform.localScale = new Vector3(scale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), scale / Mathf.Max(.001f, Mathf.Abs(parentScale.z)));
            artwork.transform.rotation = viewingCamera.transform.rotation;
            Vector3 center = transform.position + (held ? Vector3.zero : Vector3.up * worldVerticalOffset);
            artwork.transform.position = center - artwork.transform.TransformVector(artwork.sprite.bounds.center);
            artwork.sortingOrder = held ? 1 : 0;
        }
    }
}
