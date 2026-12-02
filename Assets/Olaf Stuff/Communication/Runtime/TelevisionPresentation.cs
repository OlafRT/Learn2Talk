using UnityEngine;
using UnityEngine.Video;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class TelevisionPresentation : MonoBehaviour
    {
        [SerializeField] private VideoClip videoClip;
        [SerializeField] private DaycareStory story;
        [SerializeField] private Renderer videoScreen;
        [SerializeField] private AudioSource videoAudio;
        [SerializeField] private AudioSource discoveryAudio;
        [SerializeField] private AudioClip discoverySound;
        [SerializeField] private PowerWordOverlay reveal;
        [SerializeField] private Transform player;
        [SerializeField] private Camera viewingCamera;
        [SerializeField, Min(.5f)] private float revealSeconds = 4.5f;
        [SerializeField, Min(0)] private float revealBeforeEndSeconds = 2;
        [SerializeField, Range(.1f, 1)] private float darkenPlaybackFraction = .7f;
        private VideoPlayer video;
        private RenderTexture texture;
        private Material screenMaterial, originalMaterial;
        private bool discoveryStarted;
        private bool activationRequested, playbackFinished;
        public bool IsPowered => activationRequested && !playbackFinished;
        private void Awake()
        {
            video = GetComponent<VideoPlayer>(); video.playOnAwake = false; video.isLooping = false;
            video.renderMode = VideoRenderMode.RenderTexture; video.aspectRatio = VideoAspectRatio.FitOutside;
            texture = new RenderTexture(1024, 768, 0, RenderTextureFormat.ARGB32) { name = "TV video output" }; texture.Create();
            video.targetTexture = texture;
            if (videoScreen != null)
            {
                originalMaterial = videoScreen.sharedMaterial; screenMaterial = new Material(originalMaterial);
                videoScreen.sharedMaterial = screenMaterial; videoScreen.enabled = false;
            }
            if (videoAudio != null)
            { video.audioOutputMode = VideoAudioOutputMode.AudioSource; video.controlledAudioTrackCount = 1; video.SetTargetAudioSource(0, videoAudio); }
            video.prepareCompleted += Prepared; video.errorReceived += VideoError;
            video.loopPointReached += Finished;
        }
        public void SetPowered(bool powered)
        {
            if (powered && !isActiveAndEnabled) return;
            if (activationRequested == powered) return;
            activationRequested = powered; playbackFinished = false;
            if (videoScreen != null) videoScreen.enabled = powered;
            if (!powered)
            {
                discoveryStarted = false;
                if (video != null) video.Stop();
                if (discoveryAudio != null) discoveryAudio.Stop();
                if (reveal != null) reveal.Stop();
                return;
            }
            if (screenMaterial != null) { screenMaterial.SetTexture("_BaseMap", null); screenMaterial.SetColor("_BaseColor", new Color(.2f, .65f, 1)); }
            if (videoAudio != null) videoAudio.mute = false;
            if (videoClip != null) { video.source = VideoSource.VideoClip; video.clip = videoClip; video.Prepare(); }
            else VideoError(video, "Assign a Video Clip on Television Presentation.");
        }
        private void Prepared(VideoPlayer sender)
        {
            if (!IsPowered) return;
            if (screenMaterial != null) { screenMaterial.SetTexture("_BaseMap", texture); screenMaterial.SetColor("_BaseColor", Color.white); }
            sender.Play();
            if (reveal != null) reveal.BeginWatching(GetComponent<Renderer>(), player, viewingCamera != null ? viewingCamera : Camera.main);
        }
        private void Update()
        {
            if (IsPowered && !discoveryStarted && video != null && video.isPrepared && video.isPlaying)
            {
                double revealTime = System.Math.Max(0, video.length - revealBeforeEndSeconds);
                if (reveal != null) reveal.SetWatchingProgress((float)(video.time / System.Math.Max(.001, revealTime * darkenPlaybackFraction)));
                if (video.time >= revealTime) RevealPowerWord();
            }
        }
        private void Finished(VideoPlayer sender)
        {
            if (playbackFinished) return;
            RevealPowerWord();
            if (!discoveryStarted && reveal != null) reveal.Stop();
            playbackFinished = true;
            if (videoScreen != null) videoScreen.enabled = false;
            sender.Stop();
            if (videoAudio != null) { videoAudio.mute = true; videoAudio.Stop(); }
        }
        private void RevealPowerWord()
        {
            if (!IsPowered || discoveryStarted || story == null || !story.CompleteTelevisionVideo()) return;
            discoveryStarted = true;
            if (discoveryAudio != null && discoverySound != null) discoveryAudio.PlayOneShot(discoverySound);
            if (reveal != null) reveal.Play(GetComponent<Renderer>(), player, viewingCamera != null ? viewingCamera : Camera.main, revealSeconds);
        }
        private void VideoError(VideoPlayer sender, string message)
        {
            Debug.LogWarning("TV video could not play: " + message, this);
            if (story != null) story.CancelTelevisionVideo();
            SetPowered(false);
        }
        private void OnDisable() { SetPowered(false); }
        private void OnDestroy()
        {
            if (video != null) { video.prepareCompleted -= Prepared; video.errorReceived -= VideoError; video.loopPointReached -= Finished; video.Stop(); video.targetTexture = null; }
            if (videoScreen != null && screenMaterial != null) videoScreen.sharedMaterial = originalMaterial;
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (screenMaterial != null) Destroy(screenMaterial);
            if (reveal != null) reveal.Stop();
        }
    }
}
