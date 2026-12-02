using UnityEngine;

namespace Learn2Talk.Communication
{
    public sealed class GameCursor : MonoBehaviour
    {
        [SerializeField] private Texture2D image;
        [SerializeField] private Vector2 hotspot = new Vector2(26, 5);

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Cursor.SetCursor(image, hotspot, CursorMode.Auto);
        }

        private void OnDisable()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
