using UnityEngine;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    public enum NpcExpression { Neutral, Happy, Angry, Scared }

    [RequireComponent(typeof(ConversationPartner))]
    public sealed class NpcBillboardDisplay : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer artwork;
        [SerializeField] private Camera viewingCamera;
        [SerializeField] private Sprite neutral, happy, angry, scared;
        [SerializeField, Min(0)] private float expressionSeconds = 4;
        [SerializeField] private bool keepUpright = true;
        [SerializeField] private Text ambientReplyLabel;
        private ConversationPartner partner;
        private NpcNonverbalResponse body;
        private NpcExpression reactionExpression;
        private float expressionRemaining;
        private Vector3 restingLocalPosition;
        private Quaternion restingLocalRotation;
        private bool capturedPose;
        public NpcExpression CurrentExpression { get; private set; }
        public Sprite CurrentSprite => artwork != null ? artwork.sprite : null;

        public void Configure(SpriteRenderer renderer, Camera camera, Sprite neutralImage, Sprite happyImage, Sprite angryImage, Sprite scaredImage)
        {
            artwork = renderer; viewingCamera = camera; neutral = neutralImage; happy = happyImage; angry = angryImage; scared = scaredImage;
            if (artwork != null) artwork.sprite = neutral;
            if (ambientReplyLabel != null) ambientReplyLabel.enabled = false;
        }
        private void Awake()
        {
            CapturePose();
            partner = GetComponent<ConversationPartner>(); body = GetComponent<NpcNonverbalResponse>();
            if (viewingCamera == null) viewingCamera = Camera.main;
        }
        private void OnEnable()
        {
            if (partner == null) partner = GetComponent<ConversationPartner>();
            partner.Reacted += ObserveReaction;
        }
        private void OnDisable()
        {
            if (partner != null) partner.Reacted -= ObserveReaction;
            if (ambientReplyLabel != null) ambientReplyLabel.enabled = false;
            expressionRemaining = 0; reactionExpression = CurrentExpression = NpcExpression.Neutral;
            if (artwork != null) artwork.sprite = neutral;
            if (artwork != null && capturedPose) { artwork.transform.localPosition = restingLocalPosition; artwork.transform.localRotation = restingLocalRotation; }
        }
        private void ObserveReaction(NpcReaction reaction)
        {
            switch (reaction)
            {
                case NpcReaction.Stunned: case NpcReaction.Frightened: reactionExpression = NpcExpression.Scared; break;
                case NpcReaction.Mean: case NpcReaction.Hurt: reactionExpression = NpcExpression.Angry; break;
                case NpcReaction.Amused: case NpcReaction.Pleased: case NpcReaction.Friendly: reactionExpression = NpcExpression.Happy; break;
                default: reactionExpression = NpcExpression.Neutral; break;
            }
            expressionRemaining = expressionSeconds;
        }
        private void LateUpdate()
        {
            UpdateAmbientReply();
            if (artwork == null) return;
            expressionRemaining = Mathf.Max(0, expressionRemaining - Time.deltaTime);
            var expression = expressionRemaining > 0 ? reactionExpression : NpcExpression.Neutral;
            if (body != null && body.BodyState == NpcBodyState.JoyJump) expression = NpcExpression.Happy;
            if (body != null && body.BodyState == NpcBodyState.Fleeing) expression = NpcExpression.Scared;
            if (body != null && body.IsIncapacitated) expression = NpcExpression.Scared;
            if (partner.RefusesConversation) expression = NpcExpression.Angry;
            CurrentExpression = expression;
            Sprite image = expression == NpcExpression.Angry ? angry : expression == NpcExpression.Scared ? scared :
                expression == NpcExpression.Happy ? happy : neutral;
            if (artwork.sprite != image) artwork.sprite = image != null ? image : neutral;
            if (viewingCamera == null) viewingCamera = Camera.main;
            if (viewingCamera == null) return;
            if (keepUpright)
            {
                Vector3 direction = artwork.transform.position - viewingCamera.transform.position; direction.y = 0;
                if (direction.sqrMagnitude > .0001f) artwork.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
            else artwork.transform.rotation = viewingCamera.transform.rotation;
            CapturePose();
            artwork.transform.localPosition = restingLocalPosition;
            if (body != null && body.CollapseProgress > 0)
            {
                float progress = Mathf.SmoothStep(0, 1, body.CollapseProgress);
                Vector3 feet = artwork.transform.position;
                Quaternion flat = Quaternion.LookRotation(Vector3.up, transform.forward);
                artwork.transform.rotation = Quaternion.Slerp(artwork.transform.rotation, flat, progress);
                artwork.transform.position = feet + Vector3.up * (.03f * progress);
            }
        }
        private void UpdateAmbientReply()
        {
            if (ambientReplyLabel == null || partner == null) return;
            if (viewingCamera == null) viewingCamera = Camera.main;
            ambientReplyLabel.text = partner.AmbientReply;
            bool visible = !string.IsNullOrEmpty(partner.AmbientReply) && viewingCamera != null;
            if (visible)
            {
                Vector3 point = viewingCamera.WorldToScreenPoint(partner.OrbPosition + Vector3.up * .3f);
                visible = point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
                if (visible)
                {
                    var canvas = ambientReplyLabel.canvas;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ambientReplyLabel.transform.parent, point,
                        canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
                    ambientReplyLabel.rectTransform.localPosition = new Vector3(local.x, local.y, 0);
                }
            }
            ambientReplyLabel.enabled = visible;
        }
        private void CapturePose()
        {
            if (capturedPose || artwork == null) return;
            restingLocalPosition = artwork.transform.localPosition; restingLocalRotation = artwork.transform.localRotation; capturedPose = true;
        }
    }
}
