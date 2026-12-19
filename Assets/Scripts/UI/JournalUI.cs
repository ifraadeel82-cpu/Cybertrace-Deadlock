using System;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Investigation journal (Tab). Left: list of collected evidence. Right: the selected clue's details.
    /// The list is rebuilt from EvidenceManager every time the journal opens.
    /// </summary>
    public class JournalUI : MonoBehaviour
    {
        public static JournalUI Instance { get; private set; }

        [SerializeField] private string caseTitle = "Case file: Death of Dr. Adrian Cross";

        private GameObject root;
        private RectTransform listArea;
        private Text objectiveText, detailTitle, detailMeta, detailSummary, detailBody, emptyText;
        private PlayerInputHandler input;
        private int openedFrame;
        private Text headerText;
        private Button presentButton;
        private EvidenceData selected;
        private Action<EvidenceData> presentCallback; // set while "show evidence to someone" is active

        private bool IsOpen => root.activeSelf;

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
            if (input == null) return;

            if (!IsOpen)
            {
                if (input.InventoryPressedThisFrame && !UIFocus.IsAnyOpen && UIFocus.LastChangedFrame != Time.frameCount)
                    Open();
            }
            else if (Time.frameCount != openedFrame && UIFocus.IsTop(this))
            {
                if (input.UIBackPressedThisFrame) Close();
                else if (presentCallback != null && selected != null && input.UISubmitPressedThisFrame) Present();
            }
        }

        public void Open()
        {
            presentCallback = null;
            headerText.text = "INVESTIGATION JOURNAL";
            Rebuild();
            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
        }

        public void Close()
        {
            root.SetActive(false);
            UIFocus.Close(this);
            Action<EvidenceData> callback = presentCallback;
            presentCallback = null;
            callback?.Invoke(null); // closed without choosing
        }

        /// <summary>
        /// Opens the journal so the player can pick a clue to show someone (interrogations).
        /// The callback gets the chosen evidence, or null if they backed out.
        /// </summary>
        public void OpenForPresent(string question, Action<EvidenceData> onChosen)
        {
            headerText.text = "SHOW EVIDENCE";
            Rebuild();
            objectiveText.text = question;
            presentCallback = onChosen;
            presentButton.gameObject.SetActive(selected != null);
            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
        }

        private void Present()
        {
            Action<EvidenceData> callback = presentCallback;
            EvidenceData chosen = selected;
            presentCallback = null;
            root.SetActive(false);
            UIFocus.Close(this);
            callback?.Invoke(chosen);
        }

        private void Rebuild()
        {
            objectiveText.text = string.IsNullOrEmpty(Objectives.Current) ? "" : "Current objective:  " + Objectives.Current;

            for (int i = listArea.childCount - 1; i >= 0; i--) Destroy(listArea.GetChild(i).gameObject);

            EvidenceManager manager = EvidenceManager.Instance;
            int count = manager != null ? manager.Collected.Count : 0;
            emptyText.gameObject.SetActive(count == 0);
            ShowDetails(null);

            for (int i = 0; i < count; i++)
            {
                EvidenceData evidence = manager.Collected[i];
                Button button = UIFactory.CreateButton("Entry_" + evidence.id, listArea, evidence.DisplayName, 24, UITheme.NavyLight, UITheme.Text);
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
                button.onClick.AddListener(() => ShowDetails(evidence));
                if (i == count - 1) ShowDetails(evidence); // newest selected by default
            }
        }

        private void ShowDetails(EvidenceData evidence)
        {
            selected = evidence;
            if (presentButton != null) presentButton.gameObject.SetActive(presentCallback != null && evidence != null);
            detailTitle.text = evidence != null ? evidence.DisplayName : "";
            detailMeta.text = evidence != null && !string.IsNullOrEmpty(evidence.foundIn) ? "Found in: " + evidence.foundIn : "";
            detailSummary.text = evidence != null ? evidence.summary : "";
            detailBody.text = evidence != null ? evidence.readableText : "";
        }

        private void BuildLayout()
        {
            Image bg = UIFactory.CreatePanel("JournalPanel", transform, UITheme.Navy);
            UIFactory.Stretch(bg.rectTransform);
            root = bg.gameObject;

            Text header = UIFactory.CreateText("Header", bg.transform, "INVESTIGATION JOURNAL", 40, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            headerText = header;
            UIFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(1200f, 50f), new Vector2(64f, -48f));

            Text subtitle = UIFactory.CreateText("Case", bg.transform, caseTitle, 24, TextAnchor.UpperLeft, UITheme.TextDim);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1200f, 34f), new Vector2(64f, -102f));

            objectiveText = UIFactory.CreateText("Objective", bg.transform, "", 22, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Place(objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(1500f, 30f), new Vector2(64f, -142f));

            Text hint = UIFactory.CreateText("Hint", bg.transform, "Tab / Esc to close", 20, TextAnchor.UpperRight, UITheme.TextDim);
            UIFactory.Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 30f), new Vector2(-64f, -56f));

            // Left: evidence list
            listArea = UIFactory.CreateRect("EvidenceList", bg.transform);
            listArea.anchorMin = new Vector2(0f, 0f);
            listArea.anchorMax = new Vector2(0.36f, 1f);
            listArea.offsetMin = new Vector2(64f, 64f);
            listArea.offsetMax = new Vector2(-16f, -200f);
            VerticalLayoutGroup layout = listArea.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            emptyText = UIFactory.CreateText("Empty", bg.transform, "No evidence collected yet.", 24, TextAnchor.UpperLeft, UITheme.TextDim, FontStyle.Italic);
            UIFactory.Place(emptyText.rectTransform, new Vector2(0f, 1f), new Vector2(600f, 40f), new Vector2(64f, -210f));

            // Right: details
            Image detailBg = UIFactory.CreatePanel("Details", bg.transform, UITheme.Charcoal);
            detailBg.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            detailBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailBg.rectTransform.offsetMin = new Vector2(16f, 64f);
            detailBg.rectTransform.offsetMax = new Vector2(-64f, -200f);

            detailTitle = UIFactory.CreateText("Title", detailBg.transform, "", 34, TextAnchor.UpperLeft, UITheme.Text, FontStyle.Bold);
            UIFactory.Area(detailTitle.rectTransform, new Vector2(0f, 0.88f), new Vector2(1f, 1f));
            detailTitle.rectTransform.offsetMin = new Vector2(32f, 0f);
            detailTitle.rectTransform.offsetMax = new Vector2(-32f, -24f);

            detailMeta = UIFactory.CreateText("Meta", detailBg.transform, "", 22, TextAnchor.UpperLeft, UITheme.Teal);
            UIFactory.Area(detailMeta.rectTransform, new Vector2(0f, 0.8f), new Vector2(1f, 0.88f));
            detailMeta.rectTransform.offsetMin = new Vector2(32f, 0f);
            detailMeta.rectTransform.offsetMax = new Vector2(-32f, 0f);

            detailSummary = UIFactory.CreateText("Summary", detailBg.transform, "", 24, TextAnchor.UpperLeft, UITheme.TextDim, FontStyle.Italic);
            UIFactory.Area(detailSummary.rectTransform, new Vector2(0f, 0.66f), new Vector2(1f, 0.8f));
            detailSummary.rectTransform.offsetMin = new Vector2(32f, 0f);
            detailSummary.rectTransform.offsetMax = new Vector2(-32f, 0f);

            detailBody = UIFactory.CreateText("Body", detailBg.transform, "", 24, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Area(detailBody.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.66f));
            detailBody.rectTransform.offsetMin = new Vector2(32f, 96f);
            detailBody.rectTransform.offsetMax = new Vector2(-32f, 0f);

            presentButton = UIFactory.CreateButton("PresentButton", detailBg.transform, "Show this evidence   [E]", 26, UITheme.TealDim, UITheme.Text);
            UIFactory.Place((RectTransform)presentButton.transform, new Vector2(1f, 0f), new Vector2(380f, 64f), new Vector2(-24f, 20f));
            presentButton.onClick.AddListener(Present);
            presentButton.gameObject.SetActive(false);
        }
    }
}
