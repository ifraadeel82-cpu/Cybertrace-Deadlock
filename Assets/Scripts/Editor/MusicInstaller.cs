using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cybertrace.Core;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Install Music (All Scenes)
    ///
    /// Adds the MusicManager to GameSystems in Headquarters and ServerRoom and connects the mood tracks
    /// from Assets/Audio/Music (music_calm.ogg, music_tension.ogg ...). Safe to run again.
    /// The scene builders call AddTo() too, so rebuilt scenes get music automatically.
    /// </summary>
    public static class MusicInstaller
    {
        public const string MusicFolder = "Assets/Audio/Music";

        // Mood -> file name and volume (0-1). Calm/Interrogation sit under the room ambience and voices.
        private static readonly (MusicMood mood, string file, float volume)[] Tracks =
        {
            (MusicMood.Calm,          "music_calm.ogg",          0.35f),
            (MusicMood.Investigation, "music_investigation.ogg", 0.40f),
            (MusicMood.Tension,       "music_tension.ogg",       0.45f),
            (MusicMood.Combat,        "music_combat.ogg",        0.50f),
            (MusicMood.Interrogation, "music_interrogation.ogg", 0.35f),
            (MusicMood.Reveal,        "music_reveal.ogg",        0.50f),
        };

        private static readonly string[] Scenes = { HeadquartersBuilder.ScenePath, ServerRoomBuilder.ScenePath, AILabBuilder.ScenePath };

        [MenuItem("CYBERTRACE/Install Music (All Scenes)", priority = 23)]
        public static void InstallMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string returnTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var report = new StringBuilder("CYBERTRACE music install\n");

            int found = FixImportSettings(report);
            foreach (string path in Scenes)
            {
                if (!System.IO.File.Exists(path)) { report.AppendLine($"[SKIP] {path} (not built yet)"); continue; }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool ok = AddTo();
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                report.AppendLine(ok ? $"[OK]   {path}: MusicManager on GameSystems" : $"[FAIL] {path}: no GameSystems object");
            }
            if (!string.IsNullOrEmpty(returnTo) && System.IO.File.Exists(returnTo)) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);

            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("CYBERTRACE",
                $"{found} of {Tracks.Length} music tracks found.\nMusic added to the built scenes.\n\nDetails are in the Console.", "OK");
        }

        /// <summary>Adds/updates the MusicManager on GameSystems in the open scene. Called by the scene builders.</summary>
        public static bool AddTo()
        {
            GameObject systems = GameObject.Find("GameSystems");
            if (systems == null) return false;
            MusicManager music = systems.GetComponent<MusicManager>();
            if (music == null) music = systems.AddComponent<MusicManager>();

            var so = new SerializedObject(music);
            SerializedProperty list = so.FindProperty("tracks");
            var present = new List<(MusicMood mood, AudioClip clip, float volume)>();
            foreach (var t in Tracks)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicFolder}/{t.file}");
                if (clip != null) present.Add((t.mood, clip, t.volume));
            }
            list.arraySize = present.Count;
            for (int i = 0; i < present.Count; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("mood").enumValueIndex = (int)present[i].mood;
                e.FindPropertyRelative("clip").objectReferenceValue = present[i].clip;
                e.FindPropertyRelative("volume").floatValue = present[i].volume;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(music);
            EditorSceneManager.MarkSceneDirty(systems.scene);
            return true;
        }

        /// <summary>Streams the music from disk (small memory) and reports which files are missing.</summary>
        private static int FixImportSettings(StringBuilder report)
        {
            int found = 0;
            foreach (var t in Tracks)
            {
                string path = $"{MusicFolder}/{t.file}";
                if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    AssetImportRules.ApplyAudioSettings(importer, path);
                    importer.SaveAndReimport();
                    report.AppendLine($"[OK]   {t.mood,-13} {path}");
                    found++;
                }
                else report.AppendLine($"[MISSING] {t.mood,-13} {path}  (git lfs pull, or copy it from the zip)");
            }
            return found;
        }
    }
}
