using UnityEditor;
using UnityEngine;
using Cybertrace.Gameplay;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Creates the Chapter 1 story assets (evidence E01–E05 and conversations) from the story document.
    /// Existing assets are left alone, so text you edited in the Inspector isn't overwritten.
    /// </summary>
    public static class StoryDataCreator
    {
        public const string EvidenceFolder = "Assets/Data/Evidence";
        public const string DialogueFolder = "Assets/Data/Dialogue";

        [MenuItem("CYBERTRACE/Create Chapter 1 Story Data")]
        public static void CreateChapterOne()
        {
            EditorUtil.EnsureFolder(EvidenceFolder);
            EditorUtil.EnsureFolder(DialogueFolder);

            Evidence("E01", "Encrypted USB", "CEO office, desk drawer",
                "A black NEXUS-branded USB drive, hidden at the back of Adrian's desk drawer.",
                "Label (handwritten): \"A.C. \u2014 BACKUP\"\n\nThe drive is encrypted. It needs a computer to open.");

            Evidence("E02", "Handwritten note", "CEO office, desk",
                "A folded note in Adrian Cross's handwriting, tucked under his keyboard.",
                "The system is compromised.\nTrust neither the logs nor the people who maintain them.\n\n\u2014 A.");

            Evidence("E03", "Access records", "Security checkpoint terminal",
                "Building access log for the executive floor on the night of the death.",
                "EXECUTIVE FLOOR \u2014 ACCESS LOG\n" +
                "21:02  A. CROSS        CEO OFFICE      ENTRY\n" +
                "21:47  VISITOR BADGE   EXEC FLOOR      ENTRY\n" +
                "22:31  [RECORD DELETED]\n" +
                "22:58  ADMIN-ECOLE     SECURITY SYS    LOGIN\n" +
                "23:04  CCTV ARCHIVE    PURGED\n\n" +
                "Note: one record was deleted and CCTV was purged minutes later.");

            Evidence("E04", "Computer login history", "CEO computer",
                "Login history on Adrian's computer. The timestamps don't line up.",
                "WORKSTATION CEO-01 \u2014 LOGIN HISTORY\n" +
                "21:05  a.cross     LOGIN    OK\n" +
                "22:40  a.cross     LOGIN    OK   (remote session)\n" +
                "22:44  a.cross     DISK WIPE STARTED\n" +
                "22:51  SYSTEM      LOG MODIFIED BY: [hidden]\n\n" +
                "Someone used Adrian's account after he stopped answering calls.");

            Evidence("E05", "Broken glass", "CEO office, near the desk",
                "Shards of a crystal tumbler on the floor near the desk.",
                "The glass broke as it fell. A faint residue is left inside the largest shard.\n\nSuggests a disturbance shortly before death.");

            Dialogue("DLG_Ch1_Receptionist",
                ("Receptionist", "Investigator Morgan? Thank you for coming so quickly."),
                ("Receptionist", "Dr. Cross... he was found this morning in his office. Nobody's allowed in except the police and you."),
                ("Alex", "Who found him?"),
                ("Receptionist", "Security, at six. The cameras were down all night. Everyone's... avoiding questions."),
                ("Receptionist", "His office is at the end of the executive corridor. The guard at the checkpoint will let you through."));

            Dialogue("DLG_Ch1_Receptionist_Repeat",
                ("Receptionist", "The office is straight through security and down the corridor. Please... find out what happened."));

            Dialogue("DLG_Ch1_Guard",
                ("Security Guard", "You're the investigator. Go ahead."),
                ("Alex", "The cameras were down last night?"),
                ("Security Guard", "Footage is gone. Somebody wiped the archive. The access terminal's right there if you want the logs."));

            Dialogue("DLG_Ch1_Ending",
                ("Alex", "A deleted access record. A wiped disk. And now this..."),
                ("Alex", "This isn't just a murder. Someone is hiding something inside the system."));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CYBERTRACE: Chapter 1 story data ready in Assets/Data.");
        }

        private static void Evidence(string id, string title, string foundIn, string summary, string readable)
        {
            string path = $"{EvidenceFolder}/{id}_{title.Replace(" ", "")}.asset";
            if (AssetDatabase.LoadAssetAtPath<EvidenceData>(path) != null) return;

            EvidenceData data = ScriptableObject.CreateInstance<EvidenceData>();
            data.id = id;
            data.title = title;
            data.chapter = 1;
            data.foundIn = foundIn;
            data.summary = summary;
            data.readableText = readable;
            AssetDatabase.CreateAsset(data, path);
        }

        private static void Dialogue(string name, params (string speaker, string text)[] lines)
        {
            string path = $"{DialogueFolder}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<DialogueData>(path) != null) return;

            DialogueData data = ScriptableObject.CreateInstance<DialogueData>();
            data.lines = new DialogueLine[lines.Length];
            for (int i = 0; i < lines.Length; i++)
                data.lines[i] = new DialogueLine { speaker = lines[i].speaker, text = lines[i].text };
            AssetDatabase.CreateAsset(data, path);
        }

        public static EvidenceData LoadEvidence(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EvidenceData", new[] { EvidenceFolder }))
            {
                EvidenceData data = AssetDatabase.LoadAssetAtPath<EvidenceData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data != null && data.id == id) return data;
            }
            return null;
        }

        public static DialogueData LoadDialogue(string name) =>
            AssetDatabase.LoadAssetAtPath<DialogueData>($"{DialogueFolder}/{name}.asset");
    }
}
