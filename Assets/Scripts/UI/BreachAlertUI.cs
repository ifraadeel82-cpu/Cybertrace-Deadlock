using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Core;

namespace Cybertrace.UI
{
    /// <summary>
    /// Full-screen security alert for crime-thriller moments (Chapter 2: someone is breaking into the server):
    /// flashing red screen edges, a shaking alert panel, live intrusion lines, a siren, and the room lit red.
    /// Built in code, nothing to set up: yield return BreachAlertUI.Play(title, target, seconds).
    /// </summary>
    public class BreachAlertUI : MonoBehaviour
    {
        private static readonly Color Red = new Color(0.86f, 0.2f, 0.24f);
        private static readonly string[] Intrusion =
        {
            "> inbound connection 10.4.13.77:4431 ........ DENIED",
            "> brute force on account admin_root ......... DENIED",
            "> firewall rule 7 bypass attempt ............ BLOCKED",
            "> inbound connection 10.4.13.77:4432 ........ DENIED",
            "> privilege escalation request .............. DENIED",
            "> source trace in progress...",
        };

        /// <summary>Shows the alert for a few seconds (the player can't move meanwhile), then removes itself.</summary>
        public static IEnumerator Play(string title, string target, float seconds, AudioClip extraSound = null)
        {
            GameObject go = new GameObject("BreachAlert");
            BreachAlertUI alert = go.AddComponent<BreachAlertUI>();
            UIFocus.Open(alert);
            yield return alert.Run(title, target, seconds, extraSound);
            UIFocus.Close(alert);
            Destroy(go);
        }

        private IEnumerator Run(string title, string target, float seconds, AudioClip extraSound)
        {
            // ---- layout
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Transform root = transform;

            Image wash = UIFactory.CreatePanel("RedWash", root, new Color(0.5f, 0f, 0.02f, 0f));
            UIFactory.Stretch(wash.rectTransform);
            RawImage edges = UIFactory.CreateRect("RedEdges", root).gameObject.AddComponent<RawImage>();
            edges.texture = EdgeTexture();
            edges.color = new Color(1f, 0.1f, 0.12f, 0f);
            UIFactory.Stretch(edges.rectTransform);

            Image panel = UIFactory.CreatePanel("Panel", root, new Color(0.05f, 0.01f, 0.02f, 0.88f));
            RectTransform panelRect = panel.rectTransform;
            UIFactory.Place(panelRect, new Vector2(0.5f, 0.5f), new Vector2(1180f, 470f), new Vector2(0f, 60f));
            for (int i = 0; i < 2; i++)
            {
                Image bar = UIFactory.CreatePanel("Bar", panelRect, Red);
                UIFactory.Place(bar.rectTransform, new Vector2(0.5f, i), new Vector2(1180f, 6f), Vector2.zero);
            }
            Text head = Label(panelRect, "SECURITY ALERT", MenuFonts.HeadingBold, 92, Red, TextAnchor.UpperCenter);
            UIFactory.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(1100f, 110f), new Vector2(0f, -26f));
            Text sub = Label(panelRect, title, MenuFonts.HeadingBold, 40, Color.white, TextAnchor.UpperCenter);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(1100f, 54f), new Vector2(0f, -136f));
            Text tgt = Label(panelRect, target, MenuFonts.Mono, 26, new Color(1f, 0.75f, 0.75f), TextAnchor.UpperCenter);
            UIFactory.Place(tgt.rectTransform, new Vector2(0.5f, 1f), new Vector2(1100f, 40f), new Vector2(0f, -194f));
            Text log = Label(panelRect, "", MenuFonts.Mono, 24, new Color(1f, 0.55f, 0.55f), TextAnchor.UpperLeft);
            UIFactory.Place(log.rectTransform, new Vector2(0.5f, 1f), new Vector2(980f, 200f), new Vector2(0f, -250f));
            Text status = Label(root, "INTRUSION IN PROGRESS", MenuFonts.HeadingBold, 34, Red, TextAnchor.MiddleCenter);
            UIFactory.Place(status.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 50f), new Vector2(0f, -220f));

            // ---- sound: siren loop (+ the scene's own alert sound), music ducked
            AudioSource siren = gameObject.AddComponent<AudioSource>();
            siren.clip = ProceduralAudio.Alarm();
            siren.loop = true;
            siren.spatialBlend = 0f;
            siren.volume = 0.55f;
            siren.Play();
            if (extraSound != null) siren.PlayOneShot(extraSound, 0.9f);
            MusicManager.Duck(this, true);

            // ---- the room turns red (pulsing light at the camera)
            Light roomRed = null;
            Camera cam = Camera.main;
            if (cam != null)
            {
                GameObject lightGo = new GameObject("AlertRedLight");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.position = cam.transform.position + Vector3.up * 1.2f;
                roomRed = lightGo.AddComponent<Light>();
                roomRed.type = LightType.Point;
                roomRed.color = new Color(1f, 0.08f, 0.1f);
                roomRed.range = 12f;
                roomRed.intensity = 0f;
            }

            // ---- animate
            int shown = 0;
            float nextLine = 0.35f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float pulse = Mathf.Sin(t * Mathf.PI * 2f * 1.6f) * 0.5f + 0.5f;   // ~1.6 flashes a second
                float intro = Mathf.Clamp01(t / 0.25f), outro = Mathf.Clamp01((seconds - t) / 0.4f);
                float a = intro * outro;
                wash.color = new Color(0.5f, 0f, 0.02f, (0.1f + pulse * 0.22f) * a);
                edges.color = new Color(1f, 0.1f, 0.12f, (0.45f + pulse * 0.55f) * a);
                group.alpha = a;
                status.enabled = Mathf.Repeat(t, 0.6f) < 0.38f;
                head.color = Color.Lerp(Red, Color.white, pulse * 0.35f);
                // shake (strong at first, then settles)
                float shake = Mathf.Lerp(14f, 3f, Mathf.Clamp01(t / 1.2f));
                panelRect.anchoredPosition = new Vector2(0f, 60f) + (Random.value < 0.5f ? Random.insideUnitCircle * shake : Vector2.zero);
                if (roomRed != null) roomRed.intensity = (0.4f + pulse * 2.6f) * a;
                if (t >= nextLine && shown < Intrusion.Length)
                {
                    log.text += Intrusion[shown++] + "\n";
                    nextLine = t + 0.45f;
                }
                yield return null;
            }
            MusicManager.Duck(this, false);
        }

        private void OnDestroy() => MusicManager.Duck(this, false);

        private static Text Label(Transform parent, string content, Font font, int size, Color color, TextAnchor anchor)
        {
            Text t = UIFactory.CreateText("Text", parent, content, size, anchor, color);
            t.font = font;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>White at the screen edges, clear in the middle (tinted red by the RawImage colour).</summary>
        private static Texture2D EdgeTexture()
        {
            const int w = 128, h = 72;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x / (w - 1f) * 2f - 1f), dy = Mathf.Abs(y / (h - 1f) * 2f - 1f);
                    float d = Mathf.Max(dx, dy);
                    float a = Mathf.Clamp01((d - 0.6f) / 0.4f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
