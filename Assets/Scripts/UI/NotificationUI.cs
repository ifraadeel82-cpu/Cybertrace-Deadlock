using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Top-right pop-ups like "EVIDENCE COLLECTED: E02 Handwritten note".
    /// Messages wait in a queue and show one at a time.
    /// </summary>
    public class NotificationUI : MonoBehaviour
    {
        public static NotificationUI Instance { get; private set; }

        [SerializeField] private float showSeconds = 3f;
        [SerializeField] private AudioClip sound;
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        private readonly Queue<(string title, string body)> queue = new Queue<(string, string)>();
        private CanvasGroup group;
        private Text titleText;
        private Text bodyText;
        private AudioSource audioSource;
        private bool showing;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);

            Image bg = UIFactory.CreatePanel("Box", transform, new Color(0.04f, 0.07f, 0.13f, 0.88f));
            UIFactory.Place(bg.rectTransform, new Vector2(1f, 1f), new Vector2(520f, 100f), new Vector2(-32f, -32f));
            bg.raycastTarget = false;
            group = bg.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            titleText = UIFactory.CreateText("Title", bg.transform, "", 18, TextAnchor.UpperLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Area(titleText.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1f));
            titleText.rectTransform.offsetMin = new Vector2(20f, 0f);
            titleText.rectTransform.offsetMax = new Vector2(-16f, -12f);

            bodyText = UIFactory.CreateText("Body", bg.transform, "", 24, TextAnchor.UpperLeft, UITheme.Text);
            UIFactory.Area(bodyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.6f));
            bodyText.rectTransform.offsetMin = new Vector2(20f, 8f);
            bodyText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.ignoreListenerPause = true;
            audioSource.volume = volume;
        }

        private void Start()
        {
            if (EvidenceManager.Instance != null)
                EvidenceManager.Instance.EvidenceCollected += OnEvidenceCollected;
        }

        private void OnDestroy()
        {
            if (EvidenceManager.Instance != null)
                EvidenceManager.Instance.EvidenceCollected -= OnEvidenceCollected;
            if (Instance == this) Instance = null;
        }

        private void OnEvidenceCollected(EvidenceData evidence)
        {
            Show("EVIDENCE COLLECTED", evidence.DisplayName + "   <color=#9AA8B5>(Tab: journal)</color>");
        }

        public void Show(string title, string body)
        {
            queue.Enqueue((title, body));
            if (!showing) StartCoroutine(ShowQueue());
        }

        private IEnumerator ShowQueue()
        {
            showing = true;
            while (queue.Count > 0)
            {
                var (title, body) = queue.Dequeue();
                titleText.text = title;
                bodyText.text = body;
                if (sound != null) audioSource.PlayOneShot(sound);

                yield return FadeTo(1f, 0.25f);
                yield return new WaitForSecondsRealtime(showSeconds);
                yield return FadeTo(0f, 0.35f);
            }
            showing = false;
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float start = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
