using UnityEngine;
using Unity.Cinemachine;
using Cybertrace.Cameras;

namespace Cybertrace.UI
{
    /// <summary>
    /// Film-style conversations in every chapter (shot / reverse shot): when the other person speaks, the camera looks at
    /// them over Alex's shoulder; when Alex speaks, it looks at Alex over their shoulder. The Cinemachine Brain blends
    /// between shots, so the camera moves from one speaker to the other. Added automatically by DialogueUI.
    /// It stays out of the way when a cutscene already has its own camera live, when nobody is near Alex
    /// (phone calls, recorded messages, Alex thinking), and in Chapter 5's scripted scenes.
    /// </summary>
    public class ConversationCamera : MonoBehaviour
    {
        [SerializeField] private float maxDistance = 6f;      // further away = not a face-to-face conversation
        [SerializeField] private float shoulderBack = 1.25f;  // how far behind the shoulder the camera sits
        [SerializeField] private float shoulderSide = 0.45f;
        [SerializeField] private float fieldOfView = 38f;

        private CinemachineCamera shotCamera;
        private Transform alex, other;
        private CameraManager cameraManager;
        private ViewMode viewBefore;
        private bool active;
        private Quaternion otherTurnGoal, alexTurnGoal;
        private Transform alexRoot;
        private PlayerLook alexLook;
        private Vector3 otherHead;
        private Transform otherRoot;

        private void OnEnable() => DialogueUI.LineStarted += OnLineStarted;
        private void OnDisable() => DialogueUI.LineStarted -= OnLineStarted;

        private void OnLineStarted(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return;
            if (!active && OtherCameraIsLive()) return; // a cutscene camera is already filming this

            bool alexSpeaks = speaker.Trim().ToLowerInvariant().StartsWith("alex");
            if (alex == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p == null) return;
                alex = p.transform;
            }
            if (!alexSpeaks)
            {
                Transform found = LipSync.FindSpeaker(speaker);
                if (found != null && Flat(found.position - alex.position).magnitude <= maxDistance) other = found;
                else if (!active) return; // voice from elsewhere: no shot
                else return;              // keep the current shot for this line
            }
            if (other == null) other = NearestPersonInFront();
            if (other == null) return;

            if (!active) Begin();
            if (alexSpeaks) Frame(other, alex);  // over their shoulder, onto Alex
            else Frame(alex, other);             // over Alex's shoulder, onto them
        }

        /// <summary>Called by DialogueUI when the conversation ends: back to the player's own camera.</summary>
        public void End()
        {
            other = null;
            otherRoot = null;
            if (!active) return;
            active = false;
            if (shotCamera != null) shotCamera.enabled = false;
            if (cameraManager != null && cameraManager.CurrentView != viewBefore) cameraManager.SetView(viewBefore);
        }

        private void Begin()
        {
            active = true;
            if (cameraManager == null) cameraManager = alex.GetComponentInParent<CameraManager>();
            if (cameraManager == null) cameraManager = FindAnyObjectByType<CameraManager>();
            if (cameraManager != null)
            {
                viewBefore = cameraManager.CurrentView;
                cameraManager.SetView(ViewMode.ThirdPerson); // Alex's body is drawn in the shots
            }
            if (shotCamera == null)
            {
                var go = new GameObject("ConversationCamera");
                shotCamera = go.AddComponent<CinemachineCamera>();
                LensSettings lens = shotCamera.Lens;
                lens.FieldOfView = fieldOfView;
                lens.NearClipPlane = 0.05f;
                shotCamera.Lens = lens;
                shotCamera.enabled = false;
            }

            // Alex faces the person (he may have walked in looking elsewhere)...
            Vector3 toOther = Flat(other.position - alex.position);
            bool seated = Cybertrace.Gameplay.SeatedMeeting.Active; // seated: nobody spins off their chair
            // Alex turns to the person smoothly (in Update), not with a robotic snap.
            alexRoot = !seated && toOther.sqrMagnitude > 0.01f ? alex : null;
            if (alexRoot != null) alexTurnGoal = Quaternion.LookRotation(toOther);
            PlayerLook look = alex.GetComponentInChildren<PlayerLook>();
            if (look == null) look = FindAnyObjectByType<PlayerLook>();
            if (look != null && alexRoot == null) look.LookAtPoint(Head(other));
            alexLook = look;
            otherHead = Head(other);

            // ...and the person turns to face Alex (smoothly, in Update).
            otherRoot = seated ? null : RootOf(other);
            if (otherRoot != null)
            {
                // A story NPC turns with small steps (NpcLife); anyone else turns smoothly here.
                Cybertrace.Gameplay.NpcLife life = otherRoot.GetComponentInChildren<Cybertrace.Gameplay.NpcLife>();
                if (life != null) { life.FaceTowards(alex.position); otherRoot = null; }
                else
                {
                    Vector3 to = Flat(alex.position - otherRoot.position);
                    otherTurnGoal = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : otherRoot.rotation;
                }
            }
        }

        private void Update()
        {
            if (!active) return;
            if (alexRoot != null)
            {
                alexRoot.rotation = Quaternion.Slerp(alexRoot.rotation, alexTurnGoal, 1f - Mathf.Exp(-6f * Time.deltaTime));
                // The view follows the body (first person: the body follows the view, so both must turn together).
                if (alexLook != null)
                {
                    float d = Mathf.Max(0.5f, Flat(otherHead - alexRoot.position).magnitude);
                    alexLook.LookAtPoint(alexRoot.position + alexRoot.forward * d + Vector3.up * (otherHead.y - alexRoot.position.y));
                }
                if (Quaternion.Angle(alexRoot.rotation, alexTurnGoal) < 0.5f) alexRoot = null;
            }
            if (otherRoot != null) otherRoot.rotation = Quaternion.Slerp(otherRoot.rotation, otherTurnGoal, 1f - Mathf.Exp(-5f * Time.deltaTime));
        }

        /// <summary>Camera behind 'near' (over the shoulder), looking at 'far's face.</summary>
        private void Frame(Transform near, Transform far)
        {
            Vector3 nearHead = Head(near), farHead = Head(far);
            Vector3 dir = Flat(farHead - nearHead);
            if (dir.sqrMagnitude < 0.01f) dir = near.forward;
            dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 position = nearHead - dir * shoulderBack + right * shoulderSide + Vector3.up * 0.08f;
            // Far apart (e.g. across a counter): an over-the-shoulder shot would show the face tiny, so use a closer
            // single shot in front of the speaker instead, slightly off the line between them.
            if (Flat(farHead - nearHead).magnitude > 2.6f)
                position = farHead - dir * 1.9f + right * 0.35f + Vector3.up * 0.03f;

            // Don't put the camera inside a wall: pull it in front of anything between the face and the camera.
            // (The two people's own colliders don't count.)
            Vector3 fromFace = position - farHead;
            Transform nearRoot = RootOf(near) ?? near, farRoot = RootOf(far) ?? far;
            float closest = fromFace.magnitude;
            foreach (RaycastHit hit in Physics.RaycastAll(farHead, fromFace.normalized, fromFace.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform h = hit.collider.transform;
                if (h.IsChildOf(nearRoot) || h.IsChildOf(farRoot) || h.IsChildOf(alex)) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (hit.distance < closest) closest = hit.distance;
            }
            if (closest < fromFace.magnitude) position = farHead + fromFace.normalized * Mathf.Max(0.5f, closest - 0.15f);

            shotCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(farHead - Vector3.up * 0.05f - position));
            if (!shotCamera.enabled) shotCamera.enabled = true; // newest live camera wins; the Brain blends to it
        }

        private static Vector3 Head(Transform t)
        {
            Animator a = t.GetComponentInChildren<Animator>();
            Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position + Vector3.up * 0.05f : t.position + Vector3.up * 1.6f;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>The object that places this person in the scene (e.g. NPC_Ethan), so turning it turns them.</summary>
        private static Transform RootOf(Transform person)
        {
            if (person == null) return null;
            for (Transform t = person; t != null; t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("NPC_")) return t;
                if (n.StartsWith("Enemy_")) return null; // fighters turn themselves
            }
            return person;
        }

        /// <summary>When Alex speaks first: the nearest character in front of him.</summary>
        private Transform NearestPersonInFront()
        {
            Transform best = null;
            float bestDistance = maxDistance;
            foreach (Animator a in FindObjectsByType<Animator>())
            {
                if (!a.isActiveAndEnabled || a.transform.IsChildOf(alex)) continue;
                Vector3 to = Flat(a.transform.position - alex.position);
                float d = to.magnitude;
                if (d > bestDistance || d < 0.3f || Vector3.Dot(alex.forward, to / d) < 0.3f) continue;
                if (!(a.name.StartsWith("NPC_") || HasNpcParent(a.transform))) continue;
                bestDistance = d;
                best = a.transform;
            }
            return best;
        }

        private static bool HasNpcParent(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("NPC_")) return true;
            return false;
        }

        /// <summary>True when a cutscene camera (not first/third person, not ours) is live.</summary>
        private bool OtherCameraIsLive()
        {
            foreach (CinemachineCamera c in FindObjectsByType<CinemachineCamera>())
            {
                if (!c.isActiveAndEnabled || c == shotCamera) continue;
                string n = c.name;
                if (n.StartsWith("FP_") || n.StartsWith("TP_")) continue;
                return true;
            }
            return false;
        }
    }
}
