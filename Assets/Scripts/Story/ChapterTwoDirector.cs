using System.Collections;
using UnityEngine;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Chapter 2, The Encrypted Truth.
    /// IT department: Ethan refuses -> show him the USB -> Caesar cipher -> E06 email -> login log puzzle
    /// -> research office -> hacker message -> confront Ethan -> server facility alert -> save.
    /// </summary>
    public class ChapterTwoDirector : ChapterDirector
    {
        // Story flags used in this chapter (also used by doors/computers built by the editor tool).
        public const string FlagEthanRefused = "ch2_ethan_refused";
        public const string FlagEthanAgreed = "ch2_ethan_agreed";
        public const string FlagResearchUnlocked = "ch2_research_unlocked";
        public const string FlagIntrusion = "ch2_intrusion_seen";
        public const string FlagConfronted = "ch2_ethan_confronted";
        public const string PuzzleCaesar = "ch2_caesar";
        public const string PuzzleLogs = "ch2_logs";

        [Header("Ethan")]
        [SerializeField] private ScriptedInteractable ethan;
        [SerializeField] private string evidenceThatConvincesEthan = "E01";

        [Header("Conversations")]
        [SerializeField] private DialogueData ethanRefuses;
        [SerializeField] private DialogueData ethanWrongEvidence;
        [SerializeField] private DialogueData ethanAgrees;
        [SerializeField] private DialogueData ethanHint;
        [SerializeField] private DialogueData afterCipher;
        [SerializeField] private DialogueData afterLogs;
        [SerializeField] private DialogueData ethanNervous;
        [SerializeField] private DialogueData endingDialogue;

        [Header("Puzzle 1: Caesar cipher")]
        [SerializeField] private string encryptedMessage = "WKH HQHPB LV LQVLGH";
        [SerializeField] private string decryptedMessage = "THE ENEMY IS INSIDE";
        [TextArea(2, 3)]
        [SerializeField] private string cipherHint = "Julius Caesar hid messages by moving every letter the same number of places along the alphabet. Turn the letter wheel until W becomes T, then decode each letter.";

        [Header("Puzzle 2: login records")]
        [SerializeField] private string logQuestion = "One of these logins came from OUTSIDE the NEXUS network. Find it.";
        [SerializeField] private string[] logRows =
        {
            "21:58    v.hayes        10.0.4.21         LOGIN     DL-RESEARCH",
            "22:03    o.park         10.0.6.88         LOGIN     DEV-WORKSTATION",
            "22:15    m.reed         10.0.1.12         LOGIN     FINANCE-SRV",
            "22:30    svc-backup     10.0.9.2          JOB       NIGHTLY-BACKUP",
            "22:58    admin-ecole    185.220.101.7     ADMIN     SECURITY-SYS",
            "23:12    helpdesk       10.0.3.15         LOGIN     TICKETS",
        };
        [SerializeField] private int suspiciousRow = 4;
        [SerializeField] private string logWrongHint = "That one looks normal. NEXUS internal addresses start with 10.0. Look for one that doesn't.";

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip alertSound;

        private void Reset()
        {
            chapterNumber = 2;
            earlierEvidence = new[] { "E01", "E02", "E03", "E04", "E05" };
            earlierFlags = new[] { "ch1_usb_email_read", "ch1_complete" };
        }

        public override IEnumerator Run(bool startedFromSave)
        {
            ComputerUI.PuzzleRequested += OnPuzzleRequested;
            MusicManager.SetBase(MusicMood.Calm);

            // ---- Title card, then fade in
            UIFocus.Open(this);
            ScreenFader.Instance.SetBlack(true);
            CinematicTextUI.Instance.Show("CHAPTER 2", "THE ENCRYPTED TRUTH", UITheme.Teal);
            yield return new WaitForSecondsRealtime(2.5f);
            CinematicTextUI.Instance.Hide();
            StoryFlags.Set("ch1_complete"); // makes sure the IT door is open
            yield return ScreenFader.Instance.FadeIn(1.5f);
            UIFocus.Close(this);

            // ---- 1. Ethan refuses
            Objectives.Set("Visit the IT department and look into the altered access records.", "NPC_Ethan");
            ethan.SetAction("Talk to", "Ethan Cole", () => StartCoroutine(Talk(ethanRefuses, FlagEthanRefused)));
            yield return WaitForFlag(FlagEthanRefused);

            // ---- 2. Show him the right evidence
            Objectives.Set("Convince Ethan: show him what Adrian left behind.", "NPC_Ethan");
            ethan.SetAction("Show evidence to", "Ethan", AskForEvidence);
            yield return WaitForFlag(FlagEthanAgreed);
            MusicManager.SetBase(MusicMood.Investigation);
            ethan.SetAction("Talk to", "Ethan", () => DialogueUI.Instance.Play(ethanHint));

            // ---- 3. Caesar cipher on Ethan's workstation
            Objectives.Set("Decode the encrypted note on Ethan's workstation.", "EthanWorkstation (E06)");
            yield return WaitForFlag(ComputerUI.SolvedFlag(PuzzleCaesar));

            // ---- 4. Login log analysis
            Objectives.Set("Read the decrypted email, then analyse the admin login records.", "EthanWorkstation (E06)");
            yield return WaitForFlag(ComputerUI.SolvedFlag(PuzzleLogs));

            // ---- 5. Research office
            while (UIFocus.IsAnyOpen) yield return null;
            StoryFlags.Set(FlagResearchUnlocked);
            Objectives.Set("Search the research office computer for the deleted DEADLOCK files.", "Door_ResearchOffice", "ResearchTerminal");
            yield return WaitForFlag(FlagIntrusion);
            MusicManager.Push(this, MusicMood.Tension); // the hacker's message, until the chapter ends
            while (UIFocus.IsAnyOpen) yield return null;

            // ---- 6. Confront Ethan
            Objectives.Set("Ask Ethan what he knows about the DEADLOCK modifications.", "NPC_Ethan");
            ethan.SetAction("Talk to", "Ethan Cole", () => StartCoroutine(Talk(ethanNervous, FlagConfronted)));
            yield return WaitForFlag(FlagConfronted);
            ethan.ClearAction();

            yield return Ending();
            ComputerUI.PuzzleRequested -= OnPuzzleRequested;
        }

        // ---------------------------------------------------------------- Ethan

        private IEnumerator Talk(DialogueData dialogue, string flagWhenDone)
        {
            ethan.ClearAction(); // no double-trigger while talking
            yield return DialogueUI.Instance.PlayAndWait(dialogue);
            StoryFlags.Set(flagWhenDone);
        }

        private void AskForEvidence()
        {
            JournalUI.Instance.OpenForPresent("What will you show Ethan?", chosen =>
            {
                if (chosen == null) return; // backed out
                if (chosen.id == evidenceThatConvincesEthan) StartCoroutine(Talk(ethanAgrees, FlagEthanAgreed));
                else DialogueUI.Instance.Play(ethanWrongEvidence);
            });
        }

        // ---------------------------------------------------------------- Puzzles

        private void OnPuzzleRequested(string puzzleId, TerminalEntry entry)
        {
            if (puzzleId == PuzzleCaesar)
            {
                CipherPuzzleUI.Instance.Open(encryptedMessage, decryptedMessage, cipherHint, () =>
                {
                    StoryFlags.Set(ComputerUI.SolvedFlag(PuzzleCaesar));
                    ComputerUI.Instance.ShowEntry(entry);
                    DialogueUI.Instance.Play(afterCipher);
                });
            }
            else if (puzzleId == PuzzleLogs)
            {
                LogPuzzleUI.Instance.Open("NEXUS SECURITY  \u2022  ADMIN LOGIN RECORDS (LAST NIGHT)", logQuestion,
                    logRows, suspiciousRow, logWrongHint, () =>
                    {
                        StoryFlags.Set(ComputerUI.SolvedFlag(PuzzleLogs));
                        ComputerUI.Instance.ShowEntry(entry);
                        DialogueUI.Instance.Play(afterLogs);
                    });
            }
        }

        // ---------------------------------------------------------------- Ending

        private IEnumerator Ending()
        {
            Objectives.Set("");
            yield return new WaitForSeconds(0.8f);
            if (sfxSource != null && alertSound != null) sfxSource.PlayOneShot(alertSound);
            NotificationUI.Instance.Show("<color=#DB3845>SECURITY ALERT</color>",
                "Repeated unauthorised connections: Restricted Server Facility");
            yield return new WaitForSeconds(2.5f);
            yield return DialogueUI.Instance.PlayAndWait(endingDialogue);

            UIFocus.Open(this);
            MusicManager.Pop(this);
            MusicManager.SetBase(MusicMood.Reveal);
            yield return ScreenFader.Instance.FadeOut(1.5f);
            CinematicTextUI.Instance.Show("CHAPTER 2 COMPLETE", "THE ENCRYPTED TRUTH", UITheme.Teal);

            StoryFlags.Set("ch2_complete");
            SaveSystem.Save(new SaveData
            {
                chapter = 3,
                evidenceIds = EvidenceManager.Instance.GetCollectedIds(),
                flags = StoryFlags.GetAll(),
            });

            yield return new WaitForSecondsRealtime(4f);
            CinematicTextUI.Instance.Hide();
            UIFocus.Close(this);
        }

        private static IEnumerator WaitForFlag(string flag)
        {
            while (!StoryFlags.Has(flag)) yield return new WaitForSeconds(0.2f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            ComputerUI.PuzzleRequested -= OnPuzzleRequested;
        }
    }
}
