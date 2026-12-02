using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    public sealed class WinScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button playAgain, quit;
        private bool shown;
        private float previousTimeScale;
        private bool previousAudioPause, previousCursorVisible;
        private CursorLockMode previousCursorLock;
        public bool IsVisible => shown;
        public void Configure(GameObject content, Button restartButton, Button quitButton)
        { panel = content; playAgain = restartButton; quit = quitButton; }
        private void Awake() { if (panel != null) panel.SetActive(false); }
        private void OnEnable()
        {
            if (playAgain != null) playAgain.onClick.AddListener(PlayAgain);
            if (quit != null) quit.onClick.AddListener(Quit);
        }
        private void OnDisable()
        {
            if (playAgain != null) playAgain.onClick.RemoveListener(PlayAgain);
            if (quit != null) quit.onClick.RemoveListener(Quit);
            Hide();
        }
        public void Show()
        {
            if (shown) return;
            shown = true; previousTimeScale = Time.timeScale; previousAudioPause = AudioListener.pause;
            previousCursorVisible = Cursor.visible; previousCursorLock = Cursor.lockState;
            Time.timeScale = 0; AudioListener.pause = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (panel != null) panel.SetActive(true);
            if (EventSystem.current != null && playAgain != null) EventSystem.current.SetSelectedGameObject(playAgain.gameObject);
        }
        public void Hide()
        {
            if (shown)
            {
                Time.timeScale = previousTimeScale; AudioListener.pause = previousAudioPause;
                Cursor.visible = previousCursorVisible; Cursor.lockState = previousCursorLock; shown = false;
            }
            if (panel != null) panel.SetActive(false);
        }
        public void PlayAgain()
        {
            Hide();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        public void Quit()
        {
            Hide();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
