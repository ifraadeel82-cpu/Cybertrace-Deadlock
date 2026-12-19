using System.Collections;
using UnityEngine;

namespace Cybertrace.UI
{
    /// <summary>Full-screen black overlay for fade-in / fade-out between story moments.</summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        [Tooltip("Start fully black (story scenes that open with a cinematic).")]
        [SerializeField] private bool startBlack = false;

        private CanvasGroup group;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);
            UIFactory.Stretch(UIFactory.CreatePanel("Black", transform, Color.black).rectTransform);
            group = gameObject.AddComponent<CanvasGroup>();
            SetBlack(startBlack);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetBlack(bool black)
        {
            group.alpha = black ? 1f : 0f;
            group.blocksRaycasts = black;
        }

        public IEnumerator FadeOut(float seconds) => Fade(0f, 1f, seconds);
        public IEnumerator FadeIn(float seconds) => Fade(1f, 0f, seconds);

        private IEnumerator Fade(float from, float to, float seconds)
        {
            group.blocksRaycasts = true;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
            group.blocksRaycasts = to > 0.5f;
        }
    }
}
