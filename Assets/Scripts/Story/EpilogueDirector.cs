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
    /// The last scene (Headquarters, "chapter 6"), at night: "11:42 PM", a silent close-up of Alex looking back into the
    /// building, he slowly turns and walks out past the police lights, stops and looks back one last time,
    /// one message from an unknown sender, THE END. No new dialogue (story is the user's).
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
            MusicManager.SetBase(MusicMood.None);
            if (policeLights != null) policeLights.SetActive(true);

            // Third person, so Alex's body is drawn.
            cameraManager.SetView(ViewMode.ThirdPerson);
            Transform alex = playerMovement.transform;
            Vector3 exitDir = Vector3.back;     // the doors are behind him (-Z)
            Vector3 buildingDir = Vector3.forward;

            // Late at night: the investigation took the whole day (DayCycle already made it night).
            yield return new WaitForSecondsRealtime(0.8f);
            CinematicTextUI.Instance.Show("11:42 PM", "NEXUS Cyberdefense HQ", UITheme.Text);
            yield return new WaitForSecondsRealtime(3f);
            CinematicTextUI.Instance.Hide();
            MusicManager.SetBase(MusicMood.Calm); // quiet and heavy, not triumphant

            // 1. Close-up: Alex stands in the empty lobby, still facing back into the building where it all happened.
            alex.rotation = Quaternion.LookRotation(buildingDir);
            playerLook.LookAtPoint(alex.position + exitDir * 10f + Vector3.up * 1.6f); // the way he will walk
            CinemachineCamera closeUp = MakeCloseUp(alex);
            yield return ScreenFader.Instance.FadeIn(2.5f);
            yield return new WaitForSecondsRealtime(3.5f);   // a long, silent moment

            // 2. He slowly turns away from it.
            yield return Turn(alex, exitDir, 2.4f);
            yield return new WaitForSecondsRealtime(0.8f);

            // 3. Outside: the camera waits at the entrance, police lights, and he walks out into the night.
            yield return ScreenFader.Instance.FadeOut(0.8f);
            if (closeUp != null) Destroy(closeUp.gameObject);
            Vector3 camStartPos = cinematicCamera.transform.position;
            Quaternion camStartRot = cinematicCamera.transform.rotation;
            cinematicCamera.enabled = true;
            StartCoroutine(PushIn(camStartPos, camStartRot, walkSeconds + 9f));
            yield return ScreenFader.Instance.FadeIn(1.2f);
            playerMovement.SetScriptedMove(new Vector2(0f, 1f));
            yield return new WaitForSeconds(walkSeconds);
            playerMovement.SetScriptedMove(Vector2.zero);
            yield return new WaitForSeconds(0.4f);
            playerMovement.ClearScriptedMove();

            // 4. He stops, and looks back at the building one last time.
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Turn(alex, buildingDir, 2f);
            yield return new WaitForSecondsRealtime(3f);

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

        /// <summary>Slow on-the-spot turn (the body only; the walking direction is set separately).</summary>
        private static IEnumerator Turn(Transform who, Vector3 toDir, float seconds)
        {
            Quaternion from = who.rotation;
            Quaternion to = Quaternion.LookRotation(toDir);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.rotation = to;
        }

        /// <summary>A close camera in front of Alex's face, made at runtime (nothing to set up in the scene).</summary>
        private CinemachineCamera MakeCloseUp(Transform alex)
        {
            Animator animator = alex.GetComponentInChildren<Animator>();
            Transform headBone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 head = headBone != null ? headBone.position + Vector3.up * 0.05f : alex.position + Vector3.up * 1.62f;
            Vector3 pos = head + alex.forward * 1.25f + alex.right * 0.35f - Vector3.up * 0.08f;

            GameObject go = new GameObject("Epilogue_CloseUp");
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(head - pos));
            CinemachineCamera cam = go.AddComponent<CinemachineCamera>();
            LensSettings lens = cinematicCamera.Lens;
            lens.FieldOfView = 30f;
            lens.NearClipPlane = 0.05f;
            cam.Lens = lens;
            cam.Priority = cinematicCamera.Priority.Value + 10; // wins over every other camera while it exists
            return cam;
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
