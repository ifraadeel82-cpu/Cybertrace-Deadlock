using UnityEditor;
using UnityEngine;
using Cybertrace.Gameplay;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Creates the story assets (Chapter 1: E01–E05, Chapter 2: E06, plus conversations) from the story document.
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

        [MenuItem("CYBERTRACE/Create Chapter 2 Story Data")]
        public static void CreateChapterTwo()
        {
            EditorUtil.EnsureFolder(EvidenceFolder);
            EditorUtil.EnsureFolder(DialogueFolder);

            Evidence("E06", "Encrypted email", "Encrypted USB, decoded on Ethan's workstation",
                "An email recovered from Adrian's USB once the Caesar cipher was broken. The sender is hidden.",
                "FROM: [unknown]\nTO: [senior staff list]\nSUBJECT: RE: DL-config\n\n" +
                "\"The modifications must remain confidential. The original configuration cannot be restored until the external transfer is complete.\"\n\n" +
                "Decoded header on the drive: THE ENEMY IS INSIDE");

            Dialogue("DLG_Ch2_EthanRefuses",
                ("Ethan Cole", "IT is off limits. I don't care who sent you."),
                ("Alex", "Someone altered last night's access records. I need to see your systems."),
                ("Ethan Cole", "Internal security data stays internal. Bring me something real, or let me work."));

            Dialogue("DLG_Ch2_EthanWrongEvidence",
                ("Ethan Cole", "That doesn't prove anything. I've got actual problems to deal with."));

            Dialogue("DLG_Ch2_EthanAgrees",
                ("Ethan Cole", "...Where did you get this?"),
                ("Alex", "Adrian hid it in his desk."),
                ("Ethan Cole", "I know that file structure. It's protected by our internal encryption system."),
                ("Ethan Cole", "Fine. Plug it into my workstation. I'll help, but this stays between us."));

            Dialogue("DLG_Ch2_EthanHint",
                ("Ethan Cole", "The drive is on my workstation. Adrian liked old-school codes. Start there."));

            Dialogue("DLG_Ch2_AfterCipher",
                ("Alex", "\"The enemy is inside.\" The threat came from someone within NEXUS."),
                ("Alex", "There's an email on the drive too. And the admin login records are on this machine."));

            Dialogue("DLG_Ch2_AfterLogs",
                ("Alex", "ADMIN-ECOLE, logged in from an outside address at 22:58. The same account from the access records."),
                ("Alex", "E. Cole. Ethan's account. The research office should have the project files."));

            Dialogue("DLG_Ch2_EthanNervous",
                ("Alex", "Someone just warned me off the DEADLOCK files. Do you know anything about the modifications?"),
                ("Ethan Cole", "I... I noticed something wrong weeks ago."),
                ("Ethan Cole", "I thought I could investigate it myself. I should have reported it."));

            Dialogue("DLG_Ch2_Ending",
                ("Alex", "Repeated connections to the restricted server facility. Someone is still inside the system."),
                ("Alex", "And Ethan knew more than he said."));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CYBERTRACE: Chapter 2 story data ready in Assets/Data.");
        }

        [MenuItem("CYBERTRACE/Create Chapter 3 Story Data")]
        public static void CreateChapterThree()
        {
            EditorUtil.EnsureFolder(EvidenceFolder);
            EditorUtil.EnsureFolder(DialogueFolder);

            Evidence("E07", "Network logs", "Server room, network monitor",
                "Connection logs from the restricted server facility. One unknown device keeps reaching DEADLOCK's restricted services.",
                "SRV-FACILITY-B \u2014 CONNECTION LOG\n" +
                "01:12  DEV-7F3A  [unregistered]  \u2192  DEADLOCK/restricted-api   ALLOWED\n" +
                "01:40  DEV-7F3A  [unregistered]  \u2192  DEADLOCK/config-store     ALLOWED\n" +
                "02:05  DEV-7F3A  [unregistered]  \u2192  DEADLOCK/restricted-api   ALLOWED\n" +
                "02:14  DEV-7F3A  \u2192  [external IP]   OUTBOUND   1.2 GB\n\n" +
                "The same unknown device, again and again, with no registered owner.");

            Evidence("E08", "Contractor access card", "Dropped by the attacker",
                "An access card dropped by the masked attacker. It belongs to an external security contractor.",
                "EXTERNAL SECURITY CONTRACTOR\nACCESS: RESTRICTED SERVER FACILITY\n\nName and photo scratched off.\n" +
                "Someone gave an outsider access to the most restricted room in NEXUS.");

            Dialogue("DLG_Ch3_Intro",
                ("Alex", "The restricted server facility. Only a handful of people can get in here."),
                ("Alex", "Whoever has been connecting to it left traces. Logs, records, devices. Let's find them."));

            Dialogue("DLG_Ch3_Ambush",
                ("Attacker", "You should have stopped looking."),
                ("Alex", "Who sent you?"),
                ("Attacker", "Give me the storage device."),
                ("Alex", "No."));

            Dialogue("DLG_Ch3_Recording",
                ("Recorded message", "Target has recovered the evidence. Retrieve the storage device. Do not let them reach the archive."));

            Dialogue("DLG_Ch3_Ending",
                ("Alex", "He was hired to stop the investigation."),
                ("Alex", "Someone inside NEXUS is paying outside security to hide this. I need to get out of here."));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CYBERTRACE: Chapter 3 story data ready in Assets/Data.");
        }

        private static void Evidence(string id, string title, string foundIn, string summary, string readable)
        {
            string path = $"{EvidenceFolder}/{id}_{title.Replace(" ", "")}.asset";
            if (AssetDatabase.LoadAssetAtPath<EvidenceData>(path) != null) return;

            EvidenceData data = ScriptableObject.CreateInstance<EvidenceData>();
            data.id = id;
            data.title = title;
            data.chapter = ChapterOf(id);
            data.foundIn = foundIn;
            data.summary = summary;
            data.readableText = readable;
            AssetDatabase.CreateAsset(data, path);
        }

        // Evidence register: E01-E05 ch1, E06 ch2, E07-E08 ch3, E09-E10 ch4, E11-E14 ch5.
        private static int ChapterOf(string id)
        {
            int n;
            if (!int.TryParse(id.Substring(1), out n)) return 1;
            if (n <= 5) return 1;
            if (n == 6) return 2;
            if (n <= 8) return 3;
            if (n <= 10) return 4;
            return 5;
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
