using UnityEngine;

namespace Cybertrace.Menu
{
    /// <summary>
    /// The menu's CCTV monitors: each shows a still from a Headquarters camera (with its label overlay) and now and
    /// then one switches to another camera through a short burst of static. Glitch() is used by the intro.
    /// </summary>
    public class CctvFeeds : MonoBehaviour
    {
        public Renderer[] screens;
        public Renderer[] overlays;
        [Tooltip("Camera pictures. labels[i] is the overlay (name, REC) for feeds[i].")]
        public Texture[] feeds;
        public Texture[] labels;
        public Texture noise;
        [Tooltip("Seconds between camera switches.")]
        public float switchSeconds = 6f;

        private Material[] screenMats, overlayMats;
        private int[] showing;
        private float[] glitchUntil;
        private bool[] glitching;
        private float timer;
        private int nextFeed;

        private void Start()
        {
            int n = screens.Length;
            screenMats = new Material[n];
            overlayMats = new Material[n];
            showing = new int[n];
            glitchUntil = new float[n];
            glitching = new bool[n];
            for (int i = 0; i < n; i++)
            {
                screenMats[i] = screens[i].material;
                if (overlays != null && i < overlays.Length && overlays[i] != null) overlayMats[i] = overlays[i].material;
                Show(i, feeds.Length > 0 ? i % feeds.Length : 0);
            }
            nextFeed = n;
        }

        public void Show(int screen, int feed)
        {
            if (feeds.Length == 0) return;
            feed %= feeds.Length;
            showing[screen] = feed;
            screenMats[screen].mainTexture = feeds[feed];
            screenMats[screen].mainTextureScale = Vector2.one;
            screenMats[screen].mainTextureOffset = Vector2.zero;
            if (overlayMats[screen] != null && labels != null && feed < labels.Length) overlayMats[screen].mainTexture = labels[feed];
        }

        /// <summary>Static on one screen for a while, then it comes back on a different camera.</summary>
        public void Glitch(int screen, float seconds)
        {
            if (screenMats == null || screen < 0 || screen >= screenMats.Length) return;
            glitchUntil[screen] = Time.unscaledTime + seconds;
            glitching[screen] = true;
        }

        private void Update()
        {
            if (screenMats == null || screenMats.Length == 0) return;
            float now = Time.unscaledTime;

            timer += Time.unscaledDeltaTime;
            if (timer >= switchSeconds)
            {
                timer = 0f;
                Glitch(Random.Range(0, screenMats.Length), 0.18f);
            }

            for (int i = 0; i < screenMats.Length; i++)
            {
                Material m = screenMats[i];
                if (now < glitchUntil[i])
                {
                    // Static: noise picture jumping around.
                    if (noise != null) m.mainTexture = noise;
                    m.mainTextureScale = new Vector2(1f, Random.Range(0.2f, 1f));
                    m.mainTextureOffset = new Vector2(Random.value, Random.value);
                }
                else if (glitching[i])
                {
                    glitching[i] = false;
                    int feed = nextFeed++ % Mathf.Max(1, feeds.Length);
                    if (feed == showing[i]) feed = nextFeed++ % Mathf.Max(1, feeds.Length);
                    Show(i, feed); // back on, now showing another camera
                }
                // gentle brightness flicker of an old monitor
                Color c = Color.white * (0.82f + Mathf.PerlinNoise(now * 3f, i * 7.1f) * 0.12f);
                c.a = 1f;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            }
        }
    }
}
