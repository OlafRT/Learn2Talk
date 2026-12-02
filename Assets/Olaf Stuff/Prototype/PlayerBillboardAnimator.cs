using UnityEngine;

namespace Learn2Talk.Prototype
{
    [DefaultExecutionOrder(100)]
    public sealed class PlayerBillboardAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer artwork;
        [SerializeField] private Camera viewingCamera;
        [SerializeField] private Sprite idle, walkLeft, walkRight;
        [SerializeField] private Sprite jump, fart;
        [SerializeField] private SimpleThirdPersonController movement;
        [SerializeField, Min(.01f)] private float frameSeconds = .16f;
        [SerializeField, Min(0)] private float movementThreshold = .05f;
        [SerializeField] private bool keepUpright = true;
        private Vector3 previousPosition;
        private float walkTime;
        public bool IsWalking { get; private set; }
        public Sprite CurrentSprite => artwork != null ? artwork.sprite : null;

        public void Configure(SpriteRenderer renderer, Camera camera, Sprite idleImage, Sprite leftImage, Sprite rightImage)
        {
            artwork = renderer; viewingCamera = camera; idle = idleImage; walkLeft = leftImage; walkRight = rightImage;
            if (artwork != null) artwork.sprite = idle;
        }
        private void OnEnable() { if (movement == null) movement = GetComponent<SimpleThirdPersonController>(); previousPosition = transform.position; walkTime = 0; IsWalking = false; }
        private void OnDisable() { IsWalking = false; if (artwork != null) artwork.sprite = idle; }
        private void LateUpdate()
        {
            Vector3 displacement = transform.position - previousPosition; previousPosition = transform.position; displacement.y = 0;
            float threshold = movementThreshold * Time.deltaTime;
            IsWalking = Time.deltaTime > 0 && displacement.sqrMagnitude > threshold * threshold;
            if (artwork == null) return;
            Sprite image;
            if (movement != null && !movement.IsGrounded)
            {
                IsWalking = false; walkTime = 0;
                image = movement.IsFartJumping && fart != null ? fart : jump;
            }
            else if (IsWalking)
            {
                walkTime += Time.deltaTime;
                image = Mathf.FloorToInt(walkTime / Mathf.Max(.01f, frameSeconds)) % 2 == 0 ? walkLeft : walkRight;
            }
            else { walkTime = 0; image = idle; }
            if (artwork.sprite != image) artwork.sprite = image != null ? image : idle;
            if (viewingCamera == null) viewingCamera = Camera.main;
            if (viewingCamera == null) return;
            if (keepUpright)
            {
                Vector3 direction = artwork.transform.position - viewingCamera.transform.position; direction.y = 0;
                if (direction.sqrMagnitude > .0001f) artwork.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
            else artwork.transform.rotation = viewingCamera.transform.rotation;
        }
    }
}
