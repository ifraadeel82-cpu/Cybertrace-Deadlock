using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cybertrace.Story;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// One click to play the whole game in order: Chapter 1 -> 2 (Headquarters) -> 3 (ServerRoom) -> 4 (Headquarters)
    /// -> 5 (AILab) -> Epilogue (Headquarters) -> THE END.
    /// It switches off every testing shortcut (Test Start Chapter, Skip Intro), checks the scene-to-scene links,
    /// puts the three scenes first in Build Settings, deletes the old save and opens Headquarters.
    /// </summary>
    public static class FullGameSetup
    {
        [MenuItem("CYBERTRACE/Set Up Full Game (Chapter 1 to The End)", priority = 1)]
        public static void SetUpFullGame()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Stop Play mode first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var report = new StringBuilder();
            bool ok = true;
            string[] order = { HeadquartersBuilder.ScenePath, ServerRoomBuilder.ScenePath, AILabBuilder.ScenePath };
            string[] menus = { "Build Headquarters", "Build Server Room (Chapter 3)", "Build AI Lab (Chapter 5)" };
            for (int i = 0; i < order.Length; i++)
                if (!File.Exists(order[i])) { report.AppendLine($"[MISSING] {order[i]}: run CYBERTRACE > {menus[i]}"); ok = false; }

            if (File.Exists(HeadquartersBuilder.ScenePath))
                ok &= FixScene(HeadquartersBuilder.ScenePath, report, scene =>
                {
                    bool good = true;
                    good &= Link<ChapterTwoDirector>("ServerRoom", "Chapter 2", report);
                    good &= Link<ChapterFourDirector>("AILab", "Chapter 4", report);
                    if (Object.FindAnyObjectByType<ChapterFourDirector>(FindObjectsInactive.Include) == null)
                    { report.AppendLine("[MISSING] Chapter 4 in Headquarters: run CYBERTRACE > Add Chapter 4 To Open Headquarters"); good = false; }
                    if (Object.FindAnyObjectByType<EpilogueDirector>(FindObjectsInactive.Include) == null)
                    { report.AppendLine("[MISSING] Epilogue in Headquarters: run CYBERTRACE > Build AI Lab (Chapter 5) (it adds the epilogue)"); good = false; }
                    return good;
                });
            if (File.Exists(ServerRoomBuilder.ScenePath))
                ok &= FixScene(ServerRoomBuilder.ScenePath, report, scene => Link<ChapterThreeDirector>("Headquarters", "Chapter 3", report));
            if (File.Exists(AILabBuilder.ScenePath))
                ok &= FixScene(AILabBuilder.ScenePath, report, scene => Link<ChapterFiveDirector>("Headquarters", "Chapter 5", report));

            // Build Settings: Headquarters first (the game starts there), then ServerRoom, then AILab. Others keep their place after.
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => order.Contains(s.path));
            var first = new List<EditorBuildSettingsScene>();
            foreach (string path in order) if (File.Exists(path)) first.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = first.Concat(scenes).ToArray();
            report.AppendLine("[OK]   Build Settings: Headquarters, ServerRoom, AILab (in that order)");
            if (File.Exists(PolishTool.MainMenuScenePath))
            {
                PolishTool.PutMainMenuFirstInBuild(); // the game starts at the main menu
                report.AppendLine("[OK]   MainMenu is the first scene (intro + menu)");
            }
            else report.AppendLine("[INFO] No main menu yet: run CYBERTRACE > Build Main Menu (Intro + Menu)");

            Cybertrace.Core.SaveSystem.Delete();
            report.AppendLine("[OK]   Old save deleted: the game starts at Chapter 1");

            bool hasMenu = File.Exists(PolishTool.MainMenuScenePath);
            if (hasMenu) EditorSceneManager.OpenScene(PolishTool.MainMenuScenePath, OpenSceneMode.Single);
            else if (File.Exists(HeadquartersBuilder.ScenePath))
                EditorSceneManager.OpenScene(HeadquartersBuilder.ScenePath, OpenSceneMode.Single);

            Debug.Log("CYBERTRACE: full game set up.\n" + report);
            EditorUtility.DisplayDialog("CYBERTRACE",
                (ok ? (hasMenu ? "Ready. MainMenu is open: press Play (intro, menu, then Chapter 1 to THE END).\n\n" : "Ready. Headquarters is open: press Play to play from Chapter 1 to THE END.\n\n")
                    : "Almost ready. Fix the [MISSING] lines, then run this menu again.\n\n") + report, "OK");
        }

        private static bool FixScene(string path, StringBuilder report, System.Func<UnityEngine.SceneManagement.Scene, bool> extra)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string name = Path.GetFileNameWithoutExtension(path);

            // Testing shortcuts off.
            foreach (ChapterSequencer s in Object.FindObjectsByType<ChapterSequencer>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(s);
                SerializedProperty test = so.FindProperty("testStartChapter");
                if (test != null && test.intValue != 0)
                {
                    report.AppendLine($"[OK]   {name}: Test Start Chapter {test.intValue} -> 0");
                    test.intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            foreach (ChapterOneDirector d in Object.FindObjectsByType<ChapterOneDirector>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(d);
                SerializedProperty skip = so.FindProperty("skipIntro");
                if (skip != null && skip.boolValue)
                {
                    skip.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.AppendLine($"[OK]   {name}: Chapter 1 Skip Intro off");
                }
            }

            bool good = extra(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return good;
        }

        /// <summary>Sets the scene a chapter loads when it ends.</summary>
        private static bool Link<T>(string sceneAfter, string label, StringBuilder report) where T : ChapterDirector
        {
            T director = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (director == null) { report.AppendLine($"[MISSING] {label} director"); return false; }
            var so = new SerializedObject(director);
            SerializedProperty prop = so.FindProperty("sceneAfter");
            if (prop.stringValue != sceneAfter)
            {
                prop.stringValue = sceneAfter;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            report.AppendLine($"[OK]   {label} -> {sceneAfter}");
            return true;
        }
    }
}
