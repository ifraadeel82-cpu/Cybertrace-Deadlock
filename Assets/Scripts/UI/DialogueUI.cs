using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Bottom-of-screen dialogue box with the speaker's name and a typewriter effect.
    /// E / Space / click: finish the line, then go to the next one.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        [SerializeField] private float charactersPerSecond = 45f;
        [SerializeField, Range(0f, 1f)] private float voiceVolume = 1f;

        private AudioSource voiceSource;
        private LipSync lipSync;
        private ConversationCamera conversationCamera;
        private bool typing;

        private GameObject root;
        private Text speakerText, lineText;
        private PlayerInputHandler input;
        private bool advanceRequested;

        public bool IsPlaying { get; private set; }

        /// <summary>Fires with the speaker's name as each line starts (cutscenes use it to cut between camera shots).</summary>
        public static event Action<string> LineStarted;

        /// <summary>Who is saying the current line (null when no conversation is running). Read by NpcLife.</summary>
        public static string CurrentSpeaker { get; private set; }

        /// <summary>True while the current line is still being said (voice playing or text still typing).</summary>
        public static bool Speaking => Instance != null && Instance.IsPlaying &&
                                       (Instance.typing || (Instance.voiceSource != null && Instance.voiceSource.isPlaying));

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);
            BuildLayout();
            root.SetActive(false);

            // 2D source for voice lines (not in the world, so it's never too quiet or too far).
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;
            voiceSource.priority = 16;

            // Mouths move with the voice (finds each speaker's jaw / mouth blend shape by itself).
            lipSync = gameObject.AddComponent<LipSync>();
            lipSync.Init(voiceSource, () => typing);
            // Shot / reverse shot between Alex and whoever he is talking to.
            conversationCamera = gameObject.AddComponent<ConversationCamera>();
        }

        private void Start()
        {
            input = FindAnyObjectByType<PlayerInputHandler>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UIFocus.Close(this);
            MusicManager.Duck(this, false);
        }

        public void Play(DialogueData dialogue, Action onComplete = null)
        {
            if (dialogue == null || dialogue.lines.Length == 0) { onComplete?.Invoke(); return; }
            StartCoroutine(PlayRoutine(dialogue.lines, onComplete));
        }

        /// <summary>For use inside other coroutines: yield return DialogueUI.Instance.PlayAndWait(data);</summary>
        public IEnumerator PlayAndWait(DialogueData dialogue)
        {
            if (dialogue == null || dialogue.lines.Length == 0) yield break;
            yield return PlayRoutine(dialogue.lines, null);
        }

        private IEnumerator PlayRoutine(DialogueLine[] lines, Action onComplete)
        {
            while (IsPlaying) yield return null; // wait for any conversation already running
            IsPlaying = true;
            UIFocus.Open(this);
            root.SetActive(true);
            yield return null; // ignore the key press that started the dialogue

            foreach (DialogueLine line in lines)
            {
                speakerText.text = line.speaker.ToUpper();
                advanceRequested = false;
                CurrentSpeaker = line.speaker;
                LineStarted?.Invoke(line.speaker);
                PlayVoice(line.voice);

                // Typewriter: show one more character each step. A press shows the whole line.
                float shown = 0f;
                typing = true;
                while (shown < line.text.Length)
                {
                    if (AdvancePressed()) break;
                    shown += charactersPerSecond * Time.unscaledDeltaTime;
                    lineText.text = line.text.Substring(0, Mathf.Min(line.text.Length, Mathf.FloorToInt(shown)));
                    yield return null;
                }
                lineText.text = line.text;
                typing = false;
                yield return null;

                while (!AdvancePressed())
                {
                    if (!voiceSource.isPlaying) MusicManager.Duck(this, false);
                    yield return null;
                }
                yield return null;
            }

            StopVoice();
            typing = false;
            CurrentSpeaker = null;
            if (lipSync != null) lipSync.Stop();
            if (conversationCamera != null) conversationCamera.End();
            root.SetActive(false);
            UIFocus.Close(this);
            IsPlaying = false;
            onComplete?.Invoke();
        }

        // Skipping a line cuts its voice; the next line starts its own clip.
        private void PlayVoice(AudioClip clip)
        {
            voiceSource.Stop();
            if (clip == null) { MusicManager.Duck(this, false); return; }
            voiceSource.clip = clip;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
            MusicManager.Duck(this, true);
        }

        private void StopVoice()
        {
            if (voiceSource != null) voiceSource.Stop();
            MusicManager.Duck(this, false);
        }

        private bool AdvancePressed()
        {
            bool pressed = advanceRequested || (input != null && UIFocus.IsTop(this) && input.UISubmitPressedThisFrame);
            advanceRequested = false;
            return pressed;
        }

        /// <summary>Called by clicking/tapping the dialogue box (mouse and Android touch).</summary>
        public void RequestAdvance() => advanceRequested = true;

        private void BuildLayout()
        {
            Image box = UIFactory.CreatePanel("DialogueBox", transform, UITheme.Navy);
            box.rectTransform.anchorMin = new Vector2(0.15f, 0f);
            box.rectTransform.anchorMax = new Vector2(0.85f, 0f);
            box.rectTransform.pivot = new Vector2(0.5f, 0f);
            box.rectTransform.sizeDelta = new Vector2(0f, 220f);
            box.rectTransform.anchoredPosition = new Vector2(0f, 48f);
            root = box.gameObject;

            Button click = box.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.onClick.AddListener(RequestAdvance);

            Image accent = UIFactory.CreatePanel("Accent", box.transform, UITheme.Teal);
            accent.rectTransform.anchorMin = new Vector2(0f, 1f);
            accent.rectTransform.anchorMax = new Vector2(1f, 1f);
            accent.rectTransform.pivot = new Vector2(0.5f, 1f);
            accent.rectTransform.sizeDelta = new Vector2(0f, 4f);
            accent.raycastTarget = false;

            speakerText = UIFactory.CreateText("Speaker", box.transform, "", 24, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Area(speakerText.rectTransform, new Vector2(0f, 0.75f), new Vector2(1f, 1f));
            speakerText.rectTransform.offsetMin = new Vector2(36f, 0f);
            speakerText.rectTransform.offsetMax = new Vector2(-36f, -20f);

            lineText = UIFactory.CreateText("Line", box.transform, "", 30, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Area(lineText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.76f));
            lineText.rectTransform.offsetMin = new Vector2(36f, 40f);
            lineText.rectTransform.offsetMax = new Vector2(-36f, 0f);

            Text hint = UIFactory.CreateText("Hint", box.transform, "E / Space to continue", 18, TextAnchor.LowerRight, UITheme.TextDim);
            UIFactory.Area(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.2f));
            hint.rectTransform.offsetMin = new Vector2(36f, 12f);
            hint.rectTransform.offsetMax = new Vector2(-36f, 0f);
        }
    }
}
