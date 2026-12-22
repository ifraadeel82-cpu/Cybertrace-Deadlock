using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.UI;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Adds the investigation systems to the open scene:
    /// EvidenceManager + UIAudio + the HUD (prompt, objective, notifications, inspect view, journal,
    /// dialogue, computer screen, fader, cinematic text) + an EventSystem.
    /// Each UI script builds its own layout when the game starts.
    /// </summary>
    public static class GameplaySystemsInstaller
    {
        [MenuItem("CYBERTRACE/Add Gameplay Systems To Open Scene")]
        public static void InstallMenu()
        {
            Install();
            Debug.Log("CYBERTRACE: gameplay systems added. Save the scene.");
        }

        public static EvidenceManager Install()
        {
            // Evidence manager knows every evidence asset (for loading saves).
            EvidenceManager manager = Object.FindAnyObjectByType<EvidenceManager>();
            if (manager == null) manager = new GameObject("GameSystems").AddComponent<EvidenceManager>();
            EditorUtil.SetRefArray(manager, "allEvidence", EditorUtil.FindAllAssets<EvidenceData>());
            if (manager.GetComponent<UIAudio>() == null) manager.gameObject.AddComponent<UIAudio>(); // UI click sounds
            MusicInstaller.AddTo(); // situation-based music (MusicManager + mood tracks)
            if (manager.GetComponent<PerformanceGuard>() == null) manager.gameObject.AddComponent<PerformanceGuard>(); // smooth frame rate

            if (Object.FindAnyObjectByType<JournalUI>() == null)
            {
                GameObject canvasGO = new GameObject("HUD_Canvas");
                Canvas canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasGO.AddComponent<GraphicRaycaster>();

                // Crosshair
                Image dot = UIFactory.CreatePanel("Crosshair", canvasGO.transform, new Color(1f, 1f, 1f, 0.7f));
                UIFactory.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), Vector2.zero);
                dot.raycastTarget = false;

                // Order matters: later children draw on top.
                Layer<ObjectiveUI>(canvasGO.transform, "Objective");
                Layer<InteractionPromptUI>(canvasGO.transform, "InteractionPrompt");
                Layer<NotificationUI>(canvasGO.transform, "Notifications");
                Layer<EvidenceInspectUI>(canvasGO.transform, "EvidenceInspect");
                Layer<JournalUI>(canvasGO.transform, "Journal");
                Layer<ComputerUI>(canvasGO.transform, "Computer");
                Layer<CombatHUD>(canvasGO.transform, "CombatHUD");
                Layer<CipherPuzzleUI>(canvasGO.transform, "CipherPuzzle");
                Layer<LogPuzzleUI>(canvasGO.transform, "LogPuzzle");
                Layer<DialogueUI>(canvasGO.transform, "Dialogue"); // above computer + puzzles (Ethan/Alex talk over them)
                Layer<ScreenFader>(canvasGO.transform, "Fader");
                Layer<CinematicTextUI>(canvasGO.transform, "CinematicText");
            }
            else
            {
                UpgradeExistingHud(Object.FindAnyObjectByType<JournalUI>().transform.parent);
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            return manager;
        }

        /// <summary>
        /// HUDs made before Chapter 2: add the puzzle screens and move dialogue above the computer.
        /// </summary>
        private static void UpgradeExistingHud(Transform canvas)
        {
            if (Object.FindAnyObjectByType<CombatHUD>(FindObjectsInactive.Include) == null)
                Layer<CombatHUD>(canvas, "CombatHUD");
            if (Object.FindAnyObjectByType<CipherPuzzleUI>(FindObjectsInactive.Include) == null)
                Layer<CipherPuzzleUI>(canvas, "CipherPuzzle");
            if (Object.FindAnyObjectByType<LogPuzzleUI>(FindObjectsInactive.Include) == null)
                Layer<LogPuzzleUI>(canvas, "LogPuzzle");

            // Draw order = child order. Move these to the end, in this order: combat HUD, puzzles, dialogue, fader, cinematic text.
            MoveToEnd<CombatHUD>(canvas);
            MoveToEnd<CipherPuzzleUI>(canvas);
            MoveToEnd<LogPuzzleUI>(canvas);
            MoveToEnd<DialogueUI>(canvas);
            MoveToEnd<ScreenFader>(canvas);
            MoveToEnd<CinematicTextUI>(canvas);
        }

        private static void MoveToEnd<T>(Transform canvas) where T : Component
        {
            T component = canvas.GetComponentInChildren<T>(true);
            if (component != null && component.transform.parent == canvas) component.transform.SetAsLastSibling();
        }

        private static T Layer<T>(Transform parent, string name) where T : Component
        {
            RectTransform rect = UIFactory.CreateRect(name, parent);
            UIFactory.Stretch(rect);
            return rect.gameObject.AddComponent<T>();
        }
    }
}
