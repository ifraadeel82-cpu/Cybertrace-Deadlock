using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// A seated interview (Chapter 4: Victoria in the conference room, Marcus in the boardroom). The suspect is already
    /// sitting at the table; when Alex questions them the screen fades, Alex sits down in the chair opposite, and the
    /// conversation plays. "interrogation" also dims the room and lights the table from above (Marcus).
    /// Afterwards Alex stands up beside his chair. Put on the NPC's object (NPC_*); set up by Apply HQ Dressing.
    /// </summary>
    public class SeatedMeeting : MonoBehaviour
    {
        [Tooltip("Alex's chair: position = seat cushion centre, rotation = the way he faces when seated.")]
        public Transform alexSeat;
        [Tooltip("Interrogation look: dim room (mood volume) and a lamp over the table.")]
        public bool interrogation;
        public Light lamp;
        public Volume mood;
        [SerializeField] private float lampIntensity = 6f;

        /// <summary>True while a seated meeting runs (the conversation camera then doesn't turn anyone).</summary>
        public static bool Active { get; private set; }

        private static readonly int SeatedHash = Animator.StringToHash("Seated");

        /// <summary>Runs a conversation (any coroutine) with Alex seated opposite. Yield on it.</summary>
        public IEnumerator Run(IEnumerator conversation)
        {
            GameObject playerGO = GameObject.FindWithTag("Player");
            if (alexSeat == null || playerGO == null) { yield return conversation; yield break; }

            Active = true;
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0.6f);

            // ---- Sit Alex down (movement off: his capsule would push him out of the chair)
            Transform player = playerGO.transform;
            CharacterController cc = player.GetComponent<CharacterController>();
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            PlayerAnimator pa = player.GetComponent<PlayerAnimator>();
            Animator alex = pa != null ? pa.Animator : player.GetComponentInChildren<Animator>();
            Vector3 standPos = player.position;
            Quaternion standRot = player.rotation;
            Vector3 modelLocal = alex != null ? alex.transform.localPosition : Vector3.zero;
            if (movement != null) movement.enabled = false;
            if (cc != null) cc.enabled = false;
            player.SetPositionAndRotation(new Vector3(alexSeat.position.x, standPos.y, alexSeat.position.z), alexSeat.rotation);
            bool canSit = alex != null && HasBool(alex, SeatedHash);
            if (canSit)
            {
                alex.SetBool(SeatedHash, true);
                alex.Update(0f);
                yield return null;
                yield return null;
                // Hips onto the cushion, whatever the clip and Alex's size
                Transform hips = alex.GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null)
                {
                    Vector3 delta = alexSeat.position + Vector3.up * 0.09f - hips.position;
                    if (delta.magnitude < 1f) alex.transform.position += delta;
                }
            }
            else Debug.LogWarning("CYBERTRACE: Alex has no \"Seated\" animation (needs Sitting Idle.fbx, then Apply HQ Dressing). He stands at the chair.");

            // ---- Interrogation light: room dims, lamp over the table
            if (interrogation) StartCoroutine(Mood(true, 1.2f));

            // ---- The conversation (the dialogue camera cuts between the two faces)
            bool done = false;
            StartCoroutine(RunAndFlag(conversation, () => done = true));
            yield return new WaitForSecondsRealtime(0.25f);
            if (fader != null) yield return fader.FadeIn(0.6f);
            while (!done) yield return null;

            // ---- Stand up beside the chair
            if (fader != null) yield return fader.FadeOut(0.5f);
            if (interrogation) yield return Mood(false, 0.01f);
            if (canSit) alex.SetBool(SeatedHash, false);
            if (alex != null) alex.transform.localPosition = modelLocal;
            Vector3 beside = alexSeat.position - alexSeat.forward * 0.75f;
            player.SetPositionAndRotation(new Vector3(beside.x, standPos.y, beside.z), standRot);
            if (cc != null) cc.enabled = true;
            if (movement != null) movement.enabled = true;
            yield return new WaitForSecondsRealtime(0.2f);
            if (fader != null) yield return fader.FadeIn(0.5f);
            Active = false;
        }

        private static IEnumerator RunAndFlag(IEnumerator routine, System.Action finished)
        {
            yield return routine;
            finished();
        }

        private IEnumerator Mood(bool on, float seconds)
        {
            if (lamp != null) lamp.enabled = true;
            float from = mood != null ? mood.weight : 0f, to = on ? 1f : 0f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (mood != null) mood.weight = Mathf.Lerp(from, to, k);
                if (lamp != null) lamp.intensity = Mathf.Lerp(on ? 0f : lampIntensity, on ? lampIntensity : 0f, k);
                yield return null;
            }
            if (mood != null) mood.weight = to;
            if (lamp != null) { lamp.intensity = on ? lampIntensity : 0f; lamp.enabled = on; }
        }

        private static bool HasBool(Animator a, int hash)
        {
            if (a.runtimeAnimatorController == null) return false;
            foreach (AnimatorControllerParameter p in a.parameters)
                if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Bool) return true;
            return false;
        }

        private void OnDisable() { if (Active) Active = false; }
    }
}
