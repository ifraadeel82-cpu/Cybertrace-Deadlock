using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using Cybertrace.Cameras;
using Cybertrace.Core;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// The last scene (Headquarters, "chapter 6"): police lights outside, Alex walks out of NEXUS,
    /// the camera shows the building, one last message from an unknown sender, THE END.
    /// Loaded after Chapter 5 (AILab) from the save it makes.
    /// </summary>
    public class EpilogueDirector : ChapterDirector
    {
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private CameraManager cameraManager;
        [Tooltip("Outside, looking at the entrance.")]
        [SerializeField] private CinemachineCamera cinematicCamera;
        [Tooltip("Slow push-in: the camera moves from its start to this point.")]
        [SerializeField] private Transform cameraEnd;
        [Tooltip("Police car lights on the plaza (hidden until now).")]
        [SerializeField] private GameObject policeLights;
        [SerializeField] private float walkSeconds = 3.2f;
        [SerializeField] private string senderTitle = "UNKNOWN SENDER";
        [TextArea(1, 3)] [SerializeField] private string senderMessage = "You stopped one operation. You haven't seen the whole system.";
        [SerializeField] private AudioClip phoneSound;

        private void Reset()
        {
            chapterNumber = 6;
            earlierEvidence = new[] { "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08", "E09", "E10", "E11", "E12", "E13", "E14" };
            earlierFlags = new[] { "ch1_complete", "ch2_complete", "ch3_complete", "ch4_complete", "ch5_complete", "ending_case_closed" };
        }

        public override IEnumerator Run(bool startedFromSave)
        {
            // Only after Chapter 5 (if the AI lab isn't built yet, Chapter 4 must not jump to the ending).
            if (!StoryFlags.Has(ChapterFiveDirector.FlagComplete)) yield break;

            UIFocus.Open(this); // no controls: this is a cutscene
            ScreenFader.Instance.SetBlack(true);
            Objectives.Set("");
            MusicManager.SetBase(MusicMood.Reveal);
            if (policeLights != null) policeLights.SetActive(true);

            // Third person (so Alex's body is drawn), then the outside camera takes over.
            cameraManager.SetView(ViewMode.ThirdPerson);
            Vector3 camStartPos = cinematicCamera.transform.position;
            Quaternion camStartRot = cinematicCamera.transform.rotation;
            cinematicCamera.enabled = true;

            // Face the exit and walk out.
            playerLook.LookAtPoint(playerMovement.transform.position + Vector3.back * 10f + Vector3.up * 1.6f);
            yield return new WaitForSecondsRealtime(0.5f);
            StartCoroutine(PushIn(camStartPos, camStartRot, walkSeconds + 6f));
            yield return ScreenFader.Instance.FadeIn(2f);
            playerMovement.SetScriptedMove(new Vector2(0f, 1f));
            yield return new WaitForSeconds(walkSeconds);
            playerMovement.SetScriptedMove(Vector2.zero);
            yield return new WaitForSeconds(0.4f);
            playerMovement.ClearScriptedMove();

            // One final notification on his phone.
            yield return new WaitForSecondsRealtime(1.2f);
            if (phoneSound != null) AudioSource.PlayClipAtPoint(phoneSound, playerMovement.transform.position + Vector3.up, 0.8f);
            NotificationUI.Instance.Show(senderTitle, senderMessage);
            yield return new WaitForSecondsRealtime(5.5f);

            // The screen turns black.
            MusicManager.SetBase(MusicMood.None);
            ScreenFader.Instance.SetBlack(true);
            yield return new WaitForSecondsRealtime(1.5f);
            CinematicTextUI.Instance.Show("CYBERTRACE: DEADLOCK", "Every crime leaves a digital footprint.", UITheme.Teal);
            yield return new WaitForSecondsRealtime(4.5f);
            CinematicTextUI.Instance.Show("THE END", "", UITheme.Text);
            StoryFlags.Set("game_complete");

            while (true) yield return null; // stay on THE END (Esc opens the pause menu)
        }

        private IEnumerator PushIn(Vector3 startPos, Quaternion startRot, float seconds)
        {
            if (cameraEnd == null) yield break;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                cinematicCamera.transform.SetPositionAndRotation(Vector3.Lerp(startPos, cameraEnd.position, k),
                                                                 Quaternion.Slerp(startRot, cameraEnd.rotation, k));
                yield return null;
            }
        }
    }
}
