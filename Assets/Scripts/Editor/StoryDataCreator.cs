using UnityEditor;
using UnityEngine;
using Cybertrace.Gameplay;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Creates the story assets (Chapters 1 to 5: E01–E14, plus conversations) from the story document.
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
            VoiceLinker.LinkAll();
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
            VoiceLinker.LinkAll();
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
            VoiceLinker.LinkAll();
            Debug.Log("CYBERTRACE: Chapter 3 story data ready in Assets/Data.");
        }

        [MenuItem("CYBERTRACE/Create Chapter 4 Story Data")]
        public static void CreateChapterFour()
        {
            EditorUtil.EnsureFolder(EvidenceFolder);
            EditorUtil.EnsureFolder(DialogueFolder);

            Evidence("E09", "Deleted project files", "Research office computer (recovered from the recycle store)",
                "Deleted DEADLOCK project files. They show unauthorised changes to DEADLOCK, approved at executive level.",
                "RECOVERED FILES \u2014 /projects/DEADLOCK/.dl_mod\n\n" +
                "dl_mod_request_07.doc   change: enable external data transfer\n" +
                "dl_mod_request_08.doc   change: hide transfer logs from IT security\n" +
                "dl_mod_signoff.pdf      <color=#DB3845>APPROVED: V. HAYES, CTO</color>\n\n" +
                "Deleted two days after Adrian Cross's death.");

            Evidence("E10", "Financial records", "Executive archive, records terminal",
                "Payments to a shell company tied to the external security contractor. Every payment was authorised by Marcus Reed.",
                "NEXUS FINANCE \u2014 RESTRICTED LEDGER\n\n" +
                "Payee: shell company (no staff, no office)\n" +
                "Linked to: external security contractor (see access card)\n\n" +
                "  12 payments, last one 3 days before Adrian's death\n" +
                "  <color=#DB3845>AUTHORISED BY: M. REED, CFO</color>\n\n" +
                "The same company funds the DEADLOCK modification project.");

            Dialogue("DLG_Ch4_Intro",
                ("Alex", "The access card, the network logs, the recording. Someone at the top of NEXUS is behind this."),
                ("Alex", "Ethan Cole, Victoria Hayes, Marcus Reed. Time to compare their stories with the evidence."));

            // Interview 1: Ethan (story text)
            Dialogue("DLG_Ch4_Ethan",
                ("Alex", "The suspicious administrator account was yours, Ethan. Explain."),
                ("Ethan Cole", "I found a backdoor in DEADLOCK. Someone was using privileged access to transfer data outside the company."),
                ("Alex", "Why didn't you report it?"),
                ("Ethan Cole", "Because the access was coming from an executive-level account. I knew reporting it could put me in danger."),
                ("Alex", "So you were investigating the compromise, not creating it."),
                ("Alex", "The deleted project files should still be recoverable on the research computer."));

            // Interview 2: Victoria (story text)
            Dialogue("DLG_Ch4_VictoriaDenies",
                ("Alex", "DEADLOCK project files were deleted after Adrian died. What do you know about that?"),
                ("Victoria Hayes", "Nothing. I don't know anything about missing files."));
            Dialogue("DLG_Ch4_VictoriaWrongEvidence",
                ("Victoria Hayes", "That has nothing to do with me."));
            Dialogue("DLG_Ch4_VictoriaAdmits",
                ("Alex", "Your signature is on the deleted configuration records."),
                ("Victoria Hayes", "Marcus told me the modifications were necessary for a private security project. I approved them. I didn't know he was using the system to sell information."),
                ("Alex", "And Adrian found out?"),
                ("Victoria Hayes", "..."),
                ("Victoria Hayes", "I didn't kill Adrian."));

            // Interview 3: Olivia (story text)
            Dialogue("DLG_Ch4_Olivia",
                ("Alex", "Olivia Park? I'm investigating Adrian's death."),
                ("Olivia Park", "I saw data leaving the network through a connection that shouldn't have existed. I told Adrian. He said he would handle it."),
                ("Olivia Park", "I copied the confidential files to a USB drive, to keep the original evidence safe."),
                ("Olivia Park", "And I saw someone near the executive offices I didn't recognise. An external security contractor."),
                ("Alex", "The same kind of contractor who attacked me. This goes all the way to senior leadership."));

            // Interview 4: Marcus (story text)
            Dialogue("DLG_Ch4_MarcusCalm",
                ("Marcus Reed", "Adrian was a brilliant man. His death is a tragedy. I hope you find whoever did this."),
                ("Marcus Reed", "I had nothing to do with any unauthorised project."));
            Dialogue("DLG_Ch4_MarcusWrongEvidence",
                ("Marcus Reed", "Is that all? I have a company to run."));
            Dialogue("DLG_Ch4_MarcusPressed",
                ("Alex", "Someone hired an external contractor to attack me. The payment came through a company connected to NEXUS."),
                ("Marcus Reed", "I suggest you be careful about the conclusions you draw."),
                ("Marcus Reed", "This interview is over."));

            Dialogue("DLG_Ch4_Archive",
                ("Alex", "Payments to a shell company tied to the contractor. Authorised by Marcus Reed."),
                ("Alex", "Marcus, the illegal operation and the attack. It all connects."),
                ("Alex", "But one piece is still missing: the original DEADLOCK records."));

            Dialogue("DLG_Ch4_Ending",
                ("Alex", "The access card data points to one more restricted room: the AI research laboratory."),
                ("Alex", "That's where DEADLOCK began. That's where I'll find the original records."));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VoiceLinker.LinkAll();
            Debug.Log("CYBERTRACE: Chapter 4 story data ready in Assets/Data.");
        }

        [MenuItem("CYBERTRACE/Create Chapter 5 Story Data")]
        public static void CreateChapterFive()
        {
            EditorUtil.EnsureFolder(EvidenceFolder);
            EditorUtil.EnsureFolder(DialogueFolder);

            // Evidence text written by Claude from the story outline (editable in the Inspector).
            Evidence("E11", "Contractor communication", "AI laboratory, server archive",
                "Private messages between an executive and the external security contractor, kept in the lab's server archive.",
                "SERVER ARCHIVE \u2014 PRIVATE RELAY (recovered)\n\n" +
                "TO: contractor DEV-7F3A\n" +
                "\"The investigator has the storage device. Recover it before it reaches the archive.\n" +
                " Payment through the usual company.\"\n\n" +
                "REPLY: \"Understood. Server facility B, tonight.\"\n\n" +
                "<color=#DB3845>Relay account registered to: M. REED, CFO</color>");

            Evidence("E12", "Original DEADLOCK configuration", "AI laboratory, central DEADLOCK terminal",
                "Adrian's original DEADLOCK configuration, compared with the one running now. The system was changed to copy confidential data to an outside server.",
                "CONFIGURATION COMPARISON\n\n" +
                "                   ORIGINAL (A. Cross)    CURRENT\n" +
                "mode               defensive monitor      defensive monitor\n" +
                "client_data        encrypted, local       encrypted, local\n" +
                "<color=#DB3845>export_target      disabled               185.220.101.7 (external)</color>\n\n" +
                "The change has no NEXUS signature. It collects and transfers confidential information without authorisation.");

            Evidence("E13", "Meeting record", "AI laboratory, Adrian's archive cabinet",
                "Adrian's encrypted record, written on the night he died. It names the person controlling the operation.",
                "PRIVATE RECORD \u2014 A. CROSS (decrypted)\n\n" +
                "Calendar: 21:30 tonight \u2014 M. Reed, my office.\n\n" +
                "I showed Marcus the export logs. He didn't deny them.\n" +
                "He said DEADLOCK 'pays for everything' and told me to think about the company.\n\n" +
                "<color=#DB3845>If anything happens to me: Marcus Reed controls the operation.</color>\n" +
                "Copies are on Olivia's USB. The originals stay in the lab archive.");

            Evidence("E14", "Forensic report", "AI laboratory, investigation archive terminal",
                "The police lab report on the broken glass from Adrian's office (E05).",
                "FORENSIC REPORT \u2014 CASE NX-0613\n\n" +
                "Item: crystal tumbler shards, CEO office\n" +
                "Residue: fast-acting poison\n" +
                "Fingerprints: A. CROSS, <color=#DB3845>M. REED</color>\n\n" +
                "Conclusion: Dr. Cross was poisoned shortly before 22:30.");

            // Connecting lines (written by Claude, editable)
            Dialogue("DLG_Ch5_Intro",
                ("Alex", "The AI research laboratory. This is where Adrian built DEADLOCK."),
                ("Alex", "If the original records still exist, they're here."));
            Dialogue("DLG_Ch5_ContractorFound",
                ("Alex", "Orders to the contractor, sent through a private relay. Registered to Marcus Reed."));
            Dialogue("DLG_Ch5_ConfigFound",
                ("Alex", "There it is. The original configuration never sent anything outside NEXUS."),
                ("Alex", "Someone switched the export on and pointed it at an outside server."));
            Dialogue("DLG_Ch5_MeetingFound",
                ("Alex", "Adrian met Marcus the night he died. He knew exactly who was behind this."));
            Dialogue("DLG_Ch5_ForensicFound",
                ("Alex", "Poison in the glass. And Marcus Reed's fingerprints on it."));

            // Final confrontation (story text)
            Dialogue("DLG_Ch5_Confrontation",
                ("Marcus Reed", "You think you've solved something? You have no idea how much is at stake."),
                ("Alex", "Adrian knew. That's why you killed him."),
                ("Marcus Reed", "He was going to ruin everything we built."),
                ("Alex", "You used this company. You used everyone here."),
                ("Marcus Reed", "I gave this company power. I made it valuable. Nobody was supposed to find out."));
            Dialogue("DLG_Ch5_Purge",
                ("Alex", "He's starting a data purge. I have to stop it!"));
            Dialogue("DLG_Ch5_PurgeStopped",
                ("Alex", "Purge aborted. The archive is safe."));
            Dialogue("DLG_Ch5_PurgeFailed",
                ("Alex", "No... the archive is corrupted."));
            Dialogue("DLG_Ch5_Struggle",
                ("Marcus Reed", "You should have left this alone!"));
            Dialogue("DLG_Ch5_Final",
                ("Marcus Reed", "You won't get away with this."),
                ("Alex", "This ends now."));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VoiceLinker.LinkAll();
            Debug.Log("CYBERTRACE: Chapter 5 story data ready in Assets/Data.");
        }

        /// <summary>
        /// Alex's last words outside NEXUS, for his friend Adrian (user asked for them, 2026-12-21; written by Claude,
        /// editable in Assets/Data/Dialogue/DLG_Epilogue_Farewell). Used by the EpilogueDirector.
        /// </summary>
        public static DialogueData CreateEpilogueFarewell()
        {
            EditorUtil.EnsureFolder(DialogueFolder);
            Dialogue("DLG_Epilogue_Farewell",
                ("Alex", "It's over, Adrian."),
                ("Alex", "You saw what Marcus was doing, and you tried to stop him on your own. I wish you'd called me."),
                ("Alex", "Everything you built, everything you protected... the truth is out now. They can't bury it."),
                ("Alex", "Rest easy, my friend. I'll take it from here."));
            AssetDatabase.SaveAssets();
            VoiceLinker.LinkAll();
            return LoadDialogue("DLG_Epilogue_Farewell");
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
