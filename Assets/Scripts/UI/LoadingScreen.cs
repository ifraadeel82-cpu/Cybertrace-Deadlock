using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Cybertrace.Core;

namespace Cybertrace.UI
{
    /// <summary>
    /// "Case file" loading screen shown between scenes (main menu -> game, chapter -> next scene, pause -> main menu).
    /// Loads the scene in the background with LoadSceneAsync, so the screen keeps animating instead of freezing.
    /// Usage: LoadingScreen.Load("Headquarters", "CHAPTER 1 - THE DEAD CEO").
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public static bool IsLoading => instance != null;
        private static LoadingScreen instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private static readonly string[] Status =
        {
            "DECRYPTING EVIDENCE VAULT",
            "RECONSTRUCTING TIMELINE",
            "SYNCING SURVEILLANCE FEEDS",
            "VERIFYING ACCESS LOGS",
            "LOADING CASE FILE",
        };

        private CanvasGroup group;
        private RectTransform fill;
        private Text percent, status;
        private Image blink;

        public static void Load(string sceneName, string caption = "")
        {
            if (instance != null) return;
            Time.timeScale = 1f; // never load while paused
            GameObject go = new GameObject("LoadingScreen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LoadingScreen>();
            instance.Build(caption);
            instance.StartCoroutine(instance.Run(sceneName));
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private IEnumerator Run(string sceneName)
        {
            yield return Fade(0f, 1f, 0.3f);

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null) { Debug.LogError("CYBERTRACE: scene '" + sceneName + "' is not in the build list."); Destroy(gameObject); yield break; }
            op.allowSceneActivation = false;

            float shown = 0f, timer = 0f;
            while (shown < 1f)
            {
                timer += Time.unscaledDeltaTime;
                float real = Mathf.Clamp01(op.progress / 0.9f);           // Unity stops at 0.9 until activation
                float target = Mathf.Min(real, timer / 1.6f);             // at least ~1.6 s so it can be read
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.2f);
                SetProgress(shown, timer);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null;
            yield return null; // let the new scene run Awake/Start behind the screen
            yield return Fade(1f, 0f, 0.6f);
            Destroy(gameObject);
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        private void SetProgress(float value, float time)
        {
            fill.anchorMax = new Vector2(value, 1f);
            percent.text = Mathf.RoundToInt(value * 100f) + "%";
            status.text = Status[Mathf.Min(Status.Length - 1, (int)(value * Status.Length))] + "...";
            blink.enabled = Mathf.Repeat(time, 0.8f) < 0.45f;
        }

        // ------------------------------------------------------------------ layout

        private void Build(string caption)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // above everything
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>(); // blocks clicks on the old scene
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            Font heading = MenuFonts.Heading, mono = MenuFonts.Mono;
            Color cyan = new Color(0.15f, 0.78f, 0.91f), dim = new Color(0.55f, 0.65f, 0.72f);

            Image bg = UIFactory.CreatePanel("Background", transform, new Color(0.03f, 0.05f, 0.086f, 1f));
            UIFactory.Stretch(bg.rectTransform);

            Text tag = Label("Tag", "CYBERTRACE  //  CASE FILE #001", mono, 26, cyan, TextAnchor.LowerLeft);
            UIFactory.Place(tag.rectTransform, new Vector2(0f, 0f), new Vector2(1200, 40), new Vector2(140, 330));

            Text title = Label("Title", string.IsNullOrEmpty(caption) ? "LOADING INVESTIGATION" : caption, heading, 62,
                               new Color(0.92f, 0.95f, 0.98f), TextAnchor.LowerLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(1600, 80), new Vector2(140, 245));

            Image track = UIFactory.CreatePanel("Track", transform, new Color(1f, 1f, 1f, 0.08f));
            UIFactory.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(1640, 6), new Vector2(140, 210));
            Image bar = UIFactory.CreatePanel("Fill", track.transform, cyan);
            fill = bar.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            status = Label("Status", "", mono, 24, dim, TextAnchor.UpperLeft);
            UIFactory.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(1000, 36), new Vector2(140, 160));
            percent = Label("Percent", "0%", mono, 24, cyan, TextAnchor.UpperRight);
            UIFactory.Place(percent.rectTransform, new Vector2(0f, 0f), new Vector2(300, 36), new Vector2(1480, 160));

            blink = UIFactory.CreatePanel("Rec", transform, new Color(0.85f, 0.24f, 0.27f)); // blinking "recording" square
            UIFactory.Place(blink.rectTransform, new Vector2(0f, 0f), new Vector2(16, 16), new Vector2(110, 176));
        }

        private Text Label(string name, string content, Font font, int size, Color color, TextAnchor anchor)
        {
            Text t = UIFactory.CreateText(name, transform, content, size, anchor, color);
            if (font != null) t.font = font;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
    }

    /// <summary>The menu fonts (in Assets/Resources/Fonts, SIL Open Font License). Falls back to Unity's default font.</summary>
    public static class MenuFonts
    {
        private static Font heading, headingBold, mono;
        public static Font Heading => heading != null ? heading : heading = LoadOr("Fonts/Rajdhani-SemiBold");
        public static Font HeadingBold => headingBold != null ? headingBold : headingBold = LoadOr("Fonts/Rajdhani-Bold");
        public static Font Mono => mono != null ? mono : mono = LoadOr("Fonts/ShareTechMono-Regular");

        private static Font LoadOr(string path)
        {
            Font f = Resources.Load<Font>(path);
            return f != null ? f : UIFactory.DefaultFont;
        }
    }
}
