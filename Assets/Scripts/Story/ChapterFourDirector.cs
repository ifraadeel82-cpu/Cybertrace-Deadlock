using System.Collections;
using UnityEngine;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Chapter 4, The Betrayal (Headquarters, executive floor).
    /// Interview Ethan -> recover E09 on the research computer -> Victoria (show E09) -> Olivia
    /// -> Marcus (show E08) -> executive archive opens -> E10 financial records -> AI lab located -> save.
    /// Interviews play "Interrogation" music; the archive discovery plays "Reveal".
    /// </summary>
    public class ChapterFourDirector : ChapterDirector
    {
        // Story flags (doors and computers built by the editor tool use them too).
        public const string FlagEthanDone = "ch4_ethan_done";
        public const string FlagVictoriaReady = "ch4_victoria_ready";   // conference room door
        public const string FlagVictoriaDone = "ch4_victoria_done";
        public const string FlagOliviaDone = "ch4_olivia_done";        // boardroom door
        public const string FlagMarcusDone = "ch4_marcus_done";        // archive door
        public const string FlagComplete = "ch4_complete";

        [Header("Suspects (Talk/Show evidence prompts are set by this script)")]
        [SerializeField] private ScriptedInteractable ethan;
        [SerializeField] private ScriptedInteractable victoria;
        [SerializeField] private ScriptedInteractable olivia;
        [SerializeField] private ScriptedInteractable marcus;
        [Tooltip("Found by name if the reference is lost (Ethan belongs to the Chapter 2 objects).")]
        [SerializeField] private string ethanObjectName = "NPC_Ethan";

        [Header("Evidence")]
        [SerializeField] private string deletedFilesId = "E09";
        [SerializeField] private string financialRecordsId = "E10";
        [SerializeField] private string evidenceForVictoria = "E09";
        [SerializeField] private string evidenceForMarcus = "E08";

        [Header("Conversations")]
        [SerializeField] private DialogueData intro;
        [SerializeField] private DialogueData ethanInterview;
        [SerializeField] private DialogueData victoriaDenies;
        [SerializeField] private DialogueData victoriaWrongEvidence;
        [SerializeField] private DialogueData victoriaAdmits;
        [SerializeField] private DialogueData oliviaInterview;
        [SerializeField] private DialogueData marcusCalm;
        [SerializeField] private DialogueData marcusWrongEvidence;
        [SerializeField] private DialogueData marcusPressed;
        [SerializeField] private DialogueData archiveDialogue;
        [SerializeField] private DialogueData endingDialogue;

        private bool busy;

        private void Reset()
        {
            chapterNumber = 4;
            earlierEvidence = new[] { "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08" };
            earlierFlags = new[] { "ch1_usb_email_read", "ch1_complete", "ch2_research_unlocked", "ch2_complete", "ch3_complete" };
        }

        public override IEnumerator Run(bool startedFromSave)
        {
            if (ethan == null)
            {
                GameObject found = GameObject.Find(ethanObjectName);
                if (found != null) ethan = found.GetComponent<ScriptedInteractable>();
            }
            ClearAll();
            MusicManager.SetBase(MusicMood.Investigation);

            // ---- Title card, fade in, Alex's thoughts
            UIFocus.Open(this);
            ScreenFader.Instance.SetBlack(true);
            CinematicTextUI.Instance.Show("CHAPTER 4", "THE BETRAYAL", UITheme.Teal);
            yield return new WaitForSecondsRealtime(2.5f);
            CinematicTextUI.Instance.Hide();
            yield return ScreenFader.Instance.FadeIn(1.5f);
            UIFocus.Close(this);
            if (intro != null) yield return DialogueUI.Instance.PlayAndWait(intro);

            // ---- Interview 1: Ethan
            Objectives.Set("Question Ethan Cole in the IT department.", "NPC_Ethan");
            SetTalk(ethan, "Ethan Cole", ethanInterview, FlagEthanDone);
            yield return WaitForFlag(FlagEthanDone);

            // ---- Deleted project files on the research computer
            Objectives.Set("Recover the deleted project files on the research office computer.", "ResearchTerminal");
            yield return WaitForEvidence(deletedFilesId);
            while (UIFocus.IsAnyOpen) yield return null;

            // ---- Interview 2: Victoria (denies, then the deleted files make her talk)
            StoryFlags.Set(FlagVictoriaReady);
            Objectives.Set("Question Victoria Hayes in the conference room.", "Door_ConferenceRoom", "NPC_Victoria");
            SetTalk(victoria, "Victoria Hayes", victoriaDenies, "ch4_victoria_denied");
            yield return WaitForFlag("ch4_victoria_denied");
            Objectives.Set("Victoria denies everything. Show her what you recovered.", "NPC_Victoria");
            SetPresent(victoria, "Victoria", evidenceForVictoria, victoriaAdmits, victoriaWrongEvidence, FlagVictoriaDone);
            yield return WaitForFlag(FlagVictoriaDone);

            // ---- Interview 3: Olivia
            Objectives.Set("Find Olivia Park in the IT department.", "NPC_Olivia");
            SetTalk(olivia, "Olivia Park", oliviaInterview, FlagOliviaDone);
            yield return WaitForFlag(FlagOliviaDone);

            // ---- Interview 4: Marcus (calm, then the access card)
            Objectives.Set("Question Marcus Reed in the executive boardroom.", "Door_Boardroom", "NPC_Marcus");
            SetTalk(marcus, "Marcus Reed", marcusCalm, "ch4_marcus_met");
            yield return WaitForFlag("ch4_marcus_met");
            Objectives.Set("Confront Marcus with the evidence from the server room.", "NPC_Marcus");
            SetPresent(marcus, "Marcus", evidenceForMarcus, marcusPressed, marcusWrongEvidence, "ch4_marcus_pressed");
            yield return WaitForFlag("ch4_marcus_pressed");
            yield return MarcusLeaves();
            StoryFlags.Set(FlagMarcusDone); // the archive door opens with the contractor's card

            // ---- Executive archive: financial records
            Objectives.Set("Use the contractor's access card on the executive archive. Find the financial records.", "Door_ExecutiveArchive", "ArchiveRecordsTerminal (E10)");
            yield return WaitForEvidence(financialRecordsId);
            while (UIFocus.IsAnyOpen) yield return null;
            MusicManager.SetBase(MusicMood.Reveal);
            if (archiveDialogue != null) yield return DialogueUI.Instance.PlayAndWait(archiveDialogue);

            yield return Ending();
        }

        // ---------------------------------------------------------------- Interviews

        private void SetTalk(ScriptedInteractable who, string name, DialogueData dialogue, string flagWhenDone)
        {
            if (who == null) { StoryFlags.Set(flagWhenDone); return; } // character missing: don't block the story
            who.SetAction("Question", name, () => StartCoroutine(Talk(who, dialogue, flagWhenDone)));
        }

        private IEnumerator Talk(ScriptedInteractable who, DialogueData dialogue, string flagWhenDone)
        {
            if (busy) yield break;
            busy = true;
            who.ClearAction(); // no double-trigger while talking
            MusicManager.Push(this, MusicMood.Interrogation);
            SeatedMeeting meeting = MeetingOf(who);
            if (dialogue != null)
            {
                // Victoria/Marcus: Alex sits down opposite them (Marcus: dim interrogation light) for the talk.
                if (meeting != null) yield return meeting.Run(DialogueUI.Instance.PlayAndWait(dialogue));
                else yield return DialogueUI.Instance.PlayAndWait(dialogue);
            }
            MusicManager.Pop(this);
            busy = false;
            StoryFlags.Set(flagWhenDone);
        }

        private void SetPresent(ScriptedInteractable who, string name, string rightId, DialogueData right, DialogueData wrong, string flagWhenDone)
        {
            if (who == null) { StoryFlags.Set(flagWhenDone); return; }
            who.SetAction("Show evidence to", name, () => Present($"What will you show {name}?", rightId, who, right, wrong, flagWhenDone));
        }

        /// <summary>Opens the journal; the right evidence plays "convinced", anything else plays "wrong".</summary>
        private void Present(string prompt, string rightId, ScriptedInteractable who, DialogueData right, DialogueData wrong, string flagWhenDone)
        {
            if (busy) return;
            JournalUI.Instance.OpenForPresent(prompt, chosen =>
            {
                if (chosen == null) return; // backed out
                if (chosen.id == rightId) StartCoroutine(Talk(who, right, flagWhenDone));
                else if (wrong != null) StartCoroutine(Wrong(who, wrong));
            });
        }

        private IEnumerator Wrong(ScriptedInteractable who, DialogueData wrong)
        {
            if (busy) yield break;
            busy = true;
            SeatedMeeting meeting = MeetingOf(who);
            if (meeting != null) yield return meeting.Run(DialogueUI.Instance.PlayAndWait(wrong));
            else yield return DialogueUI.Instance.PlayAndWait(wrong);
            busy = false;
        }

        private static SeatedMeeting MeetingOf(ScriptedInteractable who)
        {
            if (who == null) return null;
            SeatedMeeting m = who.GetComponentInParent<SeatedMeeting>();
            return m != null ? m : who.GetComponentInChildren<SeatedMeeting>();
        }

        /// <summary>Marcus ends the interview: short fade, and he is gone.</summary>
        private IEnumerator MarcusLeaves()
        {
            while (UIFocus.IsAnyOpen) yield return null;
            if (marcus == null) yield break;
            marcus.ClearAction();
            UIFocus.Open(this);
            yield return ScreenFader.Instance.FadeOut(0.8f);
            marcus.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return ScreenFader.Instance.FadeIn(0.8f);
            UIFocus.Close(this);
        }

        // ---------------------------------------------------------------- Ending

        private IEnumerator Ending()
        {
            Objectives.Set("");
            if (endingDialogue != null) yield return DialogueUI.Instance.PlayAndWait(endingDialogue);

            UIFocus.Open(this);
            yield return ScreenFader.Instance.FadeOut(1.5f);
            CinematicTextUI.Instance.Show("CHAPTER 4 COMPLETE", "THE BETRAYAL", UITheme.Teal);

            StoryFlags.Set(FlagComplete);
            SaveSystem.Save(new SaveData
            {
                chapter = 5,
                evidenceIds = EvidenceManager.Instance.GetCollectedIds(),
                flags = StoryFlags.GetAll(),
            });

            yield return new WaitForSecondsRealtime(4f);
            CinematicTextUI.Instance.Hide();
            UIFocus.Close(this);
        }

        // ---------------------------------------------------------------- Helpers

        private void ClearAll()
        {
            foreach (ScriptedInteractable s in new[] { ethan, victoria, olivia, marcus })
                if (s != null) s.ClearAction();
        }

        private static IEnumerator WaitForFlag(string flag)
        {
            while (!StoryFlags.Has(flag)) yield return new WaitForSeconds(0.2f);
        }

        private static IEnumerator WaitForEvidence(string id)
        {
            while (EvidenceManager.Instance == null || !EvidenceManager.Instance.Has(id)) yield return new WaitForSeconds(0.25f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            MusicManager.Pop(this);
        }
    }
}
