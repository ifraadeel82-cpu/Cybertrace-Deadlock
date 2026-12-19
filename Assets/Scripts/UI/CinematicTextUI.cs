using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Cybertrace.UI
{
    /// <summary>
    /// Big centred text for cinematics: the encrypted message, "URGENT INVESTIGATION REQUEST",
    /// chapter titles. Can "decrypt" text in with a glitch effect.
    /// </summary>
    public class CinematicTextUI : MonoBehaviour
    {
        public static CinematicTextUI Instance { get; private set; }

        private const string GlitchChars = "#$%&@!?/\\<>[]{}01";
        private Text mainText;
        private Text subText;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);
            mainText = UIFactory.CreateText("Main", transform, "", 40, TextAnchor.MiddleCenter, UITheme.Teal);
            UIFactory.Place(mainText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1400f, 400f), new Vector2(0f, 40f));
            subText = UIFactory.CreateText("Sub", transform, "", 26, TextAnchor.MiddleCenter, UITheme.TextDim);
            UIFactory.Place(subText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1400f, 80f), new Vector2(0f, -200f));
            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(string main, string sub, Color color)
        {
            mainText.color = color;
            mainText.text = main;
            subText.text = sub;
        }

        public void Hide()
        {
            mainText.text = "";
            subText.text = "";
        }

        /// <summary>Reveals the text left to right, scrambling the not-yet-decoded letters.</summary>
        public IEnumerator Decrypt(string message, string sub, Color color, float seconds)
        {
            mainText.color = color;
            subText.text = sub;
            var builder = new StringBuilder(message.Length);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                int revealed = Mathf.FloorToInt(message.Length * (t / seconds));
                builder.Clear();
                for (int i = 0; i < message.Length; i++)
                {
                    char c = message[i];
                    bool keep = i < revealed || char.IsWhiteSpace(c);
                    builder.Append(keep ? c : GlitchChars[Random.Range(0, GlitchChars.Length)]);
                }
                mainText.text = builder.ToString();
                yield return null;
            }
            mainText.text = message;
        }

        /// <summary>Scrambles the current text away (the "message glitches" moment).</summary>
        public IEnumerator GlitchOut(float seconds)
        {
            string original = mainText.text;
            var builder = new StringBuilder(original.Length);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float amount = t / seconds;
                builder.Clear();
                foreach (char c in original)
                {
                    if (char.IsWhiteSpace(c)) builder.Append(c);
                    else if (Random.value < amount) builder.Append(GlitchChars[Random.Range(0, GlitchChars.Length)]);
                    else builder.Append(c);
                }
                mainText.text = builder.ToString();
                yield return null;
            }
            Hide();
        }
    }
}
