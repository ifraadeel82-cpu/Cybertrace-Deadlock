using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// "Where do I go?" marker. A teal diamond with the distance sits over the next objective target
    /// (person, computer, door, exit). When the target is off-screen or behind you, the marker slides to the
    /// screen edge and an arrow points the way. Targets come from Objectives.Set(text, targets...).
    /// Created by ObjectiveUI, so every scene with a HUD gets it without rebuilding.
    /// </summary>
    public class ObjectiveMarkerUI : MonoBehaviour
    {
        private const float EdgeMargin = 70f;     // pixels from the screen edge (reference 1920x1080)
        private const float HideDistance = 1.8f;  // close enough: the interaction prompt takes over
        private const float RescanSeconds = 0.4f;

        private RectTransform rect;
        private RectTransform marker;
        private RectTransform arrow;
        private Text distanceText;
        private CanvasGroup group;

        private Transform player;
        private Transform target;
        private Collider targetCollider;
        private float nextScan;

        private void Awake()
        {
            rect = (RectTransform)transform;
            UIFactory.Stretch(rect);
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            marker = UIFactory.CreateRect("Marker", transform);
            marker.sizeDelta = new Vector2(60f, 60f);

            Image outline = UIFactory.CreatePanel("Outline", marker, new Color(0.02f, 0.05f, 0.1f, 0.85f));
            UIFactory.Place(outline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(26f, 26f), Vector2.zero);
            outline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            outline.raycastTarget = false;
            Image diamond = UIFactory.CreatePanel("Diamond", marker, UITheme.Teal);
            UIFactory.Place(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(18f, 18f), Vector2.zero);
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            diamond.raycastTarget = false;
            Image core = UIFactory.CreatePanel("Core", marker, new Color(0.02f, 0.05f, 0.1f, 0.9f));
            UIFactory.Place(core.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), Vector2.zero);
            core.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            core.raycastTarget = false;

            distanceText = UIFactory.CreateText("Distance", marker, "", 20, TextAnchor.UpperCenter, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(distanceText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(120f, 30f), new Vector2(0f, -32f));
            distanceText.raycastTarget = false;
            Shadow shadow = distanceText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);

            arrow = UIFactory.CreateRect("Arrow", marker);
            arrow.sizeDelta = new Vector2(60f, 60f);
            Text arrowGlyph = UIFactory.CreateText("Glyph", arrow, "\u25B2", 22, TextAnchor.MiddleCenter, UITheme.Teal);
            UIFactory.Place(arrowGlyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(30f, 30f), new Vector2(0f, 2f));
            arrowGlyph.raycastTarget = false;

            group.alpha = 0f;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + RescanSeconds;
                Rescan();
            }

            Camera cam = Camera.main;
            bool show = target != null && cam != null && player != null && !UIFocus.IsAnyOpen &&
                        !string.IsNullOrEmpty(Objectives.Current);
            Vector3 world = Vector3.zero;
            float distance = 0f;
            if (show)
            {
                world = TargetPoint();
                Vector3 flat = world - player.position;
                flat.y = 0f;
                distance = flat.magnitude;
                if (distance < HideDistance) show = false;
            }
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (!show) return;

            // World -> screen. Behind the camera: mirror it so the arrow still points the right way.
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }

            float scale = rect.lossyScale.x > 0f ? rect.lossyScale.x : 1f;
            float margin = EdgeMargin * scale;
            Vector2 screen = new Vector2(sp.x, sp.y);
            bool onScreen = !behind && screen.x > margin && screen.x < Screen.width - margin &&
                            screen.y > margin && screen.y < Screen.height - margin;

            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            if (!onScreen)
            {
                Vector2 dir = screen - center;
                if (behind && dir.sqrMagnitude < 1f) dir = Vector2.down;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                float kx = Mathf.Abs(dir.x) > 0.001f ? (center.x - margin) / Mathf.Abs(dir.x) : float.MaxValue;
                float ky = Mathf.Abs(dir.y) > 0.001f ? (center.y - margin) / Mathf.Abs(dir.y) : float.MaxValue;
                screen = center + dir * Mathf.Min(kx, ky);
                arrow.gameObject.SetActive(true);
                arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            }
            else arrow.gameObject.SetActive(false);

            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, null, out local);
            marker.anchoredPosition = local;
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            marker.localScale = new Vector3(pulse, pulse, 1f);
            distanceText.text = Mathf.RoundToInt(distance) + " m";
        }

        private Vector3 TargetPoint()
        {
            if (targetCollider != null && targetCollider.enabled)
            {
                Bounds b = targetCollider.bounds;
                return new Vector3(b.center.x, b.max.y + 0.3f, b.center.z);
            }
            return target.position + Vector3.up * 1.2f;
        }

        /// <summary>Picks the first target in the list that still needs doing.</summary>
        private void Rescan()
        {
            if (player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) player = p.transform;
            }

            target = null;
            targetCollider = null;
            foreach (string entry in Objectives.Targets)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                string name = entry;
                string gate = null;
                int bar = entry.IndexOf('|');
                if (bar >= 0) { name = entry.Substring(0, bar); gate = entry.Substring(bar + 1); }
                if (Done(gate)) continue;

                GameObject go = GameObject.Find(name); // active objects only: hidden ones are skipped
                if (go == null) continue;
                Interactable interactable = go.GetComponent<Interactable>();
                if (interactable != null && !interactable.CanInteract) continue; // collected, opened, or not ready
                target = go.transform;
                targetCollider = go.GetComponent<Collider>();
                if (targetCollider is CharacterController || (targetCollider != null && targetCollider.isTrigger && interactable == null))
                    targetCollider = null; // exit zones: point at their centre instead
                return;
            }
        }

        /// <summary>"E03" = that evidence is collected; "flag_a,flag_b" = all those story flags are set.</summary>
        private static bool Done(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return false;
            foreach (string part in gate.Split(','))
            {
                string g = part.Trim();
                if (g.Length == 0) continue;
                bool isEvidence = g.Length == 3 && g[0] == 'E' && char.IsDigit(g[1]) && char.IsDigit(g[2]);
                bool done = isEvidence
                    ? EvidenceManager.Instance != null && EvidenceManager.Instance.Has(g)
                    : StoryFlags.Has(g);
                if (!done) return false;
            }
            return true;
        }
    }
}
