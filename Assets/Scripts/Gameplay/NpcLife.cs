using UnityEngine;
using UnityEngine.SceneManagement;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Makes a story character look alive instead of a statue.
    /// Standing people:
    ///  - turn to face Alex when he walks up, WITH stepping feet (the walk clip plays slowly while they turn),
    ///    never a stiff spin on the spot,
    ///  - head and neck follow Alex; otherwise an occasional glance to the side,
    ///  - arms hang close to the body (some idle clips hold them out like an "A" pose),
    ///  - the Talking clip while this person speaks, now and then an extra idle (weight shift, thinking...).
    /// Seated people (Victoria, Marcus at their laptops): keep working ("Seated" = typing); when Alex comes to the table
    /// or talks to them they stop typing ("SitIdle", or typing slowed right down if there is no sitting-idle clip).
    /// Added automatically at runtime to every story character under an NPC_* object (no setup).
    /// </summary>
    public class NpcLife : MonoBehaviour
    {
        [SerializeField] private float noticeDistance = 5f;
        [SerializeField] private float turnDistance = 3.2f;
        [SerializeField] private float turnSpeed = 110f;   // degrees per second at full speed (eased in and out)
        [SerializeField] private float maxYaw = 65f;
        [SerializeField] private float maxPitch = 20f;
        [SerializeField] private float maxArmOut = 7f;     // arms further out than this are brought in

        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int TalkingHash = Animator.StringToHash("Talking");
        private static readonly int TurnStepHash = Animator.StringToHash("TurnStep");
        private static readonly int SeatedHash = Animator.StringToHash("Seated");
        private static readonly int SitIdleHash = Animator.StringToHash("SitIdle");

        private Animator animator;
        private bool seated, hasSitIdle, attentive;
        private Transform head, neck, player, turnRoot;
        private Transform lUpper, lLower, rUpper, rLower;
        private float weight, glanceUntil, nextGlance, armWeight = 1f;
        private Vector3 glanceDirection;
        private bool hasTalking, talking, hasTurnStep;
        private int variants, currentState;
        private float nextVariant, variantUntil, stopTalkingAt = -1f, checkAt;
        private string lastSpeaker;
        private bool iAmSpeaker;
        // Turning
        private bool turning;
        private Quaternion turnFrom, turnTo;
        private float turnT, turnDuration;
        private Vector3? faceRequest;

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
                if (a.GetComponent<NpcLife>() != null || NpcRoot(a.transform) == null) continue;
                if (!a.isHuman)
                {
                    Debug.LogError($"CYBERTRACE: {NpcRoot(a.transform).name} has no Humanoid avatar, so no animation can play (it stands in " +
                                   "its model pose). Select its .fbx > Rig > Animation Type: Humanoid > Apply, then Apply Polish (All Scenes).", a);
                    continue;
                }
                a.gameObject.AddComponent<NpcLife>();
            }
        }

        private static Transform NpcRoot(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("NPC_")) return t;
            return null;
        }

        /// <summary>Ask this person to turn (with steps) toward a point, e.g. when a conversation starts.</summary>
        public void FaceTowards(Vector3 point)
        {
            if (!seated) faceRequest = point;
        }

        private void Start()
        {
            animator = GetComponent<Animator>();
            turnRoot = NpcRoot(transform);
            seated = GetComponentInParent<SeatSnap>() != null || GetComponentInParent<SeatedMeeting>() != null ||
                     (animator.runtimeAnimatorController != null && animator.HasState(0, SeatedHash));
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            lUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;

            if (animator.runtimeAnimatorController != null)
            {
                animator.speed = Random.Range(0.92f, 1.08f);
                animator.Play(0, 0, Random.value); // everyone at a different point of their loop
                hasTalking = !seated && animator.HasState(0, TalkingHash);
                hasTurnStep = animator.HasState(0, TurnStepHash);
                hasSitIdle = animator.HasState(0, SitIdleHash);
                if (!seated)
                    while (variants < 10 && animator.HasState(0, Animator.StringToHash("IdleVar" + (variants + 1)))) variants++;
            }
            else Debug.LogError($"CYBERTRACE: {name} has no Animator Controller (it will stand in its model pose). Run Apply Polish (All Scenes).", this);
            currentState = seated ? SeatedHash : IdleHash;
            nextGlance = Time.time + Random.Range(3f, 7f);
            nextVariant = Time.time + Random.Range(6f, 14f);
            checkAt = Time.time + 1f;
        }

        // ------------------------------------------------------------------ Animation choice and turning

        private void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            CheckPlaying();
            if (seated) { UpdateSeated(); return; }
            UpdateTalking();
            UpdateVariants();
            UpdateTurn();
        }

        /// <summary>A second after start: if no clip is playing the person is in the model pose. Say why, try to recover.</summary>
        private void CheckPlaying()
        {
            if (checkAt < 0f || Time.time < checkAt) return;
            checkAt = -1f;
            if (animator.GetCurrentAnimatorClipInfoCount(0) > 0) return;
            Debug.LogError($"CYBERTRACE: {(turnRoot != null ? turnRoot.name : name)} plays no animation clip (controller " +
                           $"{animator.runtimeAnimatorController.name}). Check Idle.fbx / Typing.fbx in Assets/Animations/Mixamo, then Apply Polish.", this);
            animator.Play(seated ? SeatedHash : IdleHash, 0, 0f);
        }

        /// <summary>Seated: work at the laptop; look up and stop typing when Alex comes to the table or talks.</summary>
        private void UpdateSeated()
        {
            bool near = player != null && (player.position - transform.position).sqrMagnitude < 3.2f * 3.2f;
            bool want = near || SeatedMeeting.Active || DialogueUI.CurrentSpeaker != null;
            if (want == attentive) return;
            attentive = want;
            if (hasSitIdle) CrossFade(attentive ? SitIdleHash : SeatedHash, 0.6f);
            else animator.speed = attentive ? 0.25f : Random.Range(0.92f, 1.08f); // hands rest on the keys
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
            bool want = hasTalking && Time.time < stopTalkingAt && !turning;
            if (want == talking) return;
            talking = want;
            CrossFade(talking ? TalkingHash : IdleHash, talking ? 0.35f : 0.6f);
        }

        private void UpdateVariants()
        {
            if (variants == 0 || talking || turning || DialogueUI.CurrentSpeaker != null) return;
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

        /// <summary>
        /// Alex walks up (or a conversation asks for it): the person turns toward him like a real person would, with a few
        /// small steps (walk clip, slowed down) and an eased turn, instead of rotating stiffly on the spot.
        /// </summary>
        private void UpdateTurn()
        {
            if (turnRoot == null) return;
            if (turning)
            {
                turnT += Time.deltaTime / turnDuration;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(turnT));
                turnRoot.rotation = Quaternion.Slerp(turnFrom, turnTo, k);
                if (turnT >= 1f)
                {
                    turning = false;
                    if (hasTurnStep) CrossFade(IdleHash, 0.35f);
                }
                return;
            }

            Vector3? target = faceRequest;
            faceRequest = null;
            if (target == null && player != null)
            {
                Vector3 toPlayer = player.position - turnRoot.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude <= turnDistance) target = player.position;
            }
            if (target == null) return;
            Vector3 to = target.Value - turnRoot.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            float angle = Vector3.Angle(turnRoot.forward, to);
            if (angle < 50f) return; // the head and shoulders cover small angles (LookAround)

            turning = true;
            turnT = 0f;
            turnFrom = turnRoot.rotation;
            turnTo = Quaternion.LookRotation(to);
            turnDuration = Mathf.Max(0.7f, angle / turnSpeed);
            if (hasTurnStep) CrossFade(TurnStepHash, 0.25f); // small steps while turning
        }

        // ------------------------------------------------------------------ Bones (after the Animator)

        private void LateUpdate()
        {
            if (!seated) CloseArms();
            LookAround();
        }

        /// <summary>
        /// Some idle clips hold the arms well away from the body (looks like an "A" pose on these characters).
        /// Hanging arms are brought in to at most a few degrees from the body. Gestures (talking) are left alone.
        /// </summary>
        private void CloseArms()
        {
            armWeight = Mathf.MoveTowards(armWeight, talking || turning ? 0f : 1f, Time.deltaTime * 2f);
            if (armWeight <= 0.001f) return;
            CloseArm(lUpper, lLower, -transform.right);
            CloseArm(rUpper, rLower, transform.right);
        }

        private void CloseArm(Transform upper, Transform lower, Vector3 outward)
        {
            if (upper == null || lower == null) return;
            Vector3 dir = (lower.position - upper.position).normalized;
            float hang = Vector3.Dot(dir, Vector3.down);
            if (hang < 0.6f) return; // arm raised for a gesture: leave it
            // Angle away from the body, measured in the plane of the body's side.
            Vector3 side = Vector3.ProjectOnPlane(dir, transform.forward);
            float outAngle = Vector3.SignedAngle(Vector3.down, side, transform.forward) * Mathf.Sign(Vector3.Dot(outward, transform.right));
            if (outAngle <= maxArmOut) return;
            float fix = (outAngle - maxArmOut) * armWeight * Mathf.InverseLerp(0.6f, 0.8f, hang);
            Vector3 axis = Vector3.Cross(dir, -outward);
            if (axis.sqrMagnitude < 1e-4f) return;
            upper.rotation = Quaternion.AngleAxis(fix, axis.normalized) * upper.rotation;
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
                if (SeatedMeeting.Active) alexHead = player.position + Vector3.up * 1.15f; // Alex is sitting too
                Vector3 to = alexHead - headPos;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.magnitude < noticeDistance && Vector3.Angle(body.forward, flat) < 110f) { target = alexHead; looking = true; }
            }
            if (!looking && !(seated && !attentive)) // people at work look at their screen, not around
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
