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
        [Tooltip("Alex's last words for Adrian, outside, before the camera pulls away (DLG_Epilogue_Farewell).")]
        [SerializeField] private DialogueData farewell;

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
            StartCoroutine(KeepAlexAnimated(alex.GetComponentInChildren<Animator>()));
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

            // 2. He turns away from it (a few slow steps, not a spin on the spot).
            yield return StepTurn(exitDir, 1.4f);
            yield return new WaitForSecondsRealtime(0.6f);

            // 3. Outside: the camera waits at the entrance, police lights, and he walks out into the night.
            yield return ScreenFader.Instance.FadeOut(0.8f);
            EpilogueMood mood = gameObject.AddComponent<EpilogueMood>();
            if (closeUp != null) Destroy(closeUp.gameObject);
            Vector3 camStartPos = cinematicCamera.transform.position;
            Quaternion camStartRot = cinematicCamera.transform.rotation;
            cinematicCamera.enabled = true;
            Coroutine push = StartCoroutine(PushIn(camStartPos, camStartRot, walkSeconds + 3f));
            yield return ScreenFader.Instance.FadeIn(1.2f);
            playerMovement.SetScriptedMove(new Vector2(0f, 1f));
            yield return new WaitForSeconds(walkSeconds);
            playerMovement.SetScriptedMove(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
            playerMovement.ClearScriptedMove();

            // 4. He stops, and turns back to look at the building one last time.
            yield return new WaitForSecondsRealtime(0.8f);
            mood.StartMusic();                            // the sad piano starts as he turns back
            yield return StepTurn(buildingDir, 1.2f);
            yield return new WaitForSecondsRealtime(1.2f);
            StopCoroutine(push);

            // 5. His words for Adrian: slow, with long pauses, a different shot for each line, colour draining away.
            CinemachineCamera shot = MakeShot("Epilogue_Face", FaceShotPosition(alex), Head(alex));
            mood.StartGrade(14f);
            yield return new WaitForSecondsRealtime(2.2f);   // silence first: he can't find the words
            if (farewell != null && farewell.lines != null)
            {
                for (int i = 0; i < farewell.lines.Length; i++)
                {
                    shot = FarewellShot(shot, i, farewell.lines.Length, alex, buildingDir);
                    DialogueData one = ScriptableObject.CreateInstance<DialogueData>();
                    one.lines = new[] { farewell.lines[i] };
                    yield return DialogueUI.Instance.PlayAndWait(one);
                    Destroy(one);
                    yield return new WaitForSecondsRealtime(i == farewell.lines.Length - 1 ? 2.8f : 1.3f);
                }
            }

            // 6. The camera slowly pulls away and up: Alex, small, alone in front of NEXUS at night.
            Vector3 craneStart = alex.position - buildingDir * 1.7f + alex.right * 0.5f + Vector3.up * 1.75f;
            Vector3 craneEnd = alex.position - buildingDir * 15f + Vector3.up * 7.5f;
            Vector3 lookStart = alex.position + buildingDir * 6f + Vector3.up * 2.2f;
            Vector3 lookEnd = alex.position + buildingDir * 4f + Vector3.up * 1.5f;
            if (shot != null) Destroy(shot.gameObject);
            shot = MakeShot("Epilogue_Crane", craneStart, lookStart);
            Coroutine crane = StartCoroutine(Crane(shot, craneStart, craneEnd, lookStart, lookEnd, 11f));

            // One final notification on his phone, while the camera pulls away.
            yield return new WaitForSecondsRealtime(4f);
            if (phoneSound != null) AudioSource.PlayClipAtPoint(phoneSound, playerMovement.transform.position + Vector3.up, 0.8f);
            NotificationUI.Instance.Show(senderTitle, senderMessage);
            yield return new WaitForSecondsRealtime(5.5f);
            mood.FadeOutAll(3f);
            yield return ScreenFader.Instance.FadeOut(2.5f);
            StopCoroutine(crane);

            // The screen turns black.
            MusicManager.SetBase(MusicMood.None);
            ScreenFader.Instance.SetBlack(true);
            yield return new WaitForSecondsRealtime(1.5f);
            CinematicTextUI.Instance.Show("CYBERTRACE: DEADLOCK", "Every crime leaves a digital footprint.", UITheme.Teal);
            yield return new WaitForSecondsRealtime(4.5f);
            CinematicTextUI.Instance.Show("THE END", "", UITheme.Text);
            StoryFlags.Set("game_complete");

            // Back to the main menu after a moment (stay on THE END if the game has no menu scene).
            yield return new WaitForSecondsRealtime(7f);
            if (Application.CanStreamedLevelBeLoaded(GameScenes.MainMenu))
            {
                LoadingScreen.Load(GameScenes.MainMenu, "CASE CLOSED");
                yield break;
            }
            while (true) yield return null; // stay on THE END (Esc opens the pause menu)
        }

        /// <summary>
        /// Turning round the way people do: a few slow steps while the body comes round (walk animation at low speed),
        /// instead of rotating stiffly on the spot.
        /// </summary>
        private IEnumerator StepTurn(Vector3 toDir, float seconds)
        {
            Transform alex = playerMovement.transform;
            playerLook.LookAtPoint(alex.position + toDir * 10f + Vector3.up * 1.6f);
            playerMovement.SetScriptedMove(new Vector2(0f, 0.3f));
            yield return new WaitForSeconds(seconds);
            playerMovement.SetScriptedMove(Vector2.zero);
            yield return new WaitForSeconds(0.35f);
            playerMovement.ClearScriptedMove();
        }

        /// <summary>
        /// The camera for each farewell line: his face; a slow push closer; over his shoulder looking up at the
        /// building where Adrian worked; then very close on his face for the last goodbye.
        /// </summary>
        private CinemachineCamera FarewellShot(CinemachineCamera current, int line, int count, Transform alex, Vector3 buildingDir)
        {
            Vector3 head = Head(alex);
            bool last = line == count - 1;
            if (line == 0) return current;
            if (current != null) Destroy(current.gameObject);
            CinemachineCamera cam;
            if (last)
            {
                Vector3 pos = head + alex.forward * 0.8f - alex.right * 0.12f - Vector3.up * 0.04f;
                cam = MakeShot("Epilogue_Goodbye", pos, head);
                StartCoroutine(Crane(cam, pos, head + alex.forward * 0.62f - alex.right * 0.1f - Vector3.up * 0.05f, head, head, 7f));
            }
            else if (line == count - 2 && count >= 3)
            {
                Vector3 pos = alex.position - buildingDir * 1.0f + alex.right * 0.5f + Vector3.up * 1.25f;
                Vector3 look = alex.position + buildingDir * 8f + Vector3.up * 5.5f;
                cam = MakeShot("Epilogue_Building", pos, look);
                StartCoroutine(Crane(cam, pos, pos + Vector3.up * 0.25f, look, look + Vector3.up * 1.5f, 7f));
            }
            else
            {
                Vector3 from = FaceShotPosition(alex);
                cam = MakeShot("Epilogue_PushIn", from, head);
                StartCoroutine(Crane(cam, from, Vector3.Lerp(from, head, 0.28f), head, head, 8f));
            }
            return cam;
        }

        /// <summary>
        /// Safety net for the whole epilogue: Alex must always be animated (user saw him lose his animation now and then).
        /// Clears leftover fight/seat states, keeps the Animator on, and restarts it if no animation is playing.
        /// </summary>
        private IEnumerator KeepAlexAnimated(Animator a)
        {
            if (a == null) yield break;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (Behaviour b in a.GetComponents<Behaviour>())
                if (b is AimPose || b is PoseFreezer) b.enabled = false; // leftovers from the Chapter 5 ending
            foreach (AnimatorControllerParameter p in a.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && (p.name == "Seated" || p.name == "Block" || p.name == "KnockedOut" || p.name == "Guard"))
                    a.SetBool(p.name, false);
            float noClip = 0f;
            while (true)
            {
                if (a == null) yield break;
                if (!a.enabled) { a.enabled = true; Debug.LogWarning("CYBERTRACE: Alex's Animator was switched off in the epilogue: switched back on."); }
                if (a.speed < 0.5f) a.speed = 1f;
                bool playing = a.runtimeAnimatorController != null && (a.GetCurrentAnimatorClipInfoCount(0) > 0 || a.IsInTransition(0));
                noClip = playing ? 0f : noClip + Time.unscaledDeltaTime;
                if (noClip > 0.25f)
                {
                    Debug.LogWarning("CYBERTRACE: Alex had no animation playing in the epilogue (state " +
                                     a.GetCurrentAnimatorStateInfo(0).fullPathHash + "): restarted his Animator.");
                    a.Rebind();
                    a.Update(0f);
                    noClip = 0f;
                }
                yield return null;
            }
        }

        private static Vector3 Head(Transform alex)
        {
            Animator animator = alex.GetComponentInChildren<Animator>();
            Transform headBone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return headBone != null ? headBone.position + Vector3.up * 0.05f : alex.position + Vector3.up * 1.62f;
        }

        private static Vector3 FaceShotPosition(Transform alex)
        {
            return Head(alex) + alex.forward * 1.35f - alex.right * 0.3f - Vector3.up * 0.1f;
        }

        /// <summary>A runtime CinemachineCamera that wins over the others while it exists.</summary>
        private CinemachineCamera MakeShot(string name, Vector3 position, Vector3 lookAt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            CinemachineCamera cam = go.AddComponent<CinemachineCamera>();
            LensSettings lens = cinematicCamera.Lens;
            lens.FieldOfView = 32f;
            lens.NearClipPlane = 0.05f;
            cam.Lens = lens;
            cam.Priority = cinematicCamera.Priority.Value + 10;
            return cam;
        }

        private static IEnumerator Crane(CinemachineCamera cam, Vector3 fromPos, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float seconds)
        {
            for (float t = 0f; t < seconds && cam != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                Vector3 p = Vector3.Lerp(fromPos, toPos, k);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.Lerp(fromLook, toLook, k) - p));
                yield return null;
            }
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
