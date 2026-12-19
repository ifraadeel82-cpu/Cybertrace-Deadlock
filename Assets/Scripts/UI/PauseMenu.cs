using UnityEngine;
using Cybertrace.Controls;

namespace Cybertrace.UI
{
    /// <summary>
    /// Esc opens/closes the pause menu. Pausing sets Time.timeScale to 0
    /// (stops anything that uses Time.deltaTime), turns off gameplay controls
    /// and shows the mouse cursor so the buttons can be clicked.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private GameObject pausePanel;

        public bool IsPaused { get; private set; }

        private void Start()
        {
            pausePanel.SetActive(false);
        }

        private void Update()
        {
            if (input.PausePressedThisFrame)
            {
                if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
            input.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            input.SetGameplayEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            // Safety: never leave the game frozen when this scene unloads.
            Time.timeScale = 1f;
        }
    }
}
