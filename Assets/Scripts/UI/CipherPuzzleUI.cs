using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Caesar cipher puzzle. The player works out the shift and TYPES the decoded message.
    /// A letter wheel (◀ ▶ buttons) shows which letter each cipher letter becomes for a chosen shift,
    /// so the player can decode by hand without the tool giving the answer away.
    /// Enter or the Decrypt button checks the answer (case and extra spaces are ignored).
    /// Works on Android: tapping the answer box opens the phone keyboard.
    /// </summary>
    public class CipherPuzzleUI : MonoBehaviour, IMusicMoodSource
    {
        /// <summary>Music while this screen is open (see MusicManager).</summary>
        public MusicMood Mood => MusicMood.Tension;

        public static CipherPuzzleUI Instance { get; private set; }

        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        private GameObject root;
        private Text cipherText, shiftText, feedbackText, hintText;
        private readonly Text[] wheelPlain = new Text[26];
        private InputField answerField;
        private PlayerInputHandler input;
        private string answer;
        private int wheelShift;
        private Action onSolved;
        private int openedFrame, submittedFrame = -1;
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

        public void Open(string encryptedMessage, string correctAnswer, string hint, Action solvedCallback)
        {
            answer = Normalise(correctAnswer);
            onSolved = solvedCallback;
            solving = false;
            wheelShift = 0;
            cipherText.text = encryptedMessage;
            hintText.text = hint;
            hintText.gameObject.SetActive(false);
            feedbackText.text = "";
            answerField.text = "";
            RefreshWheel();
            root.SetActive(true);
            openedFrame = Time.frameCount;
            UIFocus.Open(this);
            answerField.ActivateInputField(); // ready to type straight away
        }

        private void Update()
        {
            if (!IsOpen || solving || Time.frameCount == openedFrame || !UIFocus.IsTop(this)) return;

            // Enter always checks the answer (even while typing in the box).
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                Submit();
                return;
            }

            // While the box is focused, letters like E and Tab are typing, not shortcuts.
            if (answerField.isFocused || input == null) return;
            if (input.UISubmitPressedThisFrame) Submit();
            else if (input.UIBackPressedThisFrame) Close();
        }

        public void TurnWheel(int delta)
        {
            wheelShift = (wheelShift + delta + 26) % 26;
            RefreshWheel();
        }

        private void RefreshWheel()
        {
            shiftText.text = "SHIFT  " + wheelShift;
            for (int i = 0; i < 26; i++)
                wheelPlain[i].text = CaesarCipher.Decrypt(Alphabet[i].ToString(), wheelShift);
        }

        public void Submit()
        {
            if (solving || submittedFrame == Time.frameCount) return;
            submittedFrame = Time.frameCount;

            string typed = Normalise(answerField.text);
            if (typed.Length == 0)
            {
                ShowFeedback("Type the decoded message first.", UITheme.TextDim);
            }
            else if (typed == answer)
            {
                StartCoroutine(Solved());
                return;
            }
            else
            {
                ShowFeedback("Not quite.  " + CountCorrectWords(typed) + " of " + answer.Split(' ').Length +
                             " words are right. Check each letter again.", UITheme.Red);
            }
            answerField.ActivateInputField();
        }

        private void ShowFeedback(string message, Color color)
        {
            feedbackText.color = color;
            feedbackText.text = message;
        }

        private int CountCorrectWords(string typed)
        {
            string[] want = answer.Split(' ');
            string[] got = typed.Split(' ');
            int correct = 0;
            for (int i = 0; i < want.Length && i < got.Length; i++)
                if (want[i] == got[i]) correct++;
            return correct;
        }

        /// <summary>Upper case, letters and single spaces only: "the  enemy is inside!" -> "THE ENEMY IS INSIDE".</summary>
        public static string Normalise(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder();
            bool lastWasSpace = true;
            foreach (char c in text.ToUpperInvariant())
            {
                if (c >= 'A' && c <= 'Z') { sb.Append(c); lastWasSpace = false; }
                else if (char.IsWhiteSpace(c) && !lastWasSpace) { sb.Append(' '); lastWasSpace = true; }
            }
            return sb.ToString().TrimEnd();
        }

        private IEnumerator Solved()
        {
            solving = true;
            answerField.DeactivateInputField();
            ShowFeedback("DECRYPTED  \u2022  Caesar cipher", UITheme.Teal);
            yield return new WaitForSecondsRealtime(1.6f);
            Action callback = onSolved;
            Close();
            callback?.Invoke();
        }

        public void Close()
        {
            answerField.DeactivateInputField();
            root.SetActive(false);
            onSolved = null;
            UIFocus.Close(this);
        }

        private void ToggleHint() => hintText.gameObject.SetActive(!hintText.gameObject.activeSelf);

        // ------------------------------------------------------------------ Layout

        private void BuildLayout()
        {
            Image dim = UIFactory.CreatePanel("Dim", transform, new Color(0f, 0f, 0f, 0.65f));
            UIFactory.Stretch(dim.rectTransform);
            root = dim.gameObject;

            Image card = UIFactory.CreatePanel("Card", dim.transform, UITheme.Navy);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1240f, 780f), Vector2.zero);

            Text title = UIFactory.CreateText("Title", card.transform, "DECRYPTION TOOL  \u2022  ENCRYPTED NOTE", 26, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1100f, 40f), new Vector2(44f, -30f));

            Label(card.transform, "ENCRYPTED", -90f);
            cipherText = UIFactory.CreateText("Cipher", card.transform, "", 52, TextAnchor.UpperLeft, UITheme.Red, FontStyle.Bold);
            UIFactory.Place(cipherText.rectTransform, new Vector2(0f, 1f), new Vector2(1150f, 70f), new Vector2(44f, -118f));

            // Letter wheel: top row = cipher letter, bottom row = what it becomes at this shift.
            Label(card.transform, "LETTER WHEEL  (cipher letter \u2192 real letter)", -210f);
            Button left = UIFactory.CreateButton("WheelLeft", card.transform, "  \u25C0", 30, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)left.transform, new Vector2(0f, 1f), new Vector2(70f, 60f), new Vector2(44f, -246f));
            left.onClick.AddListener(() => TurnWheel(-1));
            shiftText = UIFactory.CreateText("Shift", card.transform, "SHIFT  0", 30, TextAnchor.MiddleCenter, UITheme.Text, FontStyle.Bold);
            UIFactory.Place(shiftText.rectTransform, new Vector2(0f, 1f), new Vector2(180f, 60f), new Vector2(118f, -246f));
            Button right = UIFactory.CreateButton("WheelRight", card.transform, "  \u25B6", 30, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)right.transform, new Vector2(0f, 1f), new Vector2(70f, 60f), new Vector2(302f, -246f));
            right.onClick.AddListener(() => TurnWheel(1));

            for (int i = 0; i < 26; i++)
            {
                float x = 44f + i * 44f;
                Text top = UIFactory.CreateText("Cipher_" + Alphabet[i], card.transform, Alphabet[i].ToString(), 26, TextAnchor.MiddleCenter, UITheme.TextDim, FontStyle.Bold);
                UIFactory.Place(top.rectTransform, new Vector2(0f, 1f), new Vector2(40f, 34f), new Vector2(x, -318f));
                wheelPlain[i] = UIFactory.CreateText("Plain_" + Alphabet[i], card.transform, "", 26, TextAnchor.MiddleCenter, UITheme.Teal, FontStyle.Bold);
                UIFactory.Place(wheelPlain[i].rectTransform, new Vector2(0f, 1f), new Vector2(40f, 34f), new Vector2(x, -354f));
            }

            // Typed answer
            Label(card.transform, "TYPE THE DECODED MESSAGE", -414f);
            answerField = CreateInputField(card.transform);
            UIFactory.Place((RectTransform)answerField.transform, new Vector2(0f, 1f), new Vector2(1150f, 74f), new Vector2(44f, -444f));

            feedbackText = UIFactory.CreateText("Feedback", card.transform, "", 24, TextAnchor.UpperLeft, UITheme.Teal);
            UIFactory.Place(feedbackText.rectTransform, new Vector2(0f, 1f), new Vector2(1150f, 40f), new Vector2(44f, -532f));

            hintText = UIFactory.CreateText("Hint", card.transform, "", 22, TextAnchor.UpperLeft, UITheme.TextDim, FontStyle.Italic);
            UIFactory.Place(hintText.rectTransform, new Vector2(0f, 1f), new Vector2(1150f, 70f), new Vector2(44f, -578f));

            Button hint = UIFactory.CreateButton("HintButton", card.transform, "Hint", 24, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)hint.transform, new Vector2(1f, 0f), new Vector2(140f, 60f), new Vector2(-604f, 36f));
            hint.onClick.AddListener(ToggleHint);
            Button back = UIFactory.CreateButton("BackButton", card.transform, "Back  [Esc]", 24, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(200f, 60f), new Vector2(-388f, 36f));
            back.onClick.AddListener(Close);
            Button decrypt = UIFactory.CreateButton("DecryptButton", card.transform, "Decrypt  [Enter]", 26, UITheme.TealDim, UITheme.Text);
            UIFactory.Place((RectTransform)decrypt.transform, new Vector2(1f, 0f), new Vector2(300f, 60f), new Vector2(-44f, 36f));
            decrypt.onClick.AddListener(Submit);
        }

        private static void Label(Transform parent, string text, float y)
        {
            Text label = UIFactory.CreateText("Label", parent, text, 18, TextAnchor.UpperLeft, UITheme.TextDim);
            UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(900f, 30f), new Vector2(44f, y));
        }

        /// <summary>Legacy UI InputField built in code (box + text + placeholder).</summary>
        private static InputField CreateInputField(Transform parent)
        {
            Image box = UIFactory.CreatePanel("AnswerField", parent, UITheme.NavyLight);
            Text text = UIFactory.CreateText("Text", box.transform, "", 40, TextAnchor.MiddleLeft, UITheme.Text, FontStyle.Bold);
            UIFactory.Stretch(text.rectTransform, 20f, 6f);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text placeholder = UIFactory.CreateText("Placeholder", box.transform, "Click here and type...", 30, TextAnchor.MiddleLeft, UITheme.TextDim, FontStyle.Italic);
            UIFactory.Stretch(placeholder.rectTransform, 20f, 6f);

            InputField field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 60;
            field.characterValidation = InputField.CharacterValidation.None;
            field.caretColor = UITheme.Teal;
            field.customCaretColor = true;
            return field;
        }
    }
}
