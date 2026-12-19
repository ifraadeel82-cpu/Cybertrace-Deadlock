using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using Cybertrace.Cameras;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Runs Chapter 1 from start to finish as one coroutine:
    /// opening message -> arrival cinematic -> receptionist -> investigate -> USB on computer -> ending.
    /// Each step waits for the previous one, so the order is easy to read and change.
    /// </summary>
    public class ChapterOneDirector : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private CameraManager cameraManager;

        [Header("Arrival cinematic")]
        [Tooltip("Cinemachine camera that films Alex walking in. Leave empty to skip the shot.")]
        [SerializeField] private CinemachineCamera arrivalCamera;
        [SerializeField] private float arrivalWalkSeconds = 4f;

        [Header("Story content")]
        [SerializeField] private DialogueData receptionistDialogue;
        [SerializeField] private DialogueTrigger receptionist;
        [SerializeField] private DialogueData endingDialogue;
        [SerializeField] private string[] requiredEvidence = { "E01", "E02", "E03", "E04", "E05" };
        [SerializeField] private string usbFlag = "ch1_usb_email_read";

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip notificationSound;

        [Header("After the chapter")]
        [Tooltip("Scene to load next (must be in Build Profiles). Empty = stay here.")]
        [SerializeField] private string nextSceneName = "";

        [Header("Testing")]
        [Tooltip("Skip the opening + arrival to test investigation faster.")]
        [SerializeField] private bool skipIntro = false;

        private IEnumerator Start()
        {
            yield return null; // let every UI script finish Awake/Start

            if (!skipIntro)
            {
                yield return OpeningMessage();
                yield return Arrival();
            }
            else if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.SetBlack(false);
            }

            yield return ReceptionistScene();
            yield return Investigation();
            yield return Ending();
        }

        // ---------------------------------------------------------------- 1. Opening
        private IEnumerator OpeningMessage()
        {
            UIFocus.Open(this);
            ScreenFader.Instance.SetBlack(true);
            yield return new WaitForSecondsRealtime(1.2f);

            PlaySfx(notificationSound);
            yield return CinematicTextUI.Instance.Decrypt(
                "\"They are inside the system. I know who is responsible.\nIf I disappear, investigate the logs. Trust no one.\"",
                "ENCRYPTED MESSAGE  \u2022  SENDER: A. CROSS", UITheme.Teal, 3.5f);
            yield return new WaitForSecondsRealtime(3f);
            yield return CinematicTextUI.Instance.GlitchOut(0.8f);

            yield return new WaitForSecondsRealtime(0.6f);
            PlaySfx(notificationSound);
            CinematicTextUI.Instance.Show("NEXUS CYBERDEFENSE\nURGENT INVESTIGATION REQUEST",
                                          "Investigator assigned: Alex Morgan", UITheme.Red);
            yield return new WaitForSecondsRealtime(3f);
            CinematicTextUI.Instance.Hide();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        // ---------------------------------------------------------------- 2. Arrival
        private IEnumerator Arrival()
        {
            UIFocus.Open(this);
            bool useShot = arrivalCamera != null;

            if (useShot)
            {
                cameraManager.SetView(ViewMode.ThirdPerson); // shows Alex's body
                arrivalCamera.enabled = true;                // newest active camera wins
                playerMovement.SetScriptedMove(Vector2.up);  // walk forward
            }

            yield return ScreenFader.Instance.FadeIn(1.5f);
            if (NotificationUI.Instance != null)
                NotificationUI.Instance.Show("NEXUS CYBERDEFENSE HQ", "Main reception  \u2022  08:42");

            if (useShot)
            {
                yield return new WaitForSeconds(arrivalWalkSeconds);
                playerMovement.ClearScriptedMove();
                arrivalCamera.enabled = false;
                cameraManager.SetView(ViewMode.FirstPerson); // Brain blends into Alex's eyes
                yield return new WaitForSeconds(1f);
            }

            UIFocus.Close(this);
        }

        // ---------------------------------------------------------------- 3. Receptionist
        private IEnumerator ReceptionistScene()
        {
            if (DialogueUI.Instance != null && receptionistDialogue != null)
            {
                yield return DialogueUI.Instance.PlayAndWait(receptionistDialogue);
                if (receptionist != null) receptionist.MarkTalked();
            }
            Objectives.Set("Go to Adrian Cross's office. Check the security terminal on the way.");
        }

        // ---------------------------------------------------------------- 4. Investigation
        private IEnumerator Investigation()
        {
            EvidenceManager evidence = EvidenceManager.Instance;
            int total = requiredEvidence.Length;

            while (evidence.CountCollected(requiredEvidence) < total)
            {
                int found = evidence.CountCollected(requiredEvidence);
                if (found > 0)
                    Objectives.Set($"Investigate Adrian Cross's office  ({found}/{total} evidence)");
                yield return new WaitForSeconds(0.25f);
            }

            if (!StoryFlags.Has(usbFlag))
            {
                Objectives.Set("Connect the encrypted USB to Adrian's computer.");
                while (!StoryFlags.Has(usbFlag)) yield return new WaitForSeconds(0.25f);
            }

            // Let the player finish reading, then wait until they close the computer.
            while (UIFocus.IsAnyOpen) yield return null;
        }

        // ---------------------------------------------------------------- 5. Ending
        private IEnumerator Ending()
        {
            Objectives.Set("");
            yield return new WaitForSeconds(0.5f);
            if (DialogueUI.Instance != null) yield return DialogueUI.Instance.PlayAndWait(endingDialogue);

            UIFocus.Open(this);
            yield return ScreenFader.Instance.FadeOut(1.5f);
            CinematicTextUI.Instance.Show("CHAPTER 1 COMPLETE", "THE DEAD CEO", UITheme.Teal);

            SaveSystem.Save(new SaveData
            {
                chapter = 2,
                evidenceIds = EvidenceManager.Instance.GetCollectedIds(),
                flags = StoryFlags.GetAll(),
            });

            yield return new WaitForSecondsRealtime(4f);

            if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
                yield break;
            }

            // No next scene yet: return control so the player can keep exploring.
            CinematicTextUI.Instance.Hide();
            yield return ScreenFader.Instance.FadeIn(1f);
            Objectives.Set("Chapter 2 coming soon. Feel free to look around.");
            UIFocus.Close(this);
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            UIFocus.Close(this);
        }
    }
}
