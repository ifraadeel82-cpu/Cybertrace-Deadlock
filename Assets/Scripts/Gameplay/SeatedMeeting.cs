using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Cybertrace.Cameras;
using Cybertrace.Core;
using Cybertrace.Player;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// A seated interview (Chapter 4: Victoria in the conference room, Marcus in the boardroom). The suspect is already
    /// sitting at the table working on a laptop. When Alex questions them, Alex WALKS round the table to the chair
    /// opposite, sits down, and the whole conversation is played with both of them seated. "interrogation" also dims the
    /// room and lights the table from above (Marcus). Afterwards Alex stands up behind his chair.
    /// Put on the NPC's object (NPC_*); set up by Apply Polish.
    /// </summary>
    public class SeatedMeeting : MonoBehaviour
    {
        [Tooltip("Alex's chair: position = seat cushion centre, rotation = the way he faces when seated.")]
        public Transform alexSeat;
        [Tooltip("The meeting table (Alex walks round it, never through it).")]
        public Vector3 tableCenter;
        public Vector3 tableSize;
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
            UIFocus.Open(this); // no player control while Alex walks over and sits down
            Transform player = playerGO.transform;
            CharacterController cc = player.GetComponent<CharacterController>();
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            PlayerLook look = player.GetComponentInChildren<PlayerLook>();
            if (look == null) look = FindAnyObjectByType<PlayerLook>();
            PlayerAnimator pa = player.GetComponent<PlayerAnimator>();
            Animator alex = pa != null ? pa.Animator : player.GetComponentInChildren<Animator>();
            Vector3 modelLocal = alex != null ? alex.transform.localPosition : Vector3.zero;
            Transform eyes = look != null ? look.CameraTarget : null;
            Vector3 eyesLocal = eyes != null ? eyes.localPosition : Vector3.zero;

            // ---- 1. Walk round the table to the chair (behind it), like a person would
            Vector3 behind = alexSeat.position - alexSeat.forward * 0.6f;
            behind.y = player.position.y;
            foreach (Vector3 point in PathTo(player.position, behind))
                yield return WalkTo(player, movement, look, point);
            if (movement != null) { movement.SetScriptedMove(Vector2.zero); movement.ClearScriptedMove(); }

            // ---- 2. Face the table and sit down (capsule off: it would push him out of the chair)
            if (movement != null) movement.enabled = false;
            if (cc != null) cc.enabled = false;
            yield return TurnBody(player, look, alexSeat.forward, 0.45f);
            bool canSit = alex != null && HasBool(alex, SeatedHash);
            if (canSit) alex.SetBool(SeatedHash, true);
            else Debug.LogWarning("CYBERTRACE: Alex has no \"Seated\" animation (needs a Mixamo sitting clip, then Apply Polish). He stands at the chair.");
            Vector3 from = player.position;
            Vector3 to = new Vector3(alexSeat.position.x, from.y, alexSeat.position.z);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                player.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.8f));
                yield return null;
            }
            player.position = to;
            if (canSit) yield return SettleHips(alex, eyes, eyesLocal);

            // ---- 3. Interrogation light: room dims, lamp over the table
            if (interrogation) StartCoroutine(Mood(true, 1.2f));

            // ---- 4. The conversation, both seated (the dialogue camera cuts between the two faces)
            yield return conversation;

            // ---- 5. Stand up behind the chair
            if (interrogation) yield return Mood(false, 0.8f);
            if (canSit) alex.SetBool(SeatedHash, false);
            Vector3 seatedModel = alex != null ? alex.transform.localPosition : Vector3.zero;
            Vector3 seatedEyes = eyes != null ? eyes.localPosition : Vector3.zero;
            from = player.position;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                player.position = Vector3.Lerp(from, behind, k);
                if (alex != null) alex.transform.localPosition = Vector3.Lerp(seatedModel, modelLocal, k);
                if (eyes != null) eyes.localPosition = Vector3.Lerp(seatedEyes, eyesLocal, k);
                yield return null;
            }
            player.position = behind;
            if (alex != null) alex.transform.localPosition = modelLocal;
            if (eyes != null) eyes.localPosition = eyesLocal;
            if (cc != null) cc.enabled = true;
            if (movement != null) movement.enabled = true;
            UIFocus.Close(this);
            Active = false;
        }

        /// <summary>Corner points round the table when it stands between Alex and his chair.</summary>
        private List<Vector3> PathTo(Vector3 start, Vector3 goal)
        {
            var points = new List<Vector3>();
            if (tableSize.sqrMagnitude < 0.01f || !Crosses(start, goal)) { points.Add(goal); return points; }
            // Long side of the table: go round its nearer end.
            bool longX = tableSize.x >= tableSize.z;
            Vector3 along = longX ? Vector3.right : Vector3.forward;
            Vector3 across = longX ? Vector3.forward : Vector3.right;
            float halfAlong = (longX ? tableSize.x : tableSize.z) * 0.5f + 0.75f;  // past the end chairs
            float halfAcross = (longX ? tableSize.z : tableSize.x) * 0.5f + 0.95f; // behind the side chairs
            float end = Mathf.Sign(Vector3.Dot(start - tableCenter, along) + Vector3.Dot(goal - tableCenter, along) + 0.001f);
            float startSide = Mathf.Sign(Vector3.Dot(start - tableCenter, across));
            float goalSide = -startSide;
            Vector3 c = new Vector3(tableCenter.x, start.y, tableCenter.z);
            points.Add(c + across * (halfAcross * startSide) + along * (halfAlong * end));
            points.Add(c + across * (halfAcross * goalSide) + along * (halfAlong * end));
            points.Add(goal);
            return points;
        }

        private bool Crosses(Vector3 a, Vector3 b)
        {
            Bounds t = new Bounds(new Vector3(tableCenter.x, 0f, tableCenter.z), new Vector3(tableSize.x + 0.5f, 1f, tableSize.z + 0.5f));
            for (int i = 0; i <= 20; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 20f);
                if (t.Contains(new Vector3(p.x, 0f, p.z))) return true;
            }
            return false;
        }

        /// <summary>Scripted walk to a point (walk animation plays; turns like normal walking). Never waits forever.</summary>
        private static IEnumerator WalkTo(Transform player, PlayerMovement movement, PlayerLook look, Vector3 point)
        {
            if (movement == null) { player.position = point; yield break; }
            Vector3 lastPos = player.position;
            float stuckTimer = 0f;
            for (float time = 0f; time < 8f; time += Time.deltaTime)
            {
                Vector3 to = point - player.position;
                to.y = 0f;
                if (to.magnitude < 0.18f) break;
                if (look != null) look.LookAtPoint(new Vector3(point.x, player.position.y + 1.5f, point.z));
                movement.SetScriptedMove(new Vector2(0f, to.magnitude < 0.6f ? 0.55f : 1f)); // slows down on arrival
                stuckTimer += Time.deltaTime;
                if (stuckTimer > 0.6f)
                {
                    if ((player.position - lastPos).magnitude < 0.08f) break; // blocked by furniture: carry on from here
                    lastPos = player.position;
                    stuckTimer = 0f;
                }
                yield return null;
            }
            movement.SetScriptedMove(Vector2.zero);
        }

        private static IEnumerator TurnBody(Transform player, PlayerLook look, Vector3 direction, float seconds)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) yield break;
            Quaternion from = player.rotation, to = Quaternion.LookRotation(direction);
            if (look != null) look.LookAtPoint(player.position + direction * 5f + Vector3.up * 1.2f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                player.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            player.rotation = to;
        }

        /// <summary>Hips onto the cushion (whatever the clip and Alex's size), eyes lowered with him.</summary>
        private IEnumerator SettleHips(Animator alex, Transform eyes, Vector3 eyesLocal)
        {
            yield return null;
            yield return null;
            Transform hips = alex.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null) yield break;
            Vector3 delta = alexSeat.position + Vector3.up * 0.09f - hips.position;
            if (delta.magnitude > 1f) yield break;
            Vector3 start = alex.transform.position;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                float k = t / 0.25f;
                alex.transform.position = start + delta * k;
                if (eyes != null) eyes.localPosition = eyesLocal + Vector3.down * 0.45f * k;
                yield return null;
            }
            alex.transform.position = start + delta;
            if (eyes != null) eyes.localPosition = eyesLocal + Vector3.down * 0.45f;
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

        private void OnDisable() { if (Active) { Active = false; UIFocus.Close(this); } }
    }
}
