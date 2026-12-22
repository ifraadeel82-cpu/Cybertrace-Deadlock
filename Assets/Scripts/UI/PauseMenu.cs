using UnityEngine;
using UnityEngine.UI;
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
            AddMainMenuButton();
        }

        /// <summary>Adds "Main Menu" between Resume and Quit when the game has a main menu scene.</summary>
        private void AddMainMenuButton()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameScenes.MainMenu) || pausePanel.transform.Find("MainMenuButton") != null) return;
            Transform quit = pausePanel.transform.Find("QuitButton");
            Button menu = UIFactory.CreateButton("MainMenuButton", pausePanel.transform, "Main Menu", 32, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(340f, 70f), new Vector2(0f, -80f));
            if (quit != null) ((RectTransform)quit).anchoredPosition = new Vector2(0f, -180f);
            menu.onClick.AddListener(GoToMainMenu);
        }

        /// <summary>Back to the main menu. Progress is kept up to the last finished chapter (Continue).</summary>
        public void GoToMainMenu()
        {
            Resume();
            LoadingScreen.Load(GameScenes.MainMenu, "RETURNING TO MAIN MENU");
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
