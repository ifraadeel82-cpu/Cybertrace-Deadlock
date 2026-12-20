using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.UI
{
    /// <summary>
    /// Lip-sync for the dialogue: while a line plays, the speaker's mouth opens and closes with the loudness of the voice clip.
    /// Added automatically by DialogueUI (no setup). For each speaker it finds the character in the scene by name
    /// ("Ethan Cole" -> NPC_Ethan, "Marcus Reed" -> NPC_Marcus / Enemy_Marcus, "Alex" -> the Player) and then uses:
    ///   1. a mouth/jaw blend shape if the model has one (e.g. Rocketbox "_facial" models), otherwise
    ///   2. the jaw bone (Humanoid Jaw, or any bone with "jaw" in its name, e.g. Rocketbox "Bip01 MJaw").
    /// The jaw's opening direction is worked out once by testing which rotation moves the chin down.
    /// Without a voice clip the mouth moves while the text types.
    /// </summary>
    public class LipSync : MonoBehaviour
    {
        [SerializeField] private float maxJawAngle = 13f;
        [SerializeField] private float gain = 9f;
        [SerializeField] private float attack = 0.04f;   // seconds to open
        [SerializeField] private float release = 0.07f;  // seconds to close

        private static readonly string[] OpenShapes = { "jawopen", "jaw_open", "mouthopen", "mouth_open", "openmouth", "viseme_aa", "v_aa", "vi_aa", "_aa", "aa_", "mouth_a" };
        private static readonly string[] RoundShapes = { "viseme_o", "v_o", "_oh", "mouthfunnel", "mouth_o", "viseme_u", "mouthpucker" };

        private class Face
        {
            public Transform root;
            public readonly List<KeyValuePair<SkinnedMeshRenderer, int>> open = new List<KeyValuePair<SkinnedMeshRenderer, int>>();
            public readonly List<KeyValuePair<SkinnedMeshRenderer, int>> round = new List<KeyValuePair<SkinnedMeshRenderer, int>>();
            public Transform jaw;
            public Quaternion jawRest;
            public Vector3 jawAxis;
            public float value;
            public bool Usable => open.Count > 0 || jaw != null;
        }

        private readonly Dictionary<string, Face> faces = new Dictionary<string, Face>();
        private readonly List<Face> closing = new List<Face>();
        private readonly HashSet<string> warned = new HashSet<string>();
        private readonly float[] samples = new float[256];
        private Face current;
        private AudioSource voice;
        private System.Func<bool> isTyping;

        public void Init(AudioSource voiceSource, System.Func<bool> typing)
        {
            voice = voiceSource;
            isTyping = typing;
        }

        private void OnEnable() => DialogueUI.LineStarted += OnLineStarted;
        private void OnDisable() => DialogueUI.LineStarted -= OnLineStarted;

        private void OnLineStarted(string speaker)
        {
            if (current != null && !closing.Contains(current)) closing.Add(current);
            current = FaceFor(speaker);
            if (current != null) closing.Remove(current);
        }

        /// <summary>Called by DialogueUI when the conversation ends.</summary>
        public void Stop()
        {
            if (current != null && !closing.Contains(current)) closing.Add(current);
            current = null;
        }

        private void LateUpdate() // after the Animator has posed the body
        {
            if (current != null && current.root == null) current = null;
            if (current != null)
            {
                float target = 0f;
                if (voice != null && voice.isPlaying && voice.clip != null)
                {
                    voice.GetOutputData(samples, 0);
                    float sum = 0f;
                    foreach (float s in samples) sum += s * s;
                    float rms = Mathf.Sqrt(sum / samples.Length);
                    target = Mathf.Clamp01((rms - 0.008f) * gain);
                }
                else if (isTyping != null && isTyping())
                {
                    // No voice clip: a natural-looking chatter while the words appear.
                    target = Mathf.Clamp01(Mathf.PerlinNoise(Time.unscaledTime * 9f, 0.3f) * 1.4f - 0.25f);
                }
                Drive(current, target);
            }
            for (int i = closing.Count - 1; i >= 0; i--)
            {
                Face f = closing[i];
                if (f.root == null) { closing.RemoveAt(i); continue; }
                Drive(f, 0f);
                if (f.value < 0.001f) { Apply(f); closing.RemoveAt(i); }
            }
        }

        private void Drive(Face f, float target)
        {
            float time = target > f.value ? attack : release;
            f.value = Mathf.MoveTowards(f.value, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, time));
            Apply(f);
        }

        private void Apply(Face f)
        {
            float wobble = Mathf.PerlinNoise(Time.unscaledTime * 3f, 7.1f); // some sounds rounder than others
            foreach (KeyValuePair<SkinnedMeshRenderer, int> s in f.open)
                if (s.Key != null) s.Key.SetBlendShapeWeight(s.Value, f.value * 100f * (0.75f + 0.25f * wobble));
            foreach (KeyValuePair<SkinnedMeshRenderer, int> s in f.round)
                if (s.Key != null) s.Key.SetBlendShapeWeight(s.Value, f.value * 45f * (1f - wobble));
            if (f.jaw != null && f.open.Count == 0)
                f.jaw.localRotation = f.jawRest * Quaternion.AngleAxis(f.value * maxJawAngle, f.jawAxis);
        }

        // ------------------------------------------------------------------ Finding the speaker's face

        private Face FaceFor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            Face face;
            if (faces.TryGetValue(speaker, out face) && face.root != null && face.root.gameObject.activeInHierarchy) return face;

            Transform body = FindSpeaker(speaker);
            face = body != null ? BuildFace(body) : null;
            if (face == null || !face.Usable)
            {
                if (warned.Add(speaker))
                    Debug.Log(body == null
                        ? $"CYBERTRACE lip-sync: no character found in this scene for \"{speaker}\"."
                        : $"CYBERTRACE lip-sync: {body.name} has no jaw bone or mouth blend shape, so its mouth can't move.");
                faces.Remove(speaker);
                return null;
            }
            faces[speaker] = face;
            return face;
        }

        private static string Clean(string s) => s.ToLowerInvariant().Replace(" ", "").Replace("_", "");

        private static Transform FindSpeaker(string speaker)
        {
            string full = Clean(speaker);
            string first = speaker.Trim().Split(' ')[0].ToLowerInvariant();
            Camera cam = Camera.main;
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Animator a in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!a.isActiveAndEnabled) continue;
                bool match = false;
                for (Transform t = a.transform; t != null && !match; t = t.parent)
                {
                    if (first == "alex" && t.CompareTag("Player")) match = true;
                    string n = Clean(t.name);
                    if (n.Contains(full) || (first.Length >= 4 && (n.StartsWith("npc" + first) || n.StartsWith("enemy" + first)))) match = true;
                }
                if (!match) continue;
                float d = cam != null ? (a.transform.position - cam.transform.position).sqrMagnitude : 0f;
                if (d < bestDistance) { bestDistance = d; best = a.transform; }
            }
            return best;
        }

        private static Face BuildFace(Transform body)
        {
            var face = new Face { root = body };
            foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = r.sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string n = mesh.GetBlendShapeName(i).ToLowerInvariant();
                    if (Contains(n, OpenShapes)) face.open.Add(new KeyValuePair<SkinnedMeshRenderer, int>(r, i));
                    else if (Contains(n, RoundShapes)) face.round.Add(new KeyValuePair<SkinnedMeshRenderer, int>(r, i));
                }
            }
            if (face.open.Count > 0) return face;
            face.round.Clear();

            Animator animator = body.GetComponent<Animator>();
            Transform jaw = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Jaw) : null;
            if (jaw == null)
                foreach (Transform t in body.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("jaw") && !n.Contains("nub") && !n.Contains("end")) { jaw = t; break; }
                }
            if (jaw == null) return face;
            face.jaw = jaw;
            face.jawRest = jaw.localRotation;
            face.jawAxis = OpeningAxis(jaw, body);
            return face;
        }

        private static bool Contains(string name, string[] keys)
        {
            foreach (string k in keys) if (name.Contains(k)) return true;
            return false;
        }

        /// <summary>The local axis (and sign) whose rotation moves the chin down the most: that is "open".</summary>
        private static Vector3 OpeningAxis(Transform jaw, Transform body)
        {
            Vector3 chin = Vector3.zero;
            int n = 0;
            foreach (Transform t in jaw.GetComponentsInChildren<Transform>(true))
                if (t != jaw) { chin += t.position; n++; }
            chin = n > 0 ? chin / n : jaw.position;
            if ((chin - jaw.position).sqrMagnitude < 0.0004f) chin = jaw.position + body.forward * 0.06f - body.up * 0.02f;

            Vector3 arm = chin - jaw.position;
            Quaternion parent = jaw.parent != null ? jaw.parent.rotation : Quaternion.identity;
            Quaternion now = jaw.rotation;
            Vector3 best = Vector3.right;
            float bestDrop = float.MinValue;
            Vector3[] axes = { Vector3.right, -Vector3.right, Vector3.up, -Vector3.up, Vector3.forward, -Vector3.forward };
            foreach (Vector3 axis in axes)
            {
                Quaternion turned = parent * jaw.localRotation * Quaternion.AngleAxis(10f, axis);
                Vector3 moved = turned * Quaternion.Inverse(now) * arm;
                float drop = arm.y - moved.y; // how far the chin goes down
                if (drop > bestDrop) { bestDrop = drop; best = axis; }
            }
            return best;
        }
    }
}
