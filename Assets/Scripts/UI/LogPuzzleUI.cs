using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;

namespace Cybertrace.UI
{
    /// <summary>
    /// Log analysis puzzle: a table of log lines. The player selects the suspicious one and
    /// presses Flag. Wrong answers show a hint; the right one calls the solved callback.
    /// Reused later for network logs (Chapter 3) and configuration comparison (Chapter 5).
    /// </summary>
    public class LogPuzzleUI : MonoBehaviour, IMusicMoodSource
    {
        /// <summary>Music while this screen is open (see MusicManager).</summary>
        public MusicMood Mood => MusicMood.Tension;

        public static LogPuzzleUI Instance { get; private set; }

        private GameObject root;
        private Text titleText, questionText, feedbackText, submitLabel;
        private string successText = "SUSPICIOUS ACTIVITY FLAGGED";
        private RectTransform rowArea;
        private readonly List<Image> rowImages = new List<Image>();
        private PlayerInputHandler input;
        private int correctIndex, selectedIndex = -1;
        private string wrongFeedback;
        private Action onSolved;
        private int openedFrame;
        private bool solving;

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

        public void Open(string title, string question, string[] rows, int correctRow, string wrongHint, Action solvedCallback)
            => Open(title, question, rows, correctRow, wrongHint, solvedCallback, "Flag line  [E]", "SUSPICIOUS ACTIVITY FLAGGED");

        /// <summary>Same puzzle with other wording (Chapter 5: "Kill process", "PURGE ABORTED").</summary>
        public void Open(string title, string question, string[] rows, int correctRow, string wrongHint, Action solvedCallback,
                         string buttonText, string solvedText)
        {
            submitLabel.text = buttonText;
            successText = solvedText;
            titleText.text = title;
            questionText.text = question;
            correctIndex = correctRow;
            wrongFeedback = wrongHint;
            onSolved = solvedCallback;
            selectedIndex = -1;
            solving = false;
            feedbackText.text = "";

            for (int i = rowArea.childCount - 1; i >= 0; i--) Destroy(rowArea.GetChild(i).gameObject);
            rowImages.Clear();
            for (int i = 0; i < rows.Length; i++)
            {
                Button row = UIFactory.CreateButton("Row_" + i, rowArea, rows[i], 22, UITheme.NavyLight, UITheme.Text);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
                int index = i;
                row.onClick.AddListener(() => Select(index));
                rowImages.Add(row.GetComponent<Image>());
            }

            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
        }

        private void Update()
        {
            if (!IsOpen || solving || input == null || Time.frameCount == openedFrame || !UIFocus.IsTop(this)) return;
            if (input.UISubmitPressedThisFrame) Submit();
            else if (input.UIBackPressedThisFrame) Close();
        }

        private void Select(int index)
        {
            selectedIndex = index;
            for (int i = 0; i < rowImages.Count; i++)
                rowImages[i].color = i == index ? UITheme.TealDim : UITheme.NavyLight;
            feedbackText.text = "";
        }

        public void Submit()
        {
            if (solving) return;
            if (selectedIndex < 0)
            {
                feedbackText.color = UITheme.TextDim;
                feedbackText.text = "Click a log line first.";
                return;
            }
            if (selectedIndex == correctIndex) StartCoroutine(Solved());
            else
            {
                rowImages[selectedIndex].color = new Color(0.45f, 0.1f, 0.13f, 1f);
                feedbackText.color = UITheme.Red;
                feedbackText.text = wrongFeedback;
            }
        }

        private IEnumerator Solved()
        {
            solving = true;
            feedbackText.color = UITheme.Teal;
            feedbackText.text = successText;
            yield return new WaitForSecondsRealtime(1.4f);
            Action callback = onSolved;
            Close();
            callback?.Invoke();
        }

        /// <summary>Changes the title while open (e.g. a countdown).</summary>
        public void SetTitle(string title) => titleText.text = title;

        public void Close()
        {
            root.SetActive(false);
            onSolved = null;
            UIFocus.Close(this);
        }

        private void BuildLayout()
        {
            Image dim = UIFactory.CreatePanel("Dim", transform, new Color(0f, 0f, 0f, 0.65f));
            UIFactory.Stretch(dim.rectTransform);
            root = dim.gameObject;

            Image card = UIFactory.CreatePanel("Card", dim.transform, UITheme.Navy);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1500f, 860f), Vector2.zero);

            titleText = UIFactory.CreateText("Title", card.transform, "", 26, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1400f, 40f), new Vector2(44f, -30f));
            questionText = UIFactory.CreateText("Question", card.transform, "", 26, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Place(questionText.rectTransform, new Vector2(0f, 1f), new Vector2(1400f, 70f), new Vector2(44f, -76f));

            rowArea = UIFactory.CreateRect("Rows", card.transform);
            rowArea.anchorMin = new Vector2(0f, 0f);
            rowArea.anchorMax = new Vector2(1f, 1f);
            rowArea.offsetMin = new Vector2(44f, 140f);
            rowArea.offsetMax = new Vector2(-44f, -160f);
            VerticalLayoutGroup layout = rowArea.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            feedbackText = UIFactory.CreateText("Feedback", card.transform, "", 24, TextAnchor.UpperLeft, UITheme.Teal);
            UIFactory.Place(feedbackText.rectTransform, new Vector2(0f, 0f), new Vector2(950f, 70f), new Vector2(44f, 50f));

            Button back = UIFactory.CreateButton("BackButton", card.transform, "Back  [Tab]", 24, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(200f, 60f), new Vector2(-364f, 36f));
            back.onClick.AddListener(Close);
            Button flag = UIFactory.CreateButton("FlagButton", card.transform, "Flag line  [E]", 26, UITheme.TealDim, UITheme.Text);
            UIFactory.Place((RectTransform)flag.transform, new Vector2(1f, 0f), new Vector2(300f, 60f), new Vector2(-44f, 36f));
            flag.onClick.AddListener(Submit);
            submitLabel = flag.GetComponentInChildren<Text>();
        }
    }
}
