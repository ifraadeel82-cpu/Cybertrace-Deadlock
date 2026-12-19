using UnityEngine;
using Cybertrace.Controls;
using Cybertrace.Core;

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
                // Esc also closes the journal/computer. Don't pause on that same press.
                if (!IsPaused && (UIFocus.IsAnyOpen || UIFocus.LastChangedFrame == Time.frameCount)) return;

                if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
            UIFocus.Open(this); // PlayerControlGate turns off controls and shows the cursor
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            UIFocus.Close(this);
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
            UIFocus.Close(this);
        }
    }
}
