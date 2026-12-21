using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>The kinds of music the game switches between.</summary>
    public enum MusicMood
    {
        None,          // silence (only the room ambience)
        Calm,          // walking around
        Investigation, // looking at evidence, computers
        Tension,       // puzzles, hacker message, alarm
        Combat,        // the fight
        Interrogation, // questioning suspects
        Reveal         // chapter endings, big discoveries
    }

    /// <summary>A menu or object that wants a mood while it is open/active (e.g. a puzzle wants Tension).</summary>
    public interface IMusicMoodSource
    {
        MusicMood Mood { get; }
    }

    /// <summary>
    /// Situation-based music. Plays one looping track per mood and crossfades between them.
    ///
    /// Two layers decide what plays:
    ///  - the BASE mood, set by the chapter scripts (SetBase), e.g. Calm while exploring;
    ///  - OVERLAYS that win while they last (Push / Pop), e.g. Combat during a fight.
    ///    Any open menu (UIFocus) that implements IMusicMoodSource is an overlay automatically:
    ///    puzzle screens -> Tension, computers -> Investigation.
    /// The newest overlay wins; when it ends, the music goes back to the one below it.
    ///
    /// Lives on GameSystems (one per scene). Uses unscaled time so it keeps playing in the pause menu.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        [Serializable]
        public class MoodTrack
        {
            public MusicMood mood;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.45f;
        }

        [SerializeField] private MoodTrack[] tracks = new MoodTrack[0];
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
        [Tooltip("Music volume (x) while a character is speaking.")]
        [SerializeField, Range(0f, 1f)] private float duckVolume = 0.4f;
        [SerializeField] private float fadeSeconds = 2f;
        [Tooltip("Mood used when the scene starts, until a chapter script sets one.")]
        [SerializeField] private MusicMood startMood = MusicMood.Calm;

        public static MusicManager Instance { get; private set; }

        // Static so chapter scripts can call SetBase before this object's Awake.
        private static MusicMood baseMood = MusicMood.None;
        private static bool baseSet;
        private static readonly HashSet<object> duckers = new HashSet<object>();
        private float[] level;
        private float duck = 1f;
        private static readonly List<KeyValuePair<object, MusicMood>> overlays = new List<KeyValuePair<object, MusicMood>>();

        private AudioSource[] sources;
        private int active;            // index of the source that is fading in / playing
        private MusicMood playing = MusicMood.None;
        private Coroutine fade;

        public static MusicMood Current => Instance != null ? Instance.playing : MusicMood.None;

        // ------------------------------------------------------------------ Public API (static, safe without an instance)

        /// <summary>The chapter's "normal" music (Calm, Investigation, Interrogation...).</summary>
        public static void SetBase(MusicMood mood)
        {
            baseMood = mood;
            baseSet = true;
            Refresh();
        }

        /// <summary>A temporary mood that wins until Pop(owner) (e.g. Combat during a fight).</summary>
        public static void Push(object owner, MusicMood mood)
        {
            if (owner == null) return;
            Pop(owner, false);
            overlays.Add(new KeyValuePair<object, MusicMood>(owner, mood));
            Refresh();
        }

        public static void Pop(object owner) => Pop(owner, true);

        private static void Pop(object owner, bool refresh)
        {
            for (int i = overlays.Count - 1; i >= 0; i--)
                if (ReferenceEquals(overlays[i].Key, owner)) overlays.RemoveAt(i);
            if (refresh) Refresh();
        }

        private static void Refresh()
        {
            if (Instance != null) Instance.CrossfadeTo(Instance.Wanted());
        }

        // ------------------------------------------------------------------ Unity

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            // Coming back from the main menu: forget moods/ducks owned by objects of the old scene.
            overlays.RemoveAll(o => o.Key is UnityEngine.Object u && u == null);
            duckers.RemoveWhere(o => o is UnityEngine.Object u && u == null);

            sources = new AudioSource[2];
            level = new float[2];
            for (int i = 0; i < 2; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;   // 2D: music is not in the world
                s.ignoreListenerPause = true;
                s.volume = 0f;
                s.priority = 0;        // music never gets cut for sound effects
                sources[i] = s;
            }
            if (!baseSet) baseMood = startMood;
        }

        private void OnEnable() => UIFocus.OwnersChanged += OnMenusChanged;
        private void OnDisable() => UIFocus.OwnersChanged -= OnMenusChanged;

        private void Start() => CrossfadeTo(Wanted());

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnMenusChanged() => CrossfadeTo(Wanted());

        // ------------------------------------------------------------------ Choosing and fading

        /// <summary>Newest overlay, else the top open menu that has a mood, else the base mood.</summary>
        private MusicMood Wanted()
        {
            for (int i = overlays.Count - 1; i >= 0; i--)
            {
                if (overlays[i].Key is UnityEngine.Object o && o == null) { overlays.RemoveAt(i); continue; } // destroyed owner
                return overlays[i].Value;
            }
            IReadOnlyList<object> menus = UIFocus.OpenOwners;
            for (int i = menus.Count - 1; i >= 0; i--)
                if (menus[i] is IMusicMoodSource source && source.Mood != MusicMood.None) return source.Mood;
            return baseMood;
        }

        private MoodTrack Find(MusicMood mood)
        {
            foreach (MoodTrack t in tracks) if (t != null && t.mood == mood && t.clip != null) return t;
            return null;
        }

        private void CrossfadeTo(MusicMood mood)
        {
            if (sources == null || mood == playing) return;
            playing = mood;
            MoodTrack track = Find(mood);

            AudioSource from = sources[active];
            AudioSource to = sources[1 - active];
            if (track != null)
            {
                // Same clip already on the other source (quick back-and-forth)? Keep its position.
                if (to.clip != track.clip) { to.clip = track.clip; to.time = 0f; }
                if (!to.isPlaying) to.Play();
                active = 1 - active;
            }
            else to = null; // fade to silence

            if (fade != null) StopCoroutine(fade);
            int fromIndex = System.Array.IndexOf(sources, from);
            int toIndex = to != null ? System.Array.IndexOf(sources, to) : -1;
            fade = StartCoroutine(Fade(fromIndex, toIndex, track != null ? track.volume * masterVolume : 0f));
        }

        // Fades work on level[] (the volume without ducking); LateUpdate applies the duck on top.
        private IEnumerator Fade(int from, int to, float targetVolume)
        {
            float fromStart = from >= 0 ? level[from] : 0f;
            float toStart = to >= 0 ? level[to] : 0f;
            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeSeconds);
                if (from >= 0 && from != to) level[from] = Mathf.Lerp(fromStart, 0f, k);
                if (to >= 0) level[to] = Mathf.Lerp(toStart, targetVolume, k);
                yield return null;
            }
            if (from >= 0 && from != to) { level[from] = 0f; sources[from].Stop(); }
            fade = null;
        }

        // ------------------------------------------------------------------ Ducking (music dips while someone speaks)

        /// <summary>Lowers the music while a voice line plays. DialogueUI calls Duck(this, true/false).</summary>
        public static void Duck(object owner, bool on)
        {
            if (on) duckers.Add(owner); else duckers.Remove(owner);
        }

        private void LateUpdate()
        {
            if (sources == null) return;
            float target = duckers.Count > 0 ? duckVolume : 1f;
            duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * 3f);
            float setting = GameSettings.MusicVolume; // Settings > Music volume (main menu)
            for (int i = 0; i < sources.Length; i++) sources[i].volume = level[i] * duck * setting;
        }

        // Clears leftovers between Play sessions (needed if "Enter Play Mode Options" skip domain reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            baseMood = MusicMood.None;
            baseSet = false;
            overlays.Clear();
            duckers.Clear();
        }
    }
}
