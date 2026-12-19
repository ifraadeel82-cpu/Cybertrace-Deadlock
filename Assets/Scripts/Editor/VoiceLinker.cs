using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Cybertrace.Gameplay;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Puts the AI voice clips (Assets/Audio/Voice/VO_Speaker_hash.ogg) into each dialogue line.
    /// The hash comes from the speaker name + line text, so the right clip is found even if
    /// conversations are re-created. A line whose text you edited keeps no voice (text only).
    /// Clips are made by Tools/VoiceGen/generate_voices.py (Piper TTS, offline).
    /// </summary>
    public static class VoiceLinker
    {
        public const string VoiceFolder = "Assets/Audio/Voice";

        [MenuItem("CYBERTRACE/Link Voice Lines", priority = 24)]
        public static void LinkFromMenu()
        {
            int linked, missing;
            LinkAll(out linked, out missing);
            Debug.Log($"CYBERTRACE: voice lines linked: {linked}. Lines without a voice clip: {missing}.");
        }

        public static void LinkAll(out int linked, out int missing)
        {
            linked = 0; missing = 0;
            Dictionary<string, AudioClip> clips = LoadClips();

            foreach (string guid in AssetDatabase.FindAssets("t:DialogueData"))
            {
                DialogueData data = AssetDatabase.LoadAssetAtPath<DialogueData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.lines == null) continue;
                bool changed = false;
                foreach (DialogueLine line in data.lines)
                {
                    AudioClip clip;
                    clips.TryGetValue(Hash(line.speaker, line.text), out clip);
                    if (clip == null && HasWords(line.text)) missing++;
                    if (clip != null) linked++;
                    if (line.voice != clip) { line.voice = clip; changed = true; }
                }
                if (changed) EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Quiet version used by the story data menus.</summary>
        public static void LinkAll()
        {
            int a, b;
            LinkAll(out a, out b);
        }

        private static Dictionary<string, AudioClip> LoadClips()
        {
            var map = new Dictionary<string, AudioClip>();
            if (!AssetDatabase.IsValidFolder(VoiceFolder)) return map;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);   // VO_Speaker_1a2b3c4d
                int cut = name.LastIndexOf('_');
                if (cut < 0) continue;
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) map[name.Substring(cut + 1).ToLowerInvariant()] = clip;
            }
            return map;
        }

        private static bool HasWords(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text) if (char.IsLetter(c)) return true;
            return false;
        }

        /// <summary>FNV-1a 32-bit of "speaker\ntext" (same as generate_voices.py).</summary>
        public static string Hash(string speaker, string text)
        {
            string key = (speaker ?? "").Trim() + "\n" + (text ?? "").Replace("\r\n", "\n").Trim();
            uint h = 0x811C9DC5;
            foreach (byte b in Encoding.UTF8.GetBytes(key))
            {
                h ^= b;
                h *= 0x01000193;
            }
            return h.ToString("x8");
        }
    }
}
