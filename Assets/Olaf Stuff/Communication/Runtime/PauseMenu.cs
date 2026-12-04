using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Learn2Talk.Communication
{
    [DefaultExecutionOrder(-200)]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resume, quit;
        [SerializeField] private WinScreen winScreen;
        [SerializeField] private DialogueWheel wheel;
        [SerializeField] private VideoPlayer[] videos;
        private readonly List<VideoPlayer> pausedVideos = new List<VideoPlayer>();
        private float previousTimeScale;
        private bool previousAudioPause;
        private GameObject previousSelection;
        public bool IsPaused { get; private set; }

        private void Awake() { panel.SetActive(false); }
        private void OnEnable()
        {
            resume.onClick.AddListener(Resume);
            quit.onClick.AddListener(Quit);
        }
        private void OnDisable()
        {
            resume.onClick.RemoveListener(Resume);
            quit.onClick.RemoveListener(Quit);
            Resume();
        }
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsPaused) Resume(); else Pause();
            }
            if (IsPaused) PauseVideos();
        }
        // A video may finish preparing while the menu is already open.
        private void LateUpdate() { if (IsPaused) PauseVideos(); }
        private void PauseVideos()
        {
            foreach (var video in videos)
                if (video != null && video.isPlaying)
                {
                    if (!pausedVideos.Contains(video)) pausedVideos.Add(video);
                    video.Pause();
                }
        }
        public void Pause()
        {
            if (IsPaused || Time.timeScale <= 0 || winScreen != null && winScreen.IsVisible) return;
            if (wheel != null) wheel.CancelHold();
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            IsPaused = true;
            PauseVideos();
            Time.timeScale = 0;
            AudioListener.pause = true;
            panel.SetActive(true);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }
        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            panel.SetActive(false);
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            foreach (var video in pausedVideos)
                if (video != null && video.isPaused) video.Play();
            pausedVideos.Clear();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        public void Quit()
        {
            Resume();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
