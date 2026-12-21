using UnityEngine;
using UnityEngine.SceneManagement;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Makes a standing story character look alive instead of a statue:
    ///  - turns to face Alex when he walks up (a slow turn, like a person noticing someone),
    ///  - the head and neck follow Alex; otherwise an occasional glance to the side,
    ///  - relaxed arms: elbows a little bent and arms slightly away from the body (no "soldier" arms),
    ///  - plays the Talking clip while this person speaks, and now and then an extra idle
    ///    (weight shift, thinking...) when those Mixamo files are downloaded,
    ///  - each person's idle runs at a slightly different speed and starts at a different moment.
    /// The bones are adjusted in LateUpdate, after the Animator, so it works on top of any idle clip.
    /// Added automatically at runtime to every story character under an NPC_* object (no setup).
    /// </summary>
    public class NpcLife : MonoBehaviour
    {
        [SerializeField] private float noticeDistance = 5f;
        [SerializeField] private float turnDistance = 3.5f;
        [SerializeField] private float turnSpeed = 90f;
        [SerializeField] private float maxYaw = 65f;
        [SerializeField] private float maxPitch = 20f;
        [SerializeField] private float armOut = 7f;      // degrees the upper arm moves away from the body
        [SerializeField] private float elbowBend = 16f;  // degrees the forearm bends forward

        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int TalkingHash = Animator.StringToHash("Talking");

        private Animator animator;
        private bool seated;
        private Transform head, neck, player, turnRoot;
        private Transform lUpper, lLower, lHand, rUpper, rLower, rHand;
        private float weight, glanceUntil, nextGlance, armWeight, breathPhase;
        private Vector3 glanceDirection;
        private bool turning, hasTalking, talking;
        private int variants, currentState;
        private float nextVariant, variantUntil, stopTalkingAt = -1f;
        private string lastSpeaker;
        private bool iAmSpeaker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded += (scene, mode) => AddToStoryCharacters();
            AddToStoryCharacters();
        }

        private static void AddToStoryCharacters()
        {
            foreach (Animator a in FindObjectsByType<Animator>(FindObjectsInactive.Include))
            {
                if (!a.isHuman || a.GetComponent<NpcLife>() != null) continue;
                if (NpcRoot(a.transform) != null) a.gameObject.AddComponent<NpcLife>();
            }
        }

        private static Transform NpcRoot(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("NPC_")) return t;
            return null;
        }

        private void Start()
        {
            animator = GetComponent<Animator>();
            turnRoot = NpcRoot(transform);
            // Someone on a chair must not spin round or have standing-arm tweaks.
            seated = GetComponentInParent<SeatSnap>() != null || GetComponentInParent<SeatedMeeting>() != null;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            lUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            lHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;

            if (animator.runtimeAnimatorController != null)
            {
                animator.speed = Random.Range(0.9f, 1.1f);
                animator.Play(0, 0, Random.value); // everyone at a different point of their idle
                hasTalking = animator.HasState(0, TalkingHash);
                while (variants < 10 && animator.HasState(0, Animator.StringToHash("IdleVar" + (variants + 1)))) variants++;
            }
            currentState = IdleHash;
            breathPhase = Random.value * 10f;
            nextGlance = Time.time + Random.Range(3f, 7f);
            nextVariant = Time.time + Random.Range(6f, 14f);
        }

        // ------------------------------------------------------------------ Animation choice and turning

        private void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            UpdateTalking();
            UpdateVariants();
            if (!seated) UpdateTurn();
        }

        private void UpdateTalking()
        {
            string speaker = DialogueUI.CurrentSpeaker;
            if (speaker != lastSpeaker)
            {
                lastSpeaker = speaker;
                iAmSpeaker = !string.IsNullOrEmpty(speaker) && LipSync.FindSpeaker(speaker) == transform;
            }
            bool speakingNow = iAmSpeaker && DialogueUI.Speaking;
            if (speakingNow) stopTalkingAt = Time.time + 0.6f; // short pause between sentences: keep gesturing
            bool want = hasTalking && Time.time < stopTalkingAt;
            if (want == talking) return;
            talking = want;
            CrossFade(talking ? TalkingHash : IdleHash, talking ? 0.35f : 0.6f);
        }

        private void UpdateVariants()
        {
            if (variants == 0 || talking || DialogueUI.CurrentSpeaker != null) return;
            if (currentState != IdleHash && Time.time > variantUntil)
            {
                CrossFade(IdleHash, 0.8f);
                nextVariant = Time.time + Random.Range(8f, 16f);
            }
            else if (currentState == IdleHash && Time.time > nextVariant)
            {
                CrossFade(Animator.StringToHash("IdleVar" + Random.Range(1, variants + 1)), 0.8f);
                variantUntil = Time.time + Random.Range(5f, 9f);
            }
        }

        private void CrossFade(int hash, float seconds)
        {
            if (!animator.HasState(0, hash)) return;
            animator.CrossFadeInFixedTime(hash, seconds, 0);
            currentState = hash;
        }

        /// <summary>Alex walks up: the person turns (slowly) to face him, like someone noticing a visitor.</summary>
        private void UpdateTurn()
        {
            if (player == null || turnRoot == null) return;
            Vector3 to = player.position - turnRoot.position;
            to.y = 0f;
            if (to.magnitude > turnDistance || to.sqrMagnitude < 0.01f) { turning = false; return; }
            float angle = Vector3.SignedAngle(turnRoot.forward, to, Vector3.up);
            if (!turning && Mathf.Abs(angle) > 40f) turning = true;
            if (!turning) return;
            float step = Mathf.Clamp(angle, -turnSpeed * Time.deltaTime, turnSpeed * Time.deltaTime);
            turnRoot.Rotate(0f, step, 0f, Space.World);
            if (Mathf.Abs(angle - step) < 4f) turning = false;
        }

        // ------------------------------------------------------------------ Bones (after the Animator)

        private void LateUpdate()
        {
            if (!seated) RelaxArms();
            LookAround();
        }

        /// <summary>Arms that hang dead straight look like a mannequin: bend the elbows a little and let the arms breathe.</summary>
        private void RelaxArms()
        {
            armWeight = Mathf.MoveTowards(armWeight, talking ? 0f : 1f, Time.deltaTime * 2f); // talking clip has its own gestures
            if (armWeight <= 0.001f) return;
            float breathe = Mathf.Sin((Time.time + breathPhase) * 1.6f) * 1.5f; // tiny movement in time with breathing
            Relax(lUpper, lLower, lHand, -transform.right, breathe);
            Relax(rUpper, rLower, rHand, transform.right, -breathe);
        }

        private void Relax(Transform upper, Transform lower, Transform hand, Vector3 outward, float breathe)
        {
            if (upper == null || lower == null || hand == null) return;
            Vector3 upperDir = (lower.position - upper.position).normalized;
            // Only arms hanging by the side (a clip with crossed arms or a gesture is left as it is).
            float hang = Mathf.InverseLerp(0.8f, 0.95f, Vector3.Dot(upperDir, Vector3.down)) * armWeight;
            if (hang <= 0.001f) return;
            Vector3 outAxis = Vector3.Cross(upperDir, outward);
            if (outAxis.sqrMagnitude > 1e-4f)
                upper.rotation = Quaternion.AngleAxis((armOut + breathe) * hang, outAxis.normalized) * upper.rotation;
            Vector3 foreDir = (hand.position - lower.position).normalized;
            Vector3 bendAxis = Vector3.Cross(foreDir, transform.forward);
            if (bendAxis.sqrMagnitude > 1e-4f)
                lower.rotation = Quaternion.AngleAxis(elbowBend * hang, bendAxis.normalized) * lower.rotation;
        }

        private void LookAround()
        {
            if (head == null) return;
            Transform body = transform;
            Vector3 headPos = head.position;

            // What to look at: Alex when he's close and in front, else now and then a glance to the side.
            Vector3 target = Vector3.zero;
            bool looking = false;
            if (player != null)
            {
                Vector3 alexHead = player.position + Vector3.up * 1.6f;
                Vector3 to = alexHead - headPos;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.magnitude < noticeDistance && Vector3.Angle(body.forward, flat) < 110f) { target = alexHead; looking = true; }
            }
            if (!looking)
            {
                if (Time.time > nextGlance)
                {
                    glanceDirection = Quaternion.Euler(Random.Range(-8f, 5f), Random.Range(-45f, 45f), 0f) * Vector3.forward;
                    glanceUntil = Time.time + Random.Range(1.5f, 3f);
                    nextGlance = glanceUntil + Random.Range(4f, 9f);
                }
                if (Time.time < glanceUntil) { target = headPos + body.rotation * glanceDirection; looking = true; }
            }
            weight = Mathf.MoveTowards(weight, looking ? 1f : 0f, Time.deltaTime * 1.8f);
            if (weight <= 0.001f) return;
            if (!looking) target = headPos + body.forward; // easing back to straight ahead

            // Direction in the body's own space, limited to what a neck can do.
            Vector3 local = Quaternion.Inverse(body.rotation) * (target - headPos);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -maxPitch, maxPitch);
            float w = Mathf.SmoothStep(0f, 1f, weight);
            Quaternion turn = body.rotation * Quaternion.Euler(pitch * w, yaw * w, 0f) * Quaternion.Inverse(body.rotation);

            // Neck takes 40%, head the rest (the head also follows the neck, so it ends at 100%).
            if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, neck != null ? 0.6f : 1f) * head.rotation;
        }
    }
}
