using UnityEngine;
using UnityEngine.UI;

namespace Cybertrace.UI
{
    /// <summary>The small "[E] Inspect Handwritten note" text under the crosshair.</summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        public static InteractionPromptUI Instance { get; private set; }

        private GameObject box;
        private Text label;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);

            Image bg = UIFactory.CreatePanel("PromptBox", transform, new Color(0.04f, 0.07f, 0.13f, 0.75f));
            UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(520f, 52f), new Vector2(0f, -110f));
            bg.raycastTarget = false;
            box = bg.gameObject;

            label = UIFactory.CreateText("Label", bg.transform, "", 24, TextAnchor.MiddleCenter, UITheme.Text);
            UIFactory.Stretch(label.rectTransform, 12f, 0f);
            box.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Pass null or empty to hide.</summary>
        public void Show(string prompt)
        {
            bool visible = !string.IsNullOrEmpty(prompt);
            if (box.activeSelf != visible) box.SetActive(visible);
            if (visible) label.text = "<color=#00C7C7><b>" + (Cybertrace.Controls.TouchControls.Active ? "[USE]" : "[E]") + "</b></color>  " + prompt;
        }
    }
}
