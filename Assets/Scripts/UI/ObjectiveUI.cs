using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Core;

namespace Cybertrace.UI
{
    /// <summary>Top-left "OBJECTIVE" box. Shows whatever Objectives.Current says.</summary>
    public class ObjectiveUI : MonoBehaviour
    {
        private GameObject box;
        private Text body;

        private void Awake()
        {
            UIFactory.Stretch((RectTransform)transform);
            Image bg = UIFactory.CreatePanel("ObjectiveBox", transform, new Color(0.04f, 0.07f, 0.13f, 0.7f));
            UIFactory.Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(560f, 110f), new Vector2(32f, -32f));
            bg.raycastTarget = false;
            box = bg.gameObject;

            Image accent = UIFactory.CreatePanel("Accent", bg.transform, UITheme.Teal);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.sizeDelta = new Vector2(5f, 0f);
            accent.rectTransform.anchoredPosition = new Vector2(2.5f, 0f);

            Text header = UIFactory.CreateText("Header", bg.transform, "OBJECTIVE", 18, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Area(header.rectTransform, new Vector2(0f, 0.62f), new Vector2(1f, 1f));
            header.rectTransform.offsetMin = new Vector2(22f, 0f);
            header.rectTransform.offsetMax = new Vector2(-12f, -10f);

            body = UIFactory.CreateText("Body", bg.transform, "", 24, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Area(body.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.66f));
            body.rectTransform.offsetMin = new Vector2(22f, 8f);
            body.rectTransform.offsetMax = new Vector2(-12f, 0f);

            // The on-screen "where to go" marker lives next to the objective box (no scene rebuild needed).
            if (GetComponentInChildren<ObjectiveMarkerUI>(true) == null)
            {
                GameObject markerGO = new GameObject("ObjectiveMarker", typeof(RectTransform));
                markerGO.transform.SetParent(transform, false);
                markerGO.AddComponent<ObjectiveMarkerUI>();
            }
        }

        private void OnEnable()
        {
            Objectives.Changed += Refresh;
            Refresh(Objectives.Current);
        }

        private void OnDisable()
        {
            Objectives.Changed -= Refresh;
        }

        private void Refresh(string objective)
        {
            if (box == null) return;
            box.SetActive(!string.IsNullOrEmpty(objective));
            body.text = objective;
        }
    }
}
