using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using Cybertrace.Core;
using Cybertrace.UI;

namespace Cybertrace.Controls
{
    /// <summary>
    /// On-screen controls for phones (Android). Built in code, no scene setup needed:
    /// it creates itself on a phone (or in Unity's Device Simulator) and stays for the whole game.
    ///
    /// How it works (viva): Unity's OnScreenStick / OnScreenButton pretend to be a GAMEPAD.
    /// PlayerInputHandler already has a gamepad binding for every action, so the rest of
    /// the game does not know (or care) that the "gamepad" is really a finger.
    /// Only looking around is custom: dragging on the right half of the screen (TouchLookArea).
    ///
    /// Three layouts, switched automatically:
    ///   Explore: move stick, USE, JUMP, journal, camera, pause.
    ///   Fight  : move stick, ATTACK, BLOCK, DODGE (while the combat health bars are shown).
    ///   Menu   : CONTINUE, BACK, arrows (while dialogue / journal / computer / puzzle is open).
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        /// <summary>True when the touch controls are on screen (used for prompts and auto-run).</summary>
        public static bool Active { get; private set; }

        private GameObject explore, fight, menu, always;
        private static Sprite circle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnPhone()
        {
            // isMobilePlatform is also true in Unity's Device Simulator, so it can be tested in the editor.
            if (!Application.isMobilePlatform) return;
            if (FindAnyObjectByType<TouchControls>() != null) return;

            GameObject go = new GameObject("TouchControls");
            DontDestroyOnLoad(go);
            go.AddComponent<TouchControls>();
            MobileSettings.Apply();
        }

        private void Awake()
        {
            Active = true;
            Build();
        }

        private void OnDestroy() => Active = false;

        private void Update()
        {
            bool inMenu = UIFocus.IsAnyOpen;
            bool inFight = !inMenu && CombatHUD.Instance != null && CombatHUD.Instance.IsShowing;
            SetShown(menu, inMenu);
            SetShown(fight, inFight);
            SetShown(explore, !inMenu && !inFight);
        }

        private static void SetShown(GameObject group, bool shown)
        {
            if (group.activeSelf != shown) group.SetActive(shown);
        }

        // ------------------------------------------------------------------ layout

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45; // above the HUD and dialogue, below the black fader
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Vector2 bottomLeft = new Vector2(0, 0), bottomRight = new Vector2(1, 0), topRight = new Vector2(1, 1);

            // Explore + Fight share the move stick and look area, so they sit in one "play" group.
            explore = Group("Explore");
            fight = Group("Fight");
            menu = Group("Menu");
            always = Group("Always");

            // Look area first, so the buttons drawn after it get the touch before it does.
            foreach (GameObject play in new[] { explore, fight })
            {
                RectTransform look = UIFactory.CreateRect("LookArea", play.transform);
                UIFactory.Area(look, new Vector2(0.45f, 0f), new Vector2(1f, 0.85f));
                look.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // invisible, still catches touches
                look.gameObject.AddComponent<TouchLookArea>();
                Stick(play.transform);
            }

            Button(explore.transform, "USE",     "<Gamepad>/buttonWest",  bottomRight, 170, new Vector2(-150, 260));
            Button(explore.transform, "JUMP",    "<Gamepad>/buttonSouth", bottomRight, 130, new Vector2(-380, 130));
            Button(explore.transform, "JOURNAL", "<Gamepad>/select",      topRight,    110, new Vector2(-200, -40));
            Button(explore.transform, "VIEW",    "<Gamepad>/dpad/up",     topRight,    110, new Vector2(-330, -40));

            Button(fight.transform, "ATTACK", "<Gamepad>/rightTrigger", bottomRight, 190, new Vector2(-170, 140));
            Button(fight.transform, "BLOCK",  "<Gamepad>/leftTrigger",  bottomRight, 150, new Vector2(-390, 120));
            Button(fight.transform, "DODGE",  "<Gamepad>/buttonEast",   bottomRight, 140, new Vector2(-200, 360));

            Button(menu.transform, "CONTINUE", "<Gamepad>/buttonSouth", bottomRight, 150, new Vector2(-40, 340));
            Button(menu.transform, "BACK",     "<Gamepad>/buttonEast",  topRight,    110, new Vector2(-200, -40));
            Button(menu.transform, "<",        "<Gamepad>/dpad/left",   bottomLeft,  110, new Vector2(40, 340));
            Button(menu.transform, ">",        "<Gamepad>/dpad/right",  bottomLeft,  110, new Vector2(170, 340));

            Button(always.transform, "II", "<Gamepad>/start", topRight, 100, new Vector2(-60, -40));
        }

        private GameObject Group(string name)
        {
            RectTransform rect = UIFactory.CreateRect(name, transform);
            UIFactory.Stretch(rect);
            return rect.gameObject;
        }

        /// <summary>Left thumb stick. Its knob is the OnScreenStick (it moves with the finger).</summary>
        private static void Stick(Transform parent)
        {
            Image ring = Circle("StickBase", parent, new Color(0.55f, 0.8f, 0.85f, 0.18f));
            UIFactory.Place(ring.rectTransform, Vector2.zero, new Vector2(300, 300), new Vector2(110, 90));

            GameObject knobGo = new GameObject("StickKnob", typeof(RectTransform));
            knobGo.SetActive(false); // set the control path BEFORE the stick switches on
            knobGo.transform.SetParent(ring.transform, false);
            RectTransform knob = (RectTransform)knobGo.transform;
            knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(130, 130);
            Image knobImage = knobGo.AddComponent<Image>();
            knobImage.sprite = CircleSprite();
            knobImage.color = new Color(0f, 0.78f, 0.78f, 0.55f);
            OnScreenStick stick = knobGo.AddComponent<OnScreenStick>();
            stick.controlPath = "<Gamepad>/leftStick";
            stick.movementRange = 95f;
            knobGo.SetActive(true);
        }

        /// <summary>Round button that holds a gamepad button down while the finger is on it.</summary>
        private static void Button(Transform parent, string label, string gamepadPath, Vector2 anchor, float size, Vector2 offset)
        {
            Image image = Circle(label, parent, new Color(0.05f, 0.12f, 0.2f, 0.55f));
            image.gameObject.SetActive(false);
            UIFactory.Place(image.rectTransform, anchor, new Vector2(size, size), offset);

            Image rim = Circle("Rim", image.transform, new Color(0f, 0.78f, 0.78f, 0.6f));
            rim.sprite = RingSprite();
            rim.raycastTarget = false;
            UIFactory.Stretch(rim.rectTransform);

            int fontSize = label.Length > 5 ? 22 : label.Length > 2 ? 26 : 40;
            Text text = UIFactory.CreateText("Label", image.transform, label, fontSize, TextAnchor.MiddleCenter,
                                             new Color(0.9f, 0.97f, 1f, 0.95f), FontStyle.Bold);
            UIFactory.Stretch(text.rectTransform);

            OnScreenButton button = image.gameObject.AddComponent<OnScreenButton>();
            button.controlPath = gamepadPath;
            image.gameObject.SetActive(true);
        }

        private static Image Circle(string name, Transform parent, Color color)
        {
            Image image = UIFactory.CreatePanel(name, parent, color);
            image.sprite = CircleSprite();
            return image;
        }

        // Sprites drawn in code (no image files to import).
        private static Sprite CircleSprite()
        {
            if (circle == null) circle = MakeSprite(0f);
            return circle;
        }

        private static Sprite ring;
        private static Sprite RingSprite()
        {
            if (ring == null) ring = MakeSprite(0.88f);
            return ring;
        }

        /// <summary>Soft-edged disc (hole = 0) or ring (hole = inner radius, 0..1).</summary>
        private static Sprite MakeSprite(float hole)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color32[] pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01((1f - d) * r * 0.5f);                   // soft outer edge
                    if (hole > 0f) a *= Mathf.Clamp01((d - hole) * r * 0.5f);        // soft inner edge
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>
    /// Drag a finger on the right half of the screen to look around.
    /// PlayerInputHandler adds this to the mouse / stick look.
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Degrees turned when the finger crosses the full screen height.</summary>
        public static float DegreesPerScreen = 150f;

        private static Vector2 pending;
        private int pointerId = int.MinValue;

        /// <summary>Degrees to turn since the last call (then resets to zero).</summary>
        public static Vector2 ConsumeDegrees()
        {
            Vector2 d = pending;
            pending = Vector2.zero;
            return d;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId == int.MinValue) pointerId = e.pointerId;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pending += e.delta / Mathf.Max(1, Screen.height) * DegreesPerScreen;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointerId) pointerId = int.MinValue;
        }

        private void OnDisable()
        {
            pointerId = int.MinValue;
            pending = Vector2.zero;
        }
    }
}
