using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using Cybertrace.Cameras;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Chapter 5, DEADLOCK: The Final Truth (AILab scene).
    /// Final evidence (E11, E12 required; E13, E14 optional) -> Marcus enters -> confrontation -> data purge
    /// (30 s to stop it) -> third-person fight -> cut-away gunshot -> archive screen -> epilogue (3 endings) -> save.
    /// The last scene (Alex leaving HQ, phone message, THE END) is EpilogueDirector in Headquarters.
    /// </summary>
    public class ChapterFiveDirector : ChapterDirector
    {
        public const string PuzzleConfig = "ch5_config";
        public const string FlagPurgeFailed = "ch5_purge_failed";
        public const string FlagComplete = "ch5_complete";
        public const string EndingFlagPrefix = "ending_";

        [Header("Player")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerAnimator playerAnimator;
        [SerializeField] private CameraManager cameraManager;

        [Header("Marcus")]
        [SerializeField] private EnemyAI marcus;
        [SerializeField] private string marcusName = "MARCUS REED";
        [Tooltip("Where Marcus stops after walking in.")]
        [SerializeField] private Transform marcusStopPoint;
        [Tooltip("Purge console (Marcus walks here and starts the purge).")]
        [SerializeField] private Transform purgePoint;
        [Tooltip("Security locker: Marcus goes for it in the final cinematic.")]
        [SerializeField] private Transform lockerPoint;
        [SerializeField] private Transform playerFightStart;
        [SerializeField] private Transform marcusFightStart;
        [Tooltip("The fight ends (cinematic starts) when Marcus is down to this much health.")]
        [SerializeField, Range(0.05f, 0.9f)] private float cinematicAtHealth = 0.35f;

        [Header("Lab objects")]
        [SerializeField] private StoryDoor entranceDoor;
        [SerializeField] private FacilityAlarm alarm;
        [SerializeField] private ComputerTerminal centralTerminal;
        [Tooltip("Collider in front of the central terminal, used only during the purge.")]
        [SerializeField] private ScriptedInteractable purgeAbort;
        [SerializeField] private GameObject screenRecovered;
        [SerializeField] private GameObject screenCorrupted;

        [Header("Cinematic camera (disabled until the final scene)")]
        [SerializeField] private CinemachineCamera cinematicCamera;
        [SerializeField] private Transform terminalShotStart;
        [SerializeField] private Transform terminalShotEnd;
        [SerializeField] private AudioClip gunshot;

        [Header("Evidence")]
        [SerializeField] private string contractorId = "E11";
        [SerializeField] private string configId = "E12";
        [SerializeField] private string meetingId = "E13";
        [SerializeField] private string forensicId = "E14";

        [Header("Puzzle: original configuration comparison (E12)")]
        [TextArea(1, 3)] [SerializeField] private string configQuestion =
            "Three settings changed since Adrian's original. Two are signed NEXUS updates. Flag the change nobody authorised.";
        [SerializeField] private string[] configRows =
        {
            "mode              defensive monitor      \u2192  defensive monitor",
            "threat_feed       nexus-intel v4         \u2192  nexus-intel v5        (signed: NEXUS IT)",
            "client_data       encrypted, local       \u2192  encrypted, local",
            "export_target     disabled               \u2192  185.220.101.7         (no signature)",
            "update_channel    stable                 \u2192  stable-2026.11        (signed: NEXUS IT)",
            "audit_log         enabled                \u2192  enabled",
        };
        [SerializeField] private int configAnswer = 3;
        [SerializeField] private string configWrongHint = "That change has a valid NEXUS signature. Look for the one that sends data outside the company.";

        [Header("Puzzle: stop the purge")]
        [SerializeField] private float purgeSeconds = 30f;
        [SerializeField] private string[] purgeRows =
        {
            "PID 1042   dl_core            user: system     AI core service",
            "PID 1187   backup_sync        user: system     nightly backup",
            "PID 2213   purge.exec         user: m.reed     wiping /archive/original   \u2588\u2588\u2588\u2591\u2591",
            "PID 2290   net_monitor        user: e.cole     network monitor",
            "PID 2301   ui_session         user: guest      this terminal",
        };
        [SerializeField] private int purgeAnswer = 2;

        [Header("Conversations")]
        [SerializeField] private DialogueData intro;
        [SerializeField] private DialogueData contractorFound;
        [SerializeField] private DialogueData configFound;
        [SerializeField] private DialogueData meetingFound;
        [SerializeField] private DialogueData forensicFound;
        [SerializeField] private DialogueData confrontation;
        [SerializeField] private DialogueData purgeStarted;
        [SerializeField] private DialogueData purgeStopped;
        [SerializeField] private DialogueData purgeFailed;
        [SerializeField] private DialogueData struggle;
        [SerializeField] private DialogueData finalWords;

        private bool contractorSaid, configSaid, meetingSaid, forensicSaid;
        private bool purgeSolved, purgePuzzleOpen;
        private float purgeEnd;
        private AudioSource sfx;

        private void Reset()
        {
            chapterNumber = 5;
            earlierEvidence = new[] { "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08", "E09", "E10" };
            earlierFlags = new[] { "ch1_usb_email_read", "ch1_complete", "ch2_research_unlocked", "ch2_complete", "ch3_complete", "ch4_complete" };
        }

        private void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.ignoreListenerPause = true;
        }

        private void OnEnable() => ComputerUI.PuzzleRequested += OnPuzzleRequested;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            ComputerUI.PuzzleRequested -= OnPuzzleRequested;
        }

        public override IEnumerator Run(bool startedFromSave)
        {
            if (marcus != null) marcus.gameObject.SetActive(false);
            if (purgeAbort != null) purgeAbort.gameObject.SetActive(false);
            if (screenRecovered != null) screenRecovered.SetActive(false);
            if (screenCorrupted != null) screenCorrupted.SetActive(false);
            if (cinematicCamera != null) cinematicCamera.enabled = false;
            if (entranceDoor != null) entranceDoor.CloseAndLock(true);
            MusicManager.SetBase(MusicMood.Investigation);

            // ---- Title, fade in
            UIFocus.Open(this);
            ScreenFader.Instance.SetBlack(true);
            CinematicTextUI.Instance.Show("CHAPTER 5", "DEADLOCK: THE FINAL TRUTH", UITheme.Teal);
            yield return new WaitForSecondsRealtime(2.5f);
            CinematicTextUI.Instance.Hide();
            yield return ScreenFader.Instance.FadeIn(1.5f);
            NotificationUI.Instance.Show("AI RESEARCH LABORATORY", "DEADLOCK core: online");
            UIFocus.Close(this);
            yield return Say(intro);

            // ---- 1. The final evidence (E11 + E12 needed; E13 + E14 optional but change the ending)
            EvidenceManager evidence = EvidenceManager.Instance;
            while (!(evidence.Has(contractorId) && evidence.Has(configId)))
            {
                int done = (evidence.Has(contractorId) ? 1 : 0) + (evidence.Has(configId) ? 1 : 0);
                int extra = (evidence.Has(meetingId) ? 1 : 0) + (evidence.Has(forensicId) ? 1 : 0);
                Objectives.Set($"Recover the original records: contractor messages (server archive), original DEADLOCK configuration (central terminal)  ({done}/2)\n" +
                               $"Optional: Adrian's archive cabinet, investigation archive  ({extra}/2)",
                               "ServerArchive (E11)|" + contractorId, "CentralTerminal (E12)|" + configId,
                               "Evidence_E13_MeetingRecord|" + meetingId, "InvestigationArchive (E14)|" + forensicId);
                yield return ReactToNewEvidence();
                yield return new WaitForSeconds(0.25f);
            }
            while (UIFocus.IsAnyOpen) yield return null;
            yield return ReactToNewEvidence();
            Objectives.Set("");
            yield return new WaitForSeconds(1.5f);

            yield return MarcusArrives();
            yield return Purge();
            yield return Fight();
            yield return FinalCinematic();
            yield return Epilogue();
        }

        // ---------------------------------------------------------------- Evidence reactions

        private IEnumerator ReactToNewEvidence()
        {
            if (UIFocus.IsAnyOpen) yield break; // wait until the computer/inspect screen is closed
            EvidenceManager e = EvidenceManager.Instance;
            if (!contractorSaid && e.Has(contractorId)) { contractorSaid = true; yield return Say(contractorFound); }
            if (!configSaid && e.Has(configId)) { configSaid = true; yield return Say(configFound); }
            if (!meetingSaid && e.Has(meetingId)) { meetingSaid = true; yield return Say(meetingFound); }
            if (!forensicSaid && e.Has(forensicId)) { forensicSaid = true; yield return Say(forensicFound); }
        }

        private void OnPuzzleRequested(string puzzleId, TerminalEntry entry)
        {
            if (puzzleId != PuzzleConfig) return;
            LogPuzzleUI.Instance.Open("DEADLOCK  \u2022  CONFIGURATION COMPARISON (ORIGINAL \u2192 CURRENT)", configQuestion,
                configRows, configAnswer, configWrongHint, () =>
                {
                    StoryFlags.Set(ComputerUI.SolvedFlag(PuzzleConfig));
                    ComputerUI.Instance.ShowEntry(entry); // reveals E12
                }, "Flag change  [E]", "UNAUTHORISED MODIFICATION FOUND");
        }

        // ---------------------------------------------------------------- Marcus

        /// <summary>
        /// Makes sure Marcus can be seen: all renderers on, and skinned meshes keep drawing even when their
        /// bind-pose bounds are off-camera (a common reason an imported character "disappears").
        /// </summary>
        private static void MakeVisible(GameObject character)
        {
            Renderer[] renderers = character.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                Debug.LogError("CYBERTRACE: Enemy_Marcus has no model. Set up Marcus (Characters > 0, then 10), open AILab and run " +
                               "CYBERTRACE > Apply AI Lab Characters, then save.");
            foreach (Renderer r in renderers)
            {
                r.gameObject.SetActive(true);
                r.enabled = true;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                if (skinned != null) skinned.updateWhenOffscreen = true;
            }
        }

        private IEnumerator MarcusArrives()
        {
            UIFocus.Open(this);
            MusicManager.SetBase(MusicMood.Tension);
            entranceDoor.Open(false);
            marcus.gameObject.SetActive(true);
            MakeVisible(marcus.gameObject);
            marcus.SetTarget(playerMovement.transform);
            playerLook.LookAtPoint(entranceDoor.transform.position + Vector3.up * 1.6f);
            // Straight through the doorway first (a diagonal line would clip the door frame), then to his spot.
            Vector3 door = entranceDoor.transform.position;
            Vector3 inside = new Vector3(door.x, marcus.transform.position.y, door.z) + entranceDoor.transform.forward * 1.2f;
            if (Vector3.Dot(marcusStopPoint.position - door, entranceDoor.transform.forward) < 0f)
                inside = new Vector3(door.x, marcus.transform.position.y, door.z) - entranceDoor.transform.forward * 1.2f;
            yield return new WaitForSeconds(0.6f); // let the door slide open
            yield return marcus.WalkTo(inside);
            yield return marcus.WalkTo(marcusStopPoint.position);
            marcus.LookAtTarget();
            playerLook.LookAtPoint(marcus.transform.position + Vector3.up * 1.6f);
            UIFocus.Close(this);

            MusicManager.Push(this, MusicMood.Interrogation);
            yield return Say(confrontation);
            MusicManager.Pop(this);
            entranceDoor.CloseAndLock(false);
        }

        // ---------------------------------------------------------------- Purge

        private IEnumerator Purge()
        {
            // Marcus goes to the purge console and starts it.
            UIFocus.Open(this);
            yield return marcus.WalkTo(purgePoint.position);
            marcus.transform.rotation = purgePoint.rotation;
            marcus.PlayTrigger("Punch"); // slams the console
            yield return new WaitForSeconds(0.6f);
            if (alarm != null) { alarm.SetAlarm(true); alarm.SetSirenVolume(0.12f); }
            NotificationUI.Instance.Show("<color=#DB3845>DATA PURGE STARTED</color>", "Target: /archive/original");
            UIFocus.Close(this);
            yield return Say(purgeStarted);

            // 30 seconds to stop it at the central terminal.
            centralTerminal.enabled = false;
            purgeAbort.gameObject.SetActive(true);
            purgeAbort.SetAction("Stop the purge on", "central terminal", OpenPurgePuzzle);
            purgeEnd = Time.unscaledTime + purgeSeconds;
            while (!purgeSolved && Time.unscaledTime < purgeEnd)
            {
                int left = Mathf.CeilToInt(purgeEnd - Time.unscaledTime);
                Objectives.Set($"<color=#DB3845>STOP THE DATA PURGE at the central terminal:  {left} s</color>", "PurgeAbort");
                if (purgePuzzleOpen)
                {
                    if (LogPuzzleUI.Instance.IsOpen) LogPuzzleUI.Instance.SetTitle($"DEADLOCK  \u2022  RUNNING PROCESSES   \u2022   PURGE IN {left} s");
                    else purgePuzzleOpen = false; // player backed out
                }
                yield return null;
            }
            if (purgePuzzleOpen && LogPuzzleUI.Instance.IsOpen) LogPuzzleUI.Instance.Close();
            purgePuzzleOpen = false;
            purgeAbort.ClearAction();
            purgeAbort.gameObject.SetActive(false);
            centralTerminal.enabled = true;
            Objectives.Set("");

            if (purgeSolved)
            {
                NotificationUI.Instance.Show("PURGE ABORTED", "Archive integrity: 100%");
                yield return Say(purgeStopped);
            }
            else
            {
                StoryFlags.Set(FlagPurgeFailed);
                NotificationUI.Instance.Show("<color=#DB3845>PURGE COMPLETE</color>", "Archive integrity: 23%");
                yield return Say(purgeFailed);
            }
        }

        private void OpenPurgePuzzle()
        {
            if (purgeSolved || LogPuzzleUI.Instance == null) return;
            purgePuzzleOpen = true;
            LogPuzzleUI.Instance.Open("DEADLOCK  \u2022  RUNNING PROCESSES", "Kill the process that is wiping the archive.",
                purgeRows, purgeAnswer, "That's a normal system process. Find the one deleting the archive.",
                () => { purgeSolved = true; purgePuzzleOpen = false; }, "Kill process  [E]", "PURGE ABORTED");
        }

        // ---------------------------------------------------------------- Fight

        private IEnumerator Fight()
        {
            UIFocus.Open(this);
            playerLook.LookAtPoint(marcus.transform.position + Vector3.up * 1.5f);
            cameraManager.SetView(ViewMode.ThirdPerson);
            yield return new WaitForSeconds(0.8f);
            UIFocus.Close(this);

            while (true)
            {
                Objectives.Set("Stop Marcus.");
                CombatHUD.Instance.Show(playerCombat.Health, marcus, marcusName);
                playerMovement.SetCanMove(true);
                playerCombat.BeginCombat(marcus.transform);
                marcus.Engage(playerMovement.transform);

                while (marcus.Health.Normalized > cinematicAtHealth && !marcus.Health.IsDead && !playerCombat.Health.IsDead) yield return null;
                playerCombat.EndCombat();
                if (!playerCombat.Health.IsDead) break;

                // Alex lost: try again.
                marcus.HoldStill();
                playerMovement.SetCanMove(false);
                UIFocus.Open(this);
                yield return new WaitForSeconds(1.2f);
                yield return ScreenFader.Instance.FadeOut(0.8f);
                CombatHUD.Instance.Hide();
                CinematicTextUI.Instance.Show("YOU WERE OVERPOWERED", "Try again: block when he winds up, dodge, then strike", UITheme.Red);
                yield return new WaitForSecondsRealtime(2.2f);
                CinematicTextUI.Instance.Hide();
                MovePlayer(playerFightStart);
                playerCombat.Revive();
                marcus.ResetTo(marcusFightStart.position, marcusFightStart.rotation);
                marcus.LookAtTarget();
                playerLook.LookAtPoint(marcus.transform.position + Vector3.up * 1.5f);
                yield return ScreenFader.Instance.FadeIn(0.8f);
                UIFocus.Close(this);
            }

            marcus.HoldStill();
            CombatHUD.Instance.Hide();
            Objectives.Set("");
        }

        // ---------------------------------------------------------------- Final cinematic (cut-away gunshot)

        private IEnumerator FinalCinematic()
        {
            UIFocus.Open(this); // no controls from here on
            playerMovement.SetCanMove(false);

            // Marcus shoves Alex away and goes for the security locker.
            marcus.PlayTrigger("Punch");
            yield return new WaitForSeconds(0.35f);
            if (playerAnimator != null) playerAnimator.Trigger("Hit");
            yield return Say(struggle);
            Coroutine run = StartCoroutine(marcus.WalkTo(lockerPoint.position));
            yield return new WaitForSeconds(1.6f);

            // A brief pause. Over Alex's shoulder, Marcus turns.
            ShotOverShoulder();
            yield return new WaitForSeconds(0.8f);
            StopCoroutine(run);
            marcus.HoldStill();
            marcus.LookAtTarget();
            yield return new WaitForSeconds(0.6f);
            yield return Say(finalWords);

            // Cut to black. One shot. Silence.
            MusicManager.SetBase(MusicMood.None);
            ScreenFader.Instance.SetBlack(true);
            if (alarm != null) alarm.SetAlarm(false);
            if (gunshot != null) sfx.PlayOneShot(gunshot, 1f);
            yield return new WaitForSecondsRealtime(0.15f);
            marcus.KnockDown();
            yield return new WaitForSecondsRealtime(2.6f);

            // The laboratory, silent. Marcus on the floor.
            ShotOverShoulder();
            yield return ScreenFader.Instance.FadeIn(2f);
            yield return new WaitForSeconds(2.5f);

            // The camera moves slowly toward the DEADLOCK terminal: the files are intact.
            bool failed = StoryFlags.Has(FlagPurgeFailed);
            if (screenRecovered != null) screenRecovered.SetActive(!failed);
            if (screenCorrupted != null) screenCorrupted.SetActive(failed);
            MusicManager.SetBase(MusicMood.Reveal);
            yield return Dolly(terminalShotStart, terminalShotEnd, 7f);
            if (failed)
                CinematicTextUI.Instance.Show("DEADLOCK SYSTEM \u2014 ARCHIVE CORRUPTED", "Purge complete. Most of the evidence is lost.", UITheme.Red);
            else
                CinematicTextUI.Instance.Show("DEADLOCK SYSTEM \u2014 ARCHIVE RECOVERED",
                    "Unauthorized operation exposed. Evidence secured.\nCASE CLOSED", UITheme.Teal);
            yield return new WaitForSecondsRealtime(5f);
            CinematicTextUI.Instance.Hide();
            yield return ScreenFader.Instance.FadeOut(1.5f);
            cinematicCamera.enabled = false;
        }

        private void ShotOverShoulder()
        {
            if (cinematicCamera == null) return;
            Vector3 alex = playerMovement.transform.position;
            Vector3 toMarcus = marcus.transform.position - alex;
            toMarcus.y = 0f;
            if (toMarcus.sqrMagnitude < 0.01f) toMarcus = playerMovement.transform.forward;
            toMarcus.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toMarcus);
            Vector3 position = alex - toMarcus * 1.6f + right * 0.55f + Vector3.up * 1.65f;
            Vector3 lookAt = marcus.transform.position + Vector3.up * 1.2f;
            cameraManager.SetView(ViewMode.ThirdPerson); // Alex's body visible
            cinematicCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            if (!cinematicCamera.enabled) cinematicCamera.enabled = true; // newest active camera wins
        }

        private IEnumerator Dolly(Transform from, Transform to, float seconds)
        {
            if (cinematicCamera == null || from == null || to == null) yield break;
            cinematicCamera.enabled = true;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                cinematicCamera.transform.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k),
                                                                 Quaternion.Slerp(from.rotation, to.rotation, k));
                yield return null;
            }
        }

        // ---------------------------------------------------------------- Epilogue (text) and save

        private IEnumerator Epilogue()
        {
            bool failed = StoryFlags.Has(FlagPurgeFailed);
            bool complete = EvidenceManager.Instance.Has(meetingId) && EvidenceManager.Instance.Has(forensicId);
            string ending = failed ? "deadlock_failure" : complete ? "case_closed" : "incomplete";
            StoryFlags.Set(EndingFlagPrefix + ending);

            yield return Card("NEXUS HEADQUARTERS", "Police and emergency personnel arrive at NEXUS.", UITheme.Teal);
            if (failed)
                yield return Card("DEADLOCK FAILURE", "The evidence is corrupted. The full extent of the operation remains unknown.", UITheme.Red);
            else if (!complete)
                yield return Card("INCOMPLETE INVESTIGATION", "Marcus's involvement is not fully established. The case remains partially unresolved.", UITheme.Red);
            else
                yield return Card("CASE CLOSED", "The recovered evidence exposes the illegal operation.", UITheme.Teal);
            yield return Card("VICTORIA HAYES", "Investigated for her role in authorizing the unauthorized modifications.", UITheme.Text);
            yield return Card("ETHAN COLE", "Provides technical evidence.", UITheme.Text);
            yield return Card("OLIVIA PARK", "Her testimony confirms how the backdoor was discovered.", UITheme.Text);
            yield return Card("THE CONTRACTOR", "His involvement is exposed.", UITheme.Text);
            yield return Card("MARCUS REED", failed ? "His death ends his control of the operation."
                                                   : "His death ends his control of the operation. The evidence is handed over to the authorities.", UITheme.Text);

            StoryFlags.Set(FlagComplete);
            SaveSystem.Save(new SaveData
            {
                chapter = 6, // EpilogueDirector in Headquarters
                evidenceIds = EvidenceManager.Instance.GetCollectedIds(),
                flags = StoryFlags.GetAll(),
            });
            UIFocus.Close(this);
        }

        private static IEnumerator Card(string title, string text, Color color)
        {
            CinematicTextUI.Instance.Show(title, text, color);
            yield return new WaitForSecondsRealtime(4.2f);
            CinematicTextUI.Instance.Hide();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        // ---------------------------------------------------------------- Helpers

        private static IEnumerator Say(DialogueData dialogue)
        {
            if (dialogue != null) yield return DialogueUI.Instance.PlayAndWait(dialogue);
        }

        private void MovePlayer(Transform point)
        {
            CharacterController cc = playerMovement.GetComponent<CharacterController>();
            cc.enabled = false;
            playerMovement.transform.SetPositionAndRotation(point.position, point.rotation);
            cc.enabled = true;
        }
    }
}
