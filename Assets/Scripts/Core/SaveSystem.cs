using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cybertrace.Core
{
    [Serializable]
    public class SaveData
    {
        public int chapter = 1;                       // chapter to continue from
        public List<string> evidenceIds = new List<string>();
        public List<string> flags = new List<string>();
    }

    /// <summary>
    /// Saves progress as a JSON file in Application.persistentDataPath
    /// (works on Windows and Android). JsonUtility turns the SaveData class into text and back.
    /// </summary>
    public static class SaveSystem
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "cybertrace_save.json");

        public static bool HasSave => File.Exists(FilePath);

        /// <summary>Furthest chapter ever reached (kept even after New Investigation). Unlocks Chapter Select.</summary>
        public static int MaxChapterReached => Mathf.Max(1, PlayerPrefs.GetInt("ct_max_chapter", 1));

        /// <summary>Every evidence id ever collected (kept after New Investigation). Shown in the Evidence Archive.</summary>
        public static HashSet<string> ArchiveIds
        {
            get
            {
                var ids = new HashSet<string>(PlayerPrefs.GetString("ct_archive", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                SaveData save = Load();
                if (save != null && save.evidenceIds != null) ids.UnionWith(save.evidenceIds);
                return ids;
            }
        }

        public static void Save(SaveData data)
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            PlayerPrefs.SetInt("ct_max_chapter", Mathf.Max(MaxChapterReached, data.chapter));
            var archive = new HashSet<string>(PlayerPrefs.GetString("ct_archive", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (data.evidenceIds != null) archive.UnionWith(data.evidenceIds);
            PlayerPrefs.SetString("ct_archive", string.Join(",", archive));
            PlayerPrefs.Save();
            Debug.Log("CYBERTRACE: game saved to " + FilePath);
        }

        public static SaveData Load()
        {
            if (!HasSave) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("CYBERTRACE: save file unreadable, starting fresh. " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (HasSave) File.Delete(FilePath);
        }
    }
}
