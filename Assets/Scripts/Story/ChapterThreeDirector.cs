using System.Collections;
using UnityEngine;
using Cybertrace.Cameras;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Chapter 3, The Network Ghost (ServerRoom scene).
    /// Investigate (E07, records, devices) -> recover the deleted file -> lockdown + ambush
    /// -> third-person fight (retry if Alex loses) -> E08 card + recorded message -> emergency exit -> save.
    /// </summary>
    public class ChapterThreeDirector : ChapterDirector
    {
        public const string FlagRecordsRead = "ch3_access_records_read";
        public const string FlagDevicesSeen = "ch3_devices_seen";
        public const string FlagRecoveryStarted = "ch3_recovery_started";
        public const string FlagAttackerDown = "ch3_attacker_down";
        public const string FlagRecordingHeard = "ch3_recording_heard";
        public const string FlagExitReached = "ch3_exit_reached";

        [Header("Player")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private CameraManager cameraManager;

        [Header("Attacker")]
        [SerializeField] private EnemyAI attacker;
        [SerializeField] private string attackerName = "UNKNOWN ATTACKER";
        [Tooltip("Where the attacker walks to before talking.")]
        [SerializeField] private Transform ambushPoint;
        [Tooltip("Where Alex and the attacker stand when the fight restarts.")]
        [SerializeField] private Transform playerFightStart;
        [SerializeField] private Transform attackerFightStart;

        [Header("Scene objects")]
        [SerializeField] private FacilityAlarm alarm;
        [SerializeField] private StoryDoor entranceDoor;
        [SerializeField] private StoryDoor maintenanceDoor;
        [SerializeField] private StoryDoor emergencyExit;
        [Tooltip("E08, hidden until the attacker is down (appears at his feet).")]
        [SerializeField] private EvidenceItem accessCard;
        [Tooltip("The damaged communication device, hidden until the attacker is down.")]
        [SerializeField] private ScriptedInteractable commDevice;
        [SerializeField] private string networkLogsId = "E07";
        [SerializeField] private string accessCardId = "E08";

        [Header("Conversations")]
        [SerializeField] private DialogueData introDialogue;
        [SerializeField] private DialogueData ambushDialogue;
        [SerializeField] private DialogueData recordingDialogue;
        [SerializeField] private DialogueData endingDialogue;

        private void Reset()
        {
            chapterNumber = 3;
            earlierEvidence = new[] { "E01", "E02", "E03", "E04", "E05", "E06" };
            earlierFlags = new[] { "ch1_usb_email_read", "ch1_complete", "ch2_complete" };
        }

        public override IEnumerator Run(bool startedFromSave)
        {
            if (accessCard != null) accessCard.gameObject.SetActive(false);
            if (commDevice != null) commDevice.gameObject.SetActive(false);
            MusicManager.SetBase(MusicMood.Investigation);

            // ---- Title, fade in
            UIFocus.Open(this);
            ScreenFader.Instance.SetBlack(true);
            CinematicTextUI.Instance.Show("CHAPTER 3", "THE NETWORK GHOST", UITheme.Teal);
            yield return new WaitForSecondsRealtime(2.5f);
            CinematicTextUI.Instance.Hide();
            yield return ScreenFader.Instance.FadeIn(1.5f);
            NotificationUI.Instance.Show("RESTRICTED SERVER FACILITY", "Authorised personnel only");
            UIFocus.Close(this);
            yield return DialogueUI.Instance.PlayAndWait(introDialogue);

            // ---- 1. Investigate
            EvidenceManager evidence = EvidenceManager.Instance;
            while (!(evidence.Has(networkLogsId) && StoryFlags.Has(FlagRecordsRead) && StoryFlags.Has(FlagDevicesSeen)))
            {
                int done = (evidence.Has(networkLogsId) ? 1 : 0) + (StoryFlags.Has(FlagRecordsRead) ? 1 : 0) + (StoryFlags.Has(FlagDevicesSeen) ? 1 : 0);
                Objectives.Set($"Investigate the servers: network logs, access records, connected devices  ({done}/3)",
                               "NetworkMonitor (E07)|" + networkLogsId, "AccessTerminal|" + FlagRecordsRead + "," + FlagDevicesSeen);
                yield return new WaitForSeconds(0.25f);
            }
            while (UIFocus.IsAnyOpen) yield return null;

            // ---- 2. Recover the deleted file (the ambush interrupts it)
            Objectives.Set("Recover the deleted file from the main server console.", "MainConsole");
            yield return WaitForFlag(FlagRecoveryStarted);
            yield return new WaitForSecondsRealtime(2.5f); // let the progress text sit for a moment

            yield return Ambush();
            yield return Fight();
            yield return AfterFight();
            yield return Ending();
        }

        // ---------------------------------------------------------------- Ambush

        private IEnumerator Ambush()
        {
            if (ComputerUI.Instance != null && ComputerUI.Instance.IsOpen) ComputerUI.Instance.Close();
            UIFocus.Open(this); // no controls during the cutscene
            Objectives.Set("");

            yield return alarm.Flicker(1.6f);
            alarm.SetAlarm(true);
            entranceDoor.CloseAndLock(false);
            NotificationUI.Instance.Show("<color=#DB3845>LOCKDOWN</color>", "Security doors sealed");
            yield return new WaitForSeconds(1f);

            // Camera: first person -> third person, turned toward the maintenance door.
            playerLook.LookAtPoint(maintenanceDoor.transform.position + Vector3.up * 1.4f);
            cameraManager.SetView(ViewMode.ThirdPerson);
            maintenanceDoor.Open(false);
            attacker.SetTarget(playerMovement.transform);
            yield return attacker.WalkTo(ambushPoint.position);
            attacker.LookAtTarget();
            playerLook.LookAtPoint(attacker.transform.position + Vector3.up * 1.5f);

            alarm.SetSirenVolume(0.15f);
            UIFocus.Close(this);
            yield return DialogueUI.Instance.PlayAndWait(ambushDialogue);
            alarm.SetSirenVolume(0.35f);
        }

        // ---------------------------------------------------------------- Fight

        private IEnumerator Fight()
        {
            while (true)
            {
                Objectives.Set("Survive the ambush.");
                CombatHUD.Instance.Show(playerCombat.Health, attacker, attackerName);
                playerMovement.SetCanMove(true);
                playerCombat.BeginCombat(attacker.transform);
                attacker.Engage(playerMovement.transform);

                while (!attacker.Health.IsDead && !playerCombat.Health.IsDead) yield return null;
                playerCombat.EndCombat();
                if (attacker.Health.IsDead) break;

                // Alex lost: try again from the start of the fight.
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
                attacker.ResetTo(attackerFightStart.position, attackerFightStart.rotation);
                attacker.LookAtTarget();
                playerLook.LookAtPoint(attacker.transform.position + Vector3.up * 1.5f);
                yield return ScreenFader.Instance.FadeIn(0.8f);
                UIFocus.Close(this);
            }

            CombatHUD.Instance.Hide();
            StoryFlags.Set(FlagAttackerDown);
            yield return new WaitForSeconds(1.2f);
            cameraManager.SetView(ViewMode.FirstPerson); // after combat: back to first person to investigate
            playerLook.LookAtPoint(attacker.transform.position);
        }

        // ---------------------------------------------------------------- After the fight

        private IEnumerator AfterFight()
        {
            // The card and the device fall next to the attacker.
            Vector3 feet = attacker.transform.position;
            Vector3 side = attacker.transform.right;
            if (accessCard != null)
            {
                accessCard.transform.position = feet + side * 0.6f + Vector3.up * 0.03f;
                accessCard.gameObject.SetActive(true);
            }
            if (commDevice != null)
            {
                commDevice.transform.position = feet - side * 0.6f + Vector3.up * 0.03f;
                commDevice.gameObject.SetActive(true);
                commDevice.SetAction("Listen to", "damaged device", () => StartCoroutine(PlayRecording()));
            }

            while (!(EvidenceManager.Instance.Has(accessCardId) && StoryFlags.Has(FlagRecordingHeard)))
            {
                Objectives.Set("Search the attacker.", "Evidence_E08_AccessCard|" + accessCardId, "CommDevice|" + FlagRecordingHeard);
                yield return new WaitForSeconds(0.25f);
            }
            while (UIFocus.IsAnyOpen) yield return null;
            yield return DialogueUI.Instance.PlayAndWait(endingDialogue);

            Objectives.Set("Reach the emergency exit.", "ExitZone");
            emergencyExit.Open(false);
            yield return WaitForFlag(FlagExitReached);
        }

        private IEnumerator PlayRecording()
        {
            commDevice.ClearAction();
            yield return DialogueUI.Instance.PlayAndWait(recordingDialogue);
            StoryFlags.Set(FlagRecordingHeard);
        }

        // ---------------------------------------------------------------- Ending

        private IEnumerator Ending()
        {
            Objectives.Set("");
            UIFocus.Open(this);
            MusicManager.SetBase(MusicMood.Reveal);
            yield return ScreenFader.Instance.FadeOut(1.5f);
            alarm.SetAlarm(false);
            CinematicTextUI.Instance.Show("CHAPTER 3 COMPLETE", "THE NETWORK GHOST", UITheme.Teal);

            StoryFlags.Set("ch3_complete");
            SaveSystem.Save(new SaveData
            {
                chapter = 4,
                evidenceIds = EvidenceManager.Instance.GetCollectedIds(),
                flags = StoryFlags.GetAll(),
            });

            yield return new WaitForSecondsRealtime(4f);
            CinematicTextUI.Instance.Hide();
            UIFocus.Close(this);
        }

        // ---------------------------------------------------------------- Helpers

        private void MovePlayer(Transform point)
        {
            CharacterController cc = playerMovement.GetComponent<CharacterController>();
            cc.enabled = false;
            playerMovement.transform.SetPositionAndRotation(point.position, point.rotation);
            cc.enabled = true;
        }

        private static IEnumerator WaitForFlag(string flag)
        {
            while (!StoryFlags.Has(flag)) yield return new WaitForSeconds(0.2f);
        }
    }
}
