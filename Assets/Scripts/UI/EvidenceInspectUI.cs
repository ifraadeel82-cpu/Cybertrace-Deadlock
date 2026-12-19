using System;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Close-up view of a clue: ID, name, picture, description and readable text.
    /// E / Collect adds it to the journal. Tab / Back closes without collecting.
    /// </summary>
    public class EvidenceInspectUI : MonoBehaviour
    {
        public static EvidenceInspectUI Instance { get; private set; }

        private GameObject root;
        private Text idText, titleText, summaryText, readableText;
        private Image photo;
        private GameObject paper;
        private PlayerInputHandler input;
        private Action onCollect;
        private int openedFrame;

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

        public void Show(EvidenceData evidence, Action collectCallback)
        {
            if (evidence == null) return;
            onCollect = collectCallback;
            idText.text = "EVIDENCE  " + evidence.id + (string.IsNullOrEmpty(evidence.foundIn) ? "" : "   \u2022   " + evidence.foundIn.ToUpper());
            titleText.text = evidence.title;
            summaryText.text = evidence.summary;
            readableText.text = evidence.readableText;
            paper.SetActive(!string.IsNullOrEmpty(evidence.readableText));
            photo.sprite = evidence.photo;
            photo.gameObject.SetActive(evidence.photo != null);

            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
        }

        private void Update()
        {
            if (!IsOpen || input == null || Time.frameCount == openedFrame || !UIFocus.IsTop(this)) return;
            if (input.UISubmitPressedThisFrame) Collect();
            else if (input.UIBackPressedThisFrame) Close();
        }

        public void Collect()
        {
            Action callback = onCollect;
            Close();
            callback?.Invoke();
        }

        public void Close()
        {
            root.SetActive(false);
            onCollect = null;
            UIFocus.Close(this);
        }

        private void BuildLayout()
        {
            Image dim = UIFactory.CreatePanel("Dim", transform, new Color(0f, 0f, 0f, 0.6f));
            UIFactory.Stretch(dim.rectTransform);
            root = dim.gameObject;

            Image card = UIFactory.CreatePanel("Card", dim.transform, UITheme.Navy);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1200f, 760f), Vector2.zero);

            Image topBar = UIFactory.CreatePanel("TopBar", card.transform, UITheme.Teal);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 6f);

            idText = UIFactory.CreateText("Id", card.transform, "", 20, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(idText.rectTransform, new Vector2(0f, 1f), new Vector2(1100f, 30f), new Vector2(44f, -32f));

            titleText = UIFactory.CreateText("Title", card.transform, "", 46, TextAnchor.UpperLeft, UITheme.Text, FontStyle.Bold);
            UIFactory.Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(860f, 60f), new Vector2(44f, -66f));

            photo = UIFactory.CreatePanel("Photo", card.transform, Color.white);
            photo.preserveAspect = true;
            UIFactory.Place(photo.rectTransform, new Vector2(1f, 1f), new Vector2(200f, 200f), new Vector2(-44f, -40f));

            summaryText = UIFactory.CreateText("Summary", card.transform, "", 24, TextAnchor.UpperLeft, UITheme.TextDim, FontStyle.Italic);
            UIFactory.Place(summaryText.rectTransform, new Vector2(0f, 1f), new Vector2(860f, 70f), new Vector2(44f, -146f));

            Image paperImage = UIFactory.CreatePanel("Paper", card.transform, UITheme.Paper);
            UIFactory.Place(paperImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1110f, 400f), new Vector2(0f, -40f));
            paper = paperImage.gameObject;
            readableText = UIFactory.CreateText("Readable", paperImage.transform, "", 26, TextAnchor.UpperLeft, UITheme.Ink);
            UIFactory.Stretch(readableText.rectTransform, 28f, 22f);

            Button collect = UIFactory.CreateButton("CollectButton", card.transform, "Collect evidence   [E]", 26, UITheme.TealDim, UITheme.Text);
            UIFactory.Place((RectTransform)collect.transform, new Vector2(1f, 0f), new Vector2(380f, 64f), new Vector2(-44f, 36f));
            collect.onClick.AddListener(Collect);

            Button back = UIFactory.CreateButton("BackButton", card.transform, "Back   [Tab]", 26, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(240f, 64f), new Vector2(-444f, 36f));
            back.onClick.AddListener(Close);
        }
    }
}
