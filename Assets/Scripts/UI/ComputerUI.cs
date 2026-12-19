using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Simulated computer desktop: file list on the left, file contents on the right.
    /// Opening some files gives evidence or sets story flags.
    /// </summary>
    public class ComputerUI : MonoBehaviour, IMusicMoodSource
    {
        /// <summary>Music while this screen is open (see MusicManager).</summary>
        public MusicMood Mood => MusicMood.Investigation;

        public static ComputerUI Instance { get; private set; }

        /// <summary>
        /// Raised when the player opens an entry with a puzzleId that isn't solved yet.
        /// The chapter script listens, runs the puzzle, then calls ShowEntry() again.
        /// </summary>
        public static event Action<string, TerminalEntry> PuzzleRequested;

        /// <summary>Story flag that marks a puzzle as solved, e.g. "puzzle_ch2_caesar_solved".</summary>
        public static string SolvedFlag(string puzzleId) => "puzzle_" + puzzleId + "_solved";

        private GameObject root;
        private Text headerText, contentTitle, contentText;
        private RectTransform listArea;
        private ComputerTerminal terminal;
        private PlayerInputHandler input;
        private int openedFrame;
        private GameObject intrusionPanel;
        private Text intrusionText;
        private bool intrusionShowing;
        private readonly HashSet<TerminalEntry> intrusionsShown = new HashSet<TerminalEntry>();

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);
            BuildLayout();
            root.SetActive(false);
        }

        private void Start()
        {
            input = FindAnyObjectByType<PlayerInputHandler>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UIFocus.Close(this);
        }

        private void Update()
        {
            if (!IsOpen || input == null || Time.frameCount == openedFrame) return;
            if (!UIFocus.IsTop(this) || UIFocus.LastChangedFrame == Time.frameCount) return; // a puzzle/dialogue is on top
            if (intrusionShowing)
            {
                if (input.UISubmitPressedThisFrame || input.UIBackPressedThisFrame) HideIntrusion();
                return;
            }
            if (input.UIBackPressedThisFrame) Close();
        }

        public void Open(ComputerTerminal target)
        {
            terminal = target;
            headerText.text = target.TerminalName + (string.IsNullOrEmpty(target.UserName) ? "" : "   \u2022   USER: " + target.UserName);
            RebuildList();
            contentTitle.text = "";
            contentText.text = "Select a file on the left.";
            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
        }

        public void Close()
        {
            HideIntrusion();
            root.SetActive(false);
            terminal = null;
            UIFocus.Close(this);
        }

        private void RebuildList()
        {
            for (int i = listArea.childCount - 1; i >= 0; i--) Destroy(listArea.GetChild(i).gameObject);

            foreach (TerminalEntry entry in terminal.Entries)
            {
                bool locked = IsLocked(entry);
                string label = (locked ? "\u25A0 " : "\u25B8 ") + entry.title;
                Button button = UIFactory.CreateButton("File_" + entry.title, listArea, label, 22,
                                                       UITheme.NavyLight, locked ? UITheme.TextDim : UITheme.Text);
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
                TerminalEntry captured = entry;
                button.onClick.AddListener(() => OpenEntry(captured));
            }
        }

        private static bool IsLocked(TerminalEntry entry)
        {
            if (!string.IsNullOrEmpty(entry.requiresFlag) && !StoryFlags.Has(entry.requiresFlag)) return true;
            if (string.IsNullOrEmpty(entry.requiresEvidenceId)) return false;
            return EvidenceManager.Instance == null || !EvidenceManager.Instance.Has(entry.requiresEvidenceId);
        }

        /// <summary>Re-opens an entry (used after its puzzle is solved).</summary>
        public void ShowEntry(TerminalEntry entry)
        {
            if (IsOpen && entry != null) OpenEntry(entry);
        }

        private void OpenEntry(TerminalEntry entry)
        {
            contentTitle.text = entry.title.ToUpper();

            if (IsLocked(entry))
            {
                contentText.text = "<color=#DB3845>" + entry.lockedText + "</color>";
                return;
            }

            // Puzzle first: the chapter script runs it, then calls ShowEntry() to reveal the content.
            if (!string.IsNullOrEmpty(entry.puzzleId) && !StoryFlags.Has(SolvedFlag(entry.puzzleId)))
            {
                contentText.text = "<color=#9AA8B5>[ ENCRYPTED ]  Decryption required...</color>";
                if (PuzzleRequested != null) PuzzleRequested(entry.puzzleId, entry);
                else contentText.text = "<color=#DB3845>Decryption tool unavailable.</color>";
                return;
            }

            contentText.text = entry.content;
            if (entry.grantsEvidence != null && EvidenceManager.Instance != null)
                EvidenceManager.Instance.Collect(entry.grantsEvidence);
            StoryFlags.Set(entry.setsFlag);
            RebuildList(); // locked/unlocked state may have changed

            if (!string.IsNullOrEmpty(entry.intrusionText) && !intrusionsShown.Contains(entry))
                StartCoroutine(Intrusion(entry));
        }

        // ------------------------------------------------------------------ Hacker takeover

        private IEnumerator Intrusion(TerminalEntry entry)
        {
            string message = entry.intrusionText;
            yield return new WaitForSecondsRealtime(1.5f);
            if (!IsOpen) yield break;
            // Counts as "seen" once it appears (if the player leaves before that, it shows next time).
            intrusionsShown.Add(entry);
            StoryFlags.Set(entry.intrusionSetsFlag);
            intrusionShowing = true;
            intrusionPanel.SetActive(true);
            // Flicker in, then type the message out.
            for (int i = 0; i < 6; i++)
            {
                intrusionPanel.SetActive(i % 2 == 0);
                yield return new WaitForSecondsRealtime(0.06f);
            }
            intrusionPanel.SetActive(true);
            for (int i = 0; i <= message.Length; i++)
            {
                intrusionText.text = message.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.03f);
            }
            intrusionText.text = message + "\n\n<size=20><color=#9AA8B5>[E] dismiss</color></size>";
        }

        private void HideIntrusion()
        {
            StopAllCoroutines();
            intrusionShowing = false;
            if (intrusionPanel != null) intrusionPanel.SetActive(false);
        }

        private void BuildLayout()
        {
            Image bg = UIFactory.CreatePanel("Desktop", transform, new Color(0.02f, 0.04f, 0.08f, 0.98f));
            UIFactory.Stretch(bg.rectTransform);
            root = bg.gameObject;

            Image bar = UIFactory.CreatePanel("TopBar", bg.transform, UITheme.Charcoal);
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.sizeDelta = new Vector2(0f, 70f);

            headerText = UIFactory.CreateText("Header", bar.transform, "", 24, TextAnchor.MiddleLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Stretch(headerText.rectTransform, 32f, 0f);

            Button logOff = UIFactory.CreateButton("LogOff", bar.transform, "Log off  [Tab]", 22, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)logOff.transform, new Vector2(1f, 0.5f), new Vector2(220f, 48f), new Vector2(-16f, 0f));
            logOff.onClick.AddListener(Close);

            listArea = UIFactory.CreateRect("Files", bg.transform);
            listArea.anchorMin = new Vector2(0f, 0f);
            listArea.anchorMax = new Vector2(0.3f, 1f);
            listArea.offsetMin = new Vector2(32f, 32f);
            listArea.offsetMax = new Vector2(-12f, -102f);
            VerticalLayoutGroup layout = listArea.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Image window = UIFactory.CreatePanel("Window", bg.transform, UITheme.Navy);
            window.rectTransform.anchorMin = new Vector2(0.3f, 0f);
            window.rectTransform.anchorMax = new Vector2(1f, 1f);
            window.rectTransform.offsetMin = new Vector2(12f, 32f);
            window.rectTransform.offsetMax = new Vector2(-32f, -102f);

            contentTitle = UIFactory.CreateText("Title", window.transform, "", 26, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Area(contentTitle.rectTransform, new Vector2(0f, 0.9f), new Vector2(1f, 1f));
            contentTitle.rectTransform.offsetMin = new Vector2(28f, 0f);
            contentTitle.rectTransform.offsetMax = new Vector2(-28f, -20f);

            contentText = UIFactory.CreateText("Content", window.transform, "", 24, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Area(contentText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.9f));
            contentText.rectTransform.offsetMin = new Vector2(28f, 20f);
            contentText.rectTransform.offsetMax = new Vector2(-28f, 0f);

            // Red hacker takeover panel (hidden until an entry with intrusionText is opened)
            Image takeover = UIFactory.CreatePanel("Intrusion", bg.transform, new Color(0.25f, 0.02f, 0.04f, 0.94f));
            UIFactory.Stretch(takeover.rectTransform);
            takeover.gameObject.AddComponent<Button>().onClick.AddListener(HideIntrusion);
            intrusionText = UIFactory.CreateText("Message", takeover.transform, "", 44, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.38f), FontStyle.Bold);
            UIFactory.Stretch(intrusionText.rectTransform, 160f, 120f);
            intrusionPanel = takeover.gameObject;
            intrusionPanel.SetActive(false);
        }
    }
}
