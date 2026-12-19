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

        public static void Save(SaveData data)
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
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
