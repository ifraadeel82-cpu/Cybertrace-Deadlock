using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Story;
using Cybertrace.UI;

namespace Cybertrace.Menu
{
    /// <summary>
    /// The main menu scene: intro cinematic (boot sequence -> CCTV breach -> case file -> glitch title), then the menu
    /// (New Investigation, Continue, Chapter Select, Evidence Archive, Settings, Exit) over the 3D investigation room.
    /// The UI is built in code (like the other UI scripts); the room, camera shots, art and sounds are set by
    /// CYBERTRACE > Build Main Menu. Works with keyboard, mouse, gamepad and touch (landscape phones).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene (set by Build Main Menu)")]
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private MenuCamera menuCamera;
        [SerializeField] private CctvFeeds cctv;
        [SerializeField] private LightPulse alarmLight;

        [Header("Art")]
        [SerializeField] private Texture2D titleTexture;
        [SerializeField] private Texture2D noiseTexture;
        [SerializeField] private EvidenceData[] evidence = new EvidenceData[0];

        [Header("Sound")]
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;
        [SerializeField] private AudioClip bootBlip, moveSound, selectSound, glitchSound, alarmSound, titleHit;

        /// <summary>The full intro plays once per launch; coming back from the game shows the menu straight away.</summary>
        private static bool introSeen;

        // Unity's "Enter Play Mode Options" can keep static values between Play presses in the editor.
        // Reset them, so every Play (and every game launch) starts with the full boot + intro again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => introSeen = false;

        private static readonly Color Cyan = new Color(0.153f, 0.784f, 0.91f);
        private static readonly Color Red = new Color(0.847f, 0.235f, 0.27f);
        private static readonly Color White = new Color(0.92f, 0.95f, 0.98f);
        private static readonly Color Dim = new Color(0.55f, 0.63f, 0.7f);
        private static readonly Color PanelBg = new Color(0.03f, 0.06f, 0.1f, 0.93f);

        private AudioSource musicSource, sfx;
        private RectTransform canvasRect;
        private bool introRunning, busy;
        private float introStarted;

        // intro
        private Image black, flash;
        private RawImage noise;
        private Text bootText, breachText, caseText, skipHint;
        private RectTransform bootBar;
        private readonly List<Image> tears = new List<Image>();

        // menu
        private CanvasGroup menuGroup, titleGroup;
        private RawImage title, titleRed, titleCyan;
        private Text tagline;
        private RectTransform titleRect;
        private readonly List<Row> mainRows = new List<Row>();
        private int mainIndex;
        private RectTransform mainHighlight;

        // sub panels
        private GameObject panel;
        private readonly List<Row> panelRows = new List<Row>();
        private int panelIndex;
        private RectTransform panelHighlight;
        private Text archiveDetail;
        private Action onPanelBack;

        private class Row
        {
            public RectTransform rect;
            public Text label, number, value;
            public Func<bool> enabled = () => true;
            public Action submit;
            public Action<int> adjust;   // settings: -1 / +1
            public Action selected;      // archive: show details
            public CanvasGroup group;
        }

        // ================================================================== Unity

        private void Awake()
        {
            TouchControls.Suppressed = true; // the menu is tapped directly
            Time.timeScale = 1f;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = 0f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            BuildUi();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            StartCoroutine(introSeen ? QuickIntro() : Intro());
            StartCoroutine(IdleGlitches());
        }

        private void OnDestroy() => TouchControls.Suppressed = false;

        private void Update()
        {
            if (musicSource.isPlaying && !introRunning && !busy)
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, musicVolume * GameSettings.MusicVolume, Time.unscaledDeltaTime * 0.5f);
            if (input == null || busy) return;

            if (introRunning)
            {
                if (Time.unscaledTime - introStarted > 0.5f && input.AnyPressedThisFrame) SkipIntro();
                return;
            }

            bool up = input.UIUpPressedThisFrame, down = input.UIDownPressedThisFrame;
            bool submit = input.UISubmitPressedThisFrame, back = input.UIBackPressedThisFrame || input.PausePressedThisFrame;
            bool left = input.UILeftPressedThisFrame, right = input.UIRightPressedThisFrame;

            if (panel != null)
            {
                if (up) MovePanel(-1);
                if (down) MovePanel(1);
                if (left || right)
                {
                    Row r = panelRows.Count > 0 ? panelRows[panelIndex] : null;
                    if (r != null && r.adjust != null) { r.adjust(right ? 1 : -1); Play(moveSound); }
                }
                if (submit && panelRows.Count > 0 && panelRows[panelIndex].enabled()) panelRows[panelIndex].submit?.Invoke();
                if (back) ClosePanel();
                return;
            }

            if (up) MoveMain(-1);
            if (down) MoveMain(1);
            if (submit) ActivateMain(mainIndex);
        }

        // ================================================================== Intro

        private IEnumerator Intro()
        {
            introRunning = true;
            introStarted = Time.unscaledTime;
            HideMenuNow();
            black.color = Color.black;
            if (menuCamera != null) menuCamera.Cut(menuCamera.shotCctv);
            StartCoroutine(ShowSkipHint());

            // 01 System boot
            string[] lines =
            {
                "CYBERTRACE SECURE OS  v4.7",
                "[ OK ]  Kernel signature verified",
                "[ OK ]  Mounting encrypted evidence vault",
                "[ OK ]  Linking HQ surveillance grid",
                "[ .. ]  Security clearance verification",
                "        CLEARANCE LEVEL 5  \u2014  GRANTED",
                "",
                "INITIALIZING CYBERTRACE SYSTEM...",
            };
            bootText.gameObject.SetActive(true);
            bootText.text = "";
            yield return Wait(0.4f);
            foreach (string line in lines)
            {
                bootText.text += line + "\n";
                if (line.Length > 0) Play(bootBlip, 0.6f);
                yield return Wait(line.Length == 0 ? 0.1f : 0.27f);
            }
            bootBar.parent.gameObject.SetActive(true);
            for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                bootBar.anchorMax = new Vector2(Mathf.SmoothStep(0f, 1f, t / 0.7f), 1f);
                yield return null;
            }
            yield return Wait(0.25f);

            // 02 The incident: live CCTV, one camera glitches, breach alert
            bootText.gameObject.SetActive(false);
            bootBar.parent.gameObject.SetActive(false);
            StartMusic();
            StartCoroutine(FadeMusic(musicVolume * GameSettings.MusicVolume * 0.8f, 2.5f));
            if (cctv != null) cctv.switchSeconds = 0.6f;
            StartCoroutine(FadeGraphic(black, 1f, 0f, 0.8f));
            if (menuCamera != null) menuCamera.Dolly(0.35f, 4.6f);
            yield return Wait(2.0f);
            if (cctv != null) { cctv.switchSeconds = 999f; cctv.Glitch(1, 1.6f); }
            Play(glitchSound, 0.8f);
            yield return Wait(0.55f);
            if (alarmLight != null) alarmLight.Boost(3.5f);
            Play(alarmSound, 0.9f);
            breachText.gameObject.SetActive(true);
            StartCoroutine(Jitter(breachText.rectTransform, 1.6f, 6f));
            for (int i = 0; i < 3; i++)
            {
                yield return FadeGraphic(flash, 0f, 0.35f, 0.12f);
                yield return FadeGraphic(flash, 0.35f, 0f, 0.4f);
            }

            // 03 Evidence reveal: the case file on the desk
            yield return GlitchBurst(0.22f);
            breachText.gameObject.SetActive(false);
            if (menuCamera != null) { menuCamera.Cut(menuCamera.shotDesk); menuCamera.Dolly(0.25f, 4.5f); }
            if (cctv != null) cctv.switchSeconds = 6f;
            caseText.gameObject.SetActive(true);
            caseText.text = "";
            const string caseLine = "CASE FILE 001  \u2014  CLASSIFIED";
            foreach (char c in caseLine)
            {
                caseText.text += c;
                if (c != ' ') Play(bootBlip, 0.25f);
                yield return Wait(0.05f);
            }
            yield return Wait(1.9f);

            // 04 Title reveal: glitch, the sound cuts, then the title hits
            caseText.gameObject.SetActive(false);
            Play(titleHit);                              // 1.2 s riser, then the hit
            yield return GlitchBurst(0.3f);
            if (menuCamera != null) menuCamera.MoveTo(menuCamera.shotMenu, 3.2f);
            musicSource.volume = 0f;                      // audio cut
            yield return Wait(0.85f);
            yield return TitleIn(true);
            yield return MenuIn();

            introSeen = true;
            introRunning = false;
            skipHint.gameObject.SetActive(false);
        }

        /// <summary>Coming back from the game: short fade and glitch title.</summary>
        private IEnumerator QuickIntro()
        {
            introRunning = true;
            introStarted = Time.unscaledTime;
            HideMenuNow();
            black.color = Color.black;
            if (menuCamera != null) menuCamera.Cut(menuCamera.shotMenu);
            StartMusic();
            StartCoroutine(FadeMusic(musicVolume * GameSettings.MusicVolume, 2f));
            yield return FadeGraphic(black, 1f, 0f, 0.8f);
            yield return TitleIn(false);
            yield return MenuIn();
            introRunning = false;
        }

        private void SkipIntro()
        {
            StopAllCoroutines();
            introRunning = false;
            introSeen = true;
            black.color = Color.clear;
            flash.color = Color.clear;
            noise.color = Color.clear;
            foreach (Image t in tears) t.enabled = false;
            bootText.gameObject.SetActive(false);
            bootBar.parent.gameObject.SetActive(false);
            breachText.gameObject.SetActive(false);
            caseText.gameObject.SetActive(false);
            skipHint.gameObject.SetActive(false);
            if (menuCamera != null) menuCamera.Cut(menuCamera.shotMenu);
            if (cctv != null) cctv.switchSeconds = 6f;
            if (sfx.isPlaying) sfx.Stop();
            StartMusic();
            titleGroup.alpha = 1f;
            SetTitleSplit(0f, 0f);
            tagline.color = White;
            menuGroup.alpha = 1f;
            menuGroup.interactable = menuGroup.blocksRaycasts = true;
            foreach (Row r in mainRows) { r.group.alpha = r.enabled() ? 1f : 0.35f; r.rect.anchoredPosition = new Vector2(0f, r.rect.anchoredPosition.y); }
            RefreshMain();
            StartCoroutine(IdleGlitches());
        }

        private IEnumerator ShowSkipHint()
        {
            yield return Wait(0.8f);
            skipHint.gameObject.SetActive(true);
        }

        private IEnumerator TitleIn(bool withHit)
        {
            Play(glitchSound, withHit ? 0.7f : 0.4f);
            if (withHit) musicSource.volume = musicVolume * GameSettings.MusicVolume * 0.5f;
            titleGroup.alpha = 1f;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                float strength = 1f - t / 0.8f;
                SetTitleSplit(strength * 22f, strength * 16f);
                title.color = new Color(1f, 1f, 1f, UnityEngine.Random.value < 0.25f * strength ? 0.2f : 1f);
                yield return null;
            }
            SetTitleSplit(0f, 0f);
            title.color = Color.white;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                tagline.color = new Color(White.r, White.g, White.b, t / 0.6f);
                yield return null;
            }
            tagline.color = White;
        }

        private IEnumerator MenuIn()
        {
            menuGroup.alpha = 1f;
            menuGroup.interactable = menuGroup.blocksRaycasts = true;
            RefreshMain();
            for (int i = 0; i < mainRows.Count; i++)
                StartCoroutine(SlideIn(mainRows[i], i * 0.07f));
            yield return Wait(mainRows.Count * 0.07f + 0.35f);
        }

        private IEnumerator SlideIn(Row r, float delay)
        {
            yield return Wait(delay);
            float target = r.enabled() ? 1f : 0.35f;
            Vector2 p = r.rect.anchoredPosition;
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                r.rect.anchoredPosition = new Vector2(Mathf.Lerp(-80f, 0f, k), p.y);
                r.group.alpha = k * target;
                yield return null;
            }
            r.rect.anchoredPosition = new Vector2(0f, p.y);
            r.group.alpha = target;
        }

        private void HideMenuNow()
        {
            titleGroup.alpha = 0f;
            tagline.color = Color.clear;
            menuGroup.alpha = 0f;
            menuGroup.interactable = menuGroup.blocksRaycasts = false;
            foreach (Row r in mainRows) r.group.alpha = 0f;
        }

        private IEnumerator FadeMusic(float to, float seconds)
        {
            float from = musicSource.volume;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                musicSource.volume = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            musicSource.volume = to;
        }

        private void StartMusic()
        {
            if (music == null) return;
            if (!musicSource.isPlaying) musicSource.Play();
        }

        /// <summary>Every few seconds the title glitches for a moment (subtle).</summary>
        private IEnumerator IdleGlitches()
        {
            while (true)
            {
                yield return Wait(UnityEngine.Random.Range(6f, 11f));
                if (introRunning || busy || titleGroup.alpha < 1f) continue;
                for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
                {
                    SetTitleSplit(UnityEngine.Random.Range(4f, 12f), UnityEngine.Random.Range(-6f, 6f));
                    yield return null;
                }
                SetTitleSplit(0f, 0f);
            }
        }

        /// <summary>Red and cyan copies of the title pulled apart (chromatic glitch). 0 = clean.</summary>
        private void SetTitleSplit(float split, float jitter)
        {
            titleRed.rectTransform.anchoredPosition = new Vector2(-split + UnityEngine.Random.Range(-jitter, jitter), 0f);
            titleCyan.rectTransform.anchoredPosition = new Vector2(split + UnityEngine.Random.Range(-jitter, jitter), 0f);
            title.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-jitter, jitter) * 0.5f, 0f);
            float a = split > 0.5f ? 0.55f : 0f;
            titleRed.color = new Color(Red.r, Red.g, Red.b, a);
            titleCyan.color = new Color(Cyan.r, Cyan.g, Cyan.b, a);
        }

        /// <summary>Full-screen static + tearing lines.</summary>
        private IEnumerator GlitchBurst(float seconds)
        {
            Play(glitchSound, 0.6f);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                noise.color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.25f, 0.6f));
                noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 3f, UnityEngine.Random.Range(0.3f, 2f));
                foreach (Image tear in tears)
                {
                    tear.enabled = UnityEngine.Random.value < 0.6f;
                    tear.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-300f, 300f), UnityEngine.Random.Range(-500f, 500f));
                    tear.rectTransform.sizeDelta = new Vector2(UnityEngine.Random.Range(600f, 2200f), UnityEngine.Random.Range(2f, 14f));
                }
                yield return null;
            }
            noise.color = Color.clear;
            foreach (Image tear in tears) tear.enabled = false;
        }

        private IEnumerator Jitter(RectTransform rect, float seconds, float amount)
        {
            Vector2 home = rect.anchoredPosition;
            for (float t = 0f; t < seconds && rect.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime)
            {
                rect.anchoredPosition = home + (UnityEngine.Random.value < 0.3f ? UnityEngine.Random.insideUnitCircle * amount : Vector2.zero);
                yield return null;
            }
            rect.anchoredPosition = home;
        }

        private static IEnumerator FadeGraphic(Graphic g, float from, float to, float seconds)
        {
            Color c = g.color;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                c.a = Mathf.Lerp(from, to, t / seconds);
                g.color = c;
                yield return null;
            }
            c.a = to;
            g.color = c;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null) sfx.PlayOneShot(clip, volume);
        }

        // ================================================================== Main menu actions

        private void ActivateMain(int index)
        {
            if (index < 0 || index >= mainRows.Count || !mainRows[index].enabled()) return;
            mainIndex = index;
            RefreshMain();
            Play(selectSound);
            mainRows[index].submit?.Invoke();
        }

        private void NewInvestigation()
        {
            if (SaveSystem.HasSave)
            {
                OpenPanel("NEW INVESTIGATION", null);
                PanelText("Start the investigation from the beginning?\nYour saved progress will be replaced.", 30, 120f);
                PanelRow("YES, START OVER", () => { SaveSystem.Delete(); StartGame(1, false); });
                PanelRow("CANCEL", ClosePanel);
                return;
            }
            StartGame(1, false);
        }

        private void ContinueGame()
        {
            SaveData save = SaveSystem.Load();
            if (save == null) return;
            StartGame(save.chapter, true);
        }

        /// <summary>Loads the scene of this chapter behind the case-file loading screen.</summary>
        private void StartGame(int chapter, bool fromSave)
        {
            if (busy) return;
            busy = true;
            StoryFlags.Load(null);
            ChapterSequencer.ContinueFromSave = fromSave;
            ChapterSequencer.RequestedChapter = fromSave ? 0 : chapter; // also beats a Test Start Chapter left in the scene
            StartCoroutine(FadeOutMusicAndLoad(GameScenes.ForChapter(chapter), GameScenes.ChapterName(chapter)));
        }

        private IEnumerator FadeOutMusicAndLoad(string scene, string caption)
        {
            if (panel != null) Destroy(panel);
            LoadingScreen.Load(scene, caption);
            float from = musicSource.volume;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                musicSource.volume = Mathf.Lerp(from, 0f, t / 0.5f);
                yield return null;
            }
            musicSource.volume = 0f;
        }

        private void ChapterSelect()
        {
            int unlocked = Application.isEditor || Debug.isDebugBuild ? 6 : Mathf.Clamp(SaveSystem.MaxChapterReached, 1, 6);
            OpenPanel("CHAPTER SELECT", null);
            for (int c = 1; c <= 6; c++)
            {
                int chapter = c;
                bool open = chapter <= unlocked;
                Row r = PanelRow(GameScenes.ChapterName(chapter), () => StartGame(chapter, false), open ? "" : "LOCKED");
                r.enabled = () => open;
            }
            PanelRow("BACK", ClosePanel);
        }

        private void EvidenceArchive()
        {
            HashSet<string> found = SaveSystem.ArchiveIds;
            EvidenceData[] all = evidence.Where(e => e != null).OrderBy(e => e.id).ToArray();
            int count = all.Count(e => found.Contains(e.id));
            OpenPanel("EVIDENCE ARCHIVE", $"RECOVERED  {count} / {all.Length}");

            // Details box on the right of the list.
            Image box = UIFactory.CreatePanel("Detail", panel.transform, new Color(1f, 1f, 1f, 0.04f));
            UIFactory.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(470f, 560f), new Vector2(560f, -130f));
            archiveDetail = UIFactory.CreateText("Text", box.transform, "", 26, TextAnchor.UpperLeft, White);
            archiveDetail.font = MenuFonts.Heading;
            archiveDetail.supportRichText = true;
            UIFactory.Stretch(archiveDetail.rectTransform, 24f, 20f);

            foreach (EvidenceData e in all)
            {
                EvidenceData item = e;
                bool has = found.Contains(e.id);
                Row r = PanelRow(has ? e.id + "   " + e.title.ToUpperInvariant() : e.id + "   \u2014 ENCRYPTED \u2014", null, "", 24, 500f, 40f);
                if (!has) r.label.color = Dim;
                r.selected = () => archiveDetail.text = has
                    ? $"<b><color=#27C8E8>{item.id}</color>  {item.title}</b>\n<size=20><color=#8FA0B0>CHAPTER {item.chapter}   \u2022   {item.foundIn}</color></size>\n\n{item.summary}"
                    : $"<b><color=#27C8E8>{item.id}</color>  ENCRYPTED</b>\n\nThis evidence has not been recovered yet.";
            }
            if (all.Length == 0) PanelText("No evidence files found.", 26, 60f);
            PanelRow("BACK", ClosePanel, "", 24, 500f, 40f);
            SelectPanel(0);
        }

        private void Settings()
        {
            OpenPanel("SETTINGS", null);
            SettingRow("MASTER VOLUME", () => Percent(GameSettings.MasterVolume), d => GameSettings.MasterVolume += d * 0.1f);
            SettingRow("MUSIC VOLUME", () => Percent(GameSettings.MusicVolume), d => GameSettings.MusicVolume += d * 0.1f);
            SettingRow("LOOK SENSITIVITY", () => GameSettings.LookSensitivity.ToString("0.0") + "x", d => GameSettings.LookSensitivity += d * 0.1f);
            SettingRow("INVERT LOOK", () => GameSettings.InvertY ? "ON" : "OFF", d => GameSettings.InvertY = !GameSettings.InvertY);
            PanelRow("BACK", ClosePanel);
            onPanelBack = GameSettings.SaveNow;
        }

        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

        private void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================== Main list

        private void MoveMain(int dir)
        {
            for (int step = 0; step < mainRows.Count; step++)
            {
                mainIndex = (mainIndex + dir + mainRows.Count) % mainRows.Count;
                if (mainRows[mainIndex].enabled()) break;
            }
            Play(moveSound, 0.7f);
            RefreshMain();
        }

        private void SelectMain(int index)
        {
            if (busy || introRunning || panel != null || index == mainIndex || !mainRows[index].enabled()) return;
            mainIndex = index;
            Play(moveSound, 0.5f);
            RefreshMain();
        }

        private void RefreshMain()
        {
            if (!mainRows[mainIndex].enabled()) MoveMainToFirstEnabled();
            for (int i = 0; i < mainRows.Count; i++)
            {
                Row r = mainRows[i];
                bool on = i == mainIndex;
                r.label.color = on ? Color.white : new Color(White.r, White.g, White.b, 0.85f);
                r.number.color = on ? Cyan : new Color(Cyan.r, Cyan.g, Cyan.b, 0.75f);
            }
            mainHighlight.anchoredPosition = new Vector2(0f, mainRows[mainIndex].rect.anchoredPosition.y);
        }

        private void MoveMainToFirstEnabled()
        {
            for (int i = 0; i < mainRows.Count; i++) if (mainRows[i].enabled()) { mainIndex = i; return; }
        }

        // ================================================================== Panels

        private void OpenPanel(string heading, string subheading)
        {
            if (panel != null) Destroy(panel);
            panelRows.Clear();
            panelIndex = 0;
            onPanelBack = null;
            menuGroup.interactable = false;
            menuGroup.alpha = 0.45f;

            Image bg = UIFactory.CreatePanel("Panel_" + heading, canvasRect, PanelBg);
            panel = bg.gameObject;
            UIFactory.Place(bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(1080f, 820f), new Vector2(-90f, -20f));
            Image top = UIFactory.CreatePanel("TopLine", panel.transform, Cyan);
            UIFactory.Place(top.rectTransform, new Vector2(0.5f, 1f), new Vector2(1080f, 3f), Vector2.zero);

            Text h = UIFactory.CreateText("Heading", panel.transform, heading, 46, TextAnchor.UpperLeft, White);
            h.font = MenuFonts.HeadingBold;
            UIFactory.Place(h.rectTransform, new Vector2(0f, 1f), new Vector2(700f, 60f), new Vector2(50f, -36f));
            if (!string.IsNullOrEmpty(subheading))
            {
                Text s = UIFactory.CreateText("Sub", panel.transform, subheading, 24, TextAnchor.UpperRight, Cyan);
                s.font = MenuFonts.Mono;
                UIFactory.Place(s.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 40f), new Vector2(-50f, -50f));
            }

            panelHighlight = Frame("Highlight", panel.transform);
            panelHighlight.anchorMin = panelHighlight.anchorMax = panelHighlight.pivot = new Vector2(0f, 1f);
            Play(selectSound, 0.6f);
        }

        private float NextPanelY()
        {
            float y = -130f;
            foreach (Transform child in panel.transform)
                if (child.name.StartsWith("Row") || child.name.StartsWith("Info"))
                {
                    var rt = (RectTransform)child;
                    float gap = rt.sizeDelta.y < 45f ? 4f : 10f; // tight list for the evidence archive
                    y = Mathf.Min(y, rt.anchoredPosition.y - rt.sizeDelta.y - gap);
                }
            return y;
        }

        private void PanelText(string text, int size, float height)
        {
            Text t = UIFactory.CreateText("Info", panel.transform, text, size, TextAnchor.UpperLeft, White);
            t.font = MenuFonts.Heading;
            UIFactory.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(980f, height), new Vector2(50f, NextPanelY()));
        }

        private Row PanelRow(string label, Action submit, string value = "", int size = 30, float width = 980f, float height = 58f)
        {
            float y = NextPanelY();
            Row r = MakeRow(panel.transform, "Row" + panelRows.Count, label, null, size, width, height);
            r.rect.anchorMin = r.rect.anchorMax = r.rect.pivot = new Vector2(0f, 1f);
            r.rect.anchoredPosition = new Vector2(50f, y);
            r.submit = submit;
            if (!string.IsNullOrEmpty(value))
            {
                r.value = UIFactory.CreateText("Value", r.rect, value, size - 4, TextAnchor.MiddleRight, Dim);
                r.value.font = MenuFonts.Mono;
                UIFactory.Stretch(r.value.rectTransform, 20f, 0f);
            }
            int index = panelRows.Count;
            panelRows.Add(r);
            Hook(r.rect.gameObject, () => SelectPanel(index), () =>
            {
                SelectPanel(index);
                if (r.enabled() && r.submit != null) { Play(selectSound); r.submit(); }
            });
            if (panelRows.Count == 1) SelectPanel(0);
            return r;
        }

        private void SettingRow(string label, Func<string> value, Action<int> change)
        {
            Row r = PanelRow(label, null, " ");
            r.value.text = value();
            r.adjust = d => { change(d); r.value.text = value(); if (label == "MUSIC VOLUME") musicSource.volume = musicVolume * GameSettings.MusicVolume; };
            r.submit = () => r.adjust(1);
            r.value.rectTransform.offsetMax = new Vector2(-90f, 0f);
            // < and > buttons for mouse and touch
            for (int i = 0; i < 2; i++)
            {
                int dir = i == 0 ? -1 : 1;
                Button b = UIFactory.CreateButton(i == 0 ? "Less" : "More", r.rect, i == 0 ? "\u2039" : "\u203A", 40, new Color(1f, 1f, 1f, 0.06f), Cyan);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
                UIFactory.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(50f, 46f), new Vector2(i == 0 ? -300f : -20f, 0f));
                b.onClick.AddListener(() => { r.adjust(dir); Play(moveSound); });
            }
        }

        private void MovePanel(int dir)
        {
            if (panelRows.Count == 0) return;
            int i = panelIndex;
            for (int step = 0; step < panelRows.Count; step++)
            {
                i = (i + dir + panelRows.Count) % panelRows.Count;
                if (panelRows[i].enabled() || panelRows[i].selected != null) break;
            }
            Play(moveSound, 0.7f);
            SelectPanel(i);
        }

        private void SelectPanel(int index)
        {
            if (index < 0 || index >= panelRows.Count) return;
            panelIndex = index;
            Row r = panelRows[index];
            panelHighlight.anchoredPosition = r.rect.anchoredPosition;
            panelHighlight.sizeDelta = r.rect.sizeDelta;
            for (int i = 0; i < panelRows.Count; i++)
                panelRows[i].group.alpha = panelRows[i].enabled() ? 1f : 0.4f;
            r.selected?.Invoke();
        }

        private void ClosePanel()
        {
            if (panel == null) return;
            onPanelBack?.Invoke();
            Destroy(panel);
            panel = null;
            panelRows.Clear();
            menuGroup.interactable = true;
            menuGroup.alpha = 1f;
            Play(moveSound);
        }

        // ================================================================== Building the UI

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("MenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // size from the screen height: wide phones just get more room at the sides
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasRect = (RectTransform)canvasGo.transform;

            BuildMenu();
            BuildIntroLayer();
        }

        private void BuildMenu()
        {
            // Dark gradient on the left so the menu reads over the room.
            RawImage shade = CreateRaw("LeftShade", canvasRect, GradientTexture());
            shade.color = new Color(0.02f, 0.035f, 0.06f, 1f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0f, 1f);
            shade.rectTransform.pivot = new Vector2(0f, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(1250f, 0f);
            shade.rectTransform.anchoredPosition = Vector2.zero;

            // Title (three copies for the chromatic glitch).
            GameObject tg = new GameObject("Title", typeof(RectTransform));
            tg.transform.SetParent(canvasRect, false);
            titleGroup = tg.AddComponent<CanvasGroup>();
            titleGroup.blocksRaycasts = false;
            titleRect = (RectTransform)tg.transform;
            float tw = 860f, th = titleTexture != null ? tw * titleTexture.height / titleTexture.width : 330f;
            UIFactory.Place(titleRect, new Vector2(0f, 1f), new Vector2(tw, th), new Vector2(80f, -70f));
            titleRed = CreateRaw("Red", titleRect, titleTexture);
            titleCyan = CreateRaw("Cyan", titleRect, titleTexture);
            title = CreateRaw("Main", titleRect, titleTexture);
            foreach (RawImage r in new[] { titleRed, titleCyan, title }) UIFactory.Stretch(r.rectTransform);
            SetTitleSplit(0f, 0f);

            tagline = UIFactory.CreateText("Tagline", canvasRect, Spaced("EVERY SYSTEM HAS A ") + "<color=#D83C45>" + Spaced("WEAKNESS.") + "</color>",
                                           30, TextAnchor.UpperLeft, White);
            tagline.font = MenuFonts.Heading;
            tagline.supportRichText = true;
            tagline.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Place(tagline.rectTransform, new Vector2(0f, 1f), new Vector2(900f, 44f), new Vector2(118f, -70f - th - 6f));

            // Menu list
            GameObject mg = new GameObject("Menu", typeof(RectTransform));
            mg.transform.SetParent(canvasRect, false);
            menuGroup = mg.AddComponent<CanvasGroup>();
            RectTransform list = (RectTransform)mg.transform;
            UIFactory.Place(list, new Vector2(0f, 1f), new Vector2(560f, 440f), new Vector2(110f, -70f - th - 90f));

            Image rail = UIFactory.CreatePanel("Rail", list, new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f));
            UIFactory.Place(rail.rectTransform, new Vector2(0f, 1f), new Vector2(3f, 6 * 66f), new Vector2(-14f, 0f));

            mainHighlight = Frame("Highlight", list);
            mainHighlight.anchorMin = mainHighlight.anchorMax = mainHighlight.pivot = new Vector2(0f, 1f);
            mainHighlight.sizeDelta = new Vector2(560f, 62f);
            Text arrow = UIFactory.CreateText("Arrow", mainHighlight, "\u203A", 48, TextAnchor.MiddleRight, Cyan);
            arrow.font = MenuFonts.HeadingBold;
            UIFactory.Stretch(arrow.rectTransform, 18f, 0f);

            string[] names = { "NEW INVESTIGATION", "CONTINUE", "CHAPTER SELECT", "EVIDENCE ARCHIVE", "SETTINGS", "EXIT" };
            Action[] actions = { NewInvestigation, ContinueGame, ChapterSelect, EvidenceArchive, Settings, ExitGame };
            for (int i = 0; i < names.Length; i++)
            {
                Row r = MakeRow(list, "Item" + (i + 1), names[i], (i + 1).ToString("00"), 34, 560f, 62f);
                r.rect.anchorMin = r.rect.anchorMax = r.rect.pivot = new Vector2(0f, 1f);
                r.rect.anchoredPosition = new Vector2(0f, -i * 66f);
                r.submit = actions[i];
                if (i == 1) r.enabled = () => SaveSystem.HasSave;
                Image line = UIFactory.CreatePanel("Line", r.rect, new Color(1f, 1f, 1f, 0.1f));
                UIFactory.Place(line.rectTransform, new Vector2(0f, 0f), new Vector2(540f, 1f), new Vector2(20f, 0f));
                int index = i;
                Hook(r.rect.gameObject, () => SelectMain(index), () => { if (!introRunning && !busy && panel == null) ActivateMain(index); });
                mainRows.Add(r);
            }
            mainIndex = SaveSystem.HasSave ? 1 : 0; // Continue first when there is a save

            bool touch = Application.isMobilePlatform;
            Text hint = UIFactory.CreateText("Hint", canvasRect, touch ? "TAP TO SELECT" : "[ENTER]  SELECT        [ESC]  BACK", 22, TextAnchor.LowerLeft, Dim);
            hint.font = MenuFonts.Mono;
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(700f, 40f), new Vector2(80f, 50f));
            hint.transform.SetParent(list.parent, true);

            Text footer = UIFactory.CreateText("Footer", canvasRect, "\u2014\u2014\u2014    " + Spaced("A CYBER MURDER MYSTERY") + "    \u2014\u2014\u2014", 22, TextAnchor.LowerRight, Dim);
            footer.font = MenuFonts.Heading;
            footer.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Place(footer.rectTransform, new Vector2(1f, 0f), new Vector2(900f, 40f), new Vector2(-70f, 48f));
        }

        private void BuildIntroLayer()
        {
            noise = CreateRaw("Noise", canvasRect, noiseTexture);
            UIFactory.Stretch(noise.rectTransform);
            noise.color = Color.clear;
            noise.raycastTarget = false;
            for (int i = 0; i < 6; i++)
            {
                Image tear = UIFactory.CreatePanel("Tear", canvasRect, i % 2 == 0 ? new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f) : new Color(Red.r, Red.g, Red.b, 0.5f));
                tear.raycastTarget = false;
                tear.enabled = false;
                tears.Add(tear);
            }

            flash = UIFactory.CreatePanel("BreachFlash", canvasRect, new Color(Red.r * 0.6f, 0f, 0f, 0f));
            UIFactory.Stretch(flash.rectTransform);
            flash.raycastTarget = false;

            breachText = UIFactory.CreateText("Breach", canvasRect, "///  SECURITY BREACH DETECTED  ///", 84, TextAnchor.MiddleCenter, Red);
            breachText.font = MenuFonts.HeadingBold;
            breachText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Place(breachText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1700f, 140f), new Vector2(0f, 0f));
            AddShadow(breachText);
            breachText.gameObject.SetActive(false);

            caseText = UIFactory.CreateText("Case", canvasRect, "", 48, TextAnchor.MiddleCenter, White);
            caseText.font = MenuFonts.Mono;
            caseText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Place(caseText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1600f, 80f), new Vector2(0f, 150f));
            AddShadow(caseText);
            caseText.gameObject.SetActive(false);

            black = UIFactory.CreatePanel("Black", canvasRect, Color.black);
            UIFactory.Stretch(black.rectTransform);
            black.raycastTarget = false;

            bootText = UIFactory.CreateText("Boot", canvasRect, "", 30, TextAnchor.UpperLeft, new Color(0.55f, 0.95f, 0.85f));
            bootText.font = MenuFonts.Mono;
            UIFactory.Place(bootText.rectTransform, new Vector2(0f, 1f), new Vector2(1400f, 500f), new Vector2(160f, -200f));
            bootText.gameObject.SetActive(false);
            Image track = UIFactory.CreatePanel("BootBar", canvasRect, new Color(1f, 1f, 1f, 0.1f));
            UIFactory.Place(track.rectTransform, new Vector2(0f, 1f), new Vector2(700f, 8f), new Vector2(160f, -680f));
            Image fill = UIFactory.CreatePanel("Fill", track.transform, Cyan);
            bootBar = fill.rectTransform;
            bootBar.anchorMin = Vector2.zero;
            bootBar.anchorMax = new Vector2(0f, 1f);
            bootBar.offsetMin = bootBar.offsetMax = Vector2.zero;
            track.gameObject.SetActive(false);

            skipHint = UIFactory.CreateText("Skip", canvasRect, Application.isMobilePlatform ? "TAP TO SKIP" : "PRESS ANY KEY TO SKIP", 22, TextAnchor.LowerRight,
                                            new Color(1f, 1f, 1f, 0.45f));
            skipHint.font = MenuFonts.Mono;
            UIFactory.Place(skipHint.rectTransform, new Vector2(1f, 0f), new Vector2(500f, 40f), new Vector2(-60f, 40f));
            skipHint.gameObject.SetActive(false);
        }

        private Row MakeRow(Transform parent, string name, string label, string number, int size, float width, float height)
        {
            Image hit = UIFactory.CreatePanel(name, parent, new Color(0f, 0f, 0f, 0.001f)); // invisible, catches clicks/taps
            var r = new Row { rect = hit.rectTransform };
            r.rect.sizeDelta = new Vector2(width, height);
            r.group = hit.gameObject.AddComponent<CanvasGroup>();
            float textLeft = 20f;
            if (number != null)
            {
                r.number = UIFactory.CreateText("Number", r.rect, number, size, TextAnchor.MiddleLeft, Cyan);
                r.number.font = MenuFonts.HeadingBold;
                UIFactory.Stretch(r.number.rectTransform, 20f, 0f);
                textLeft = 92f;
            }
            r.label = UIFactory.CreateText("Label", r.rect, label, size, TextAnchor.MiddleLeft, White);
            r.label.font = MenuFonts.HeadingBold;
            r.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Stretch(r.label.rectTransform);
            r.label.rectTransform.offsetMin = new Vector2(textLeft, 0f);
            return r;
        }

        /// <summary>Selected-item frame: translucent cyan with a bright border (like the concept image).</summary>
        private static RectTransform Frame(string name, Transform parent)
        {
            Image fill = UIFactory.CreatePanel(name, parent, new Color(Cyan.r, Cyan.g, Cyan.b, 0.12f));
            fill.raycastTarget = false;
            RectTransform rt = fill.rectTransform;
            Vector2[] mins = { new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) };
            Vector2[] maxs = { new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(1, 1) };
            for (int i = 0; i < 4; i++)
            {
                Image edge = UIFactory.CreatePanel("Edge", rt, Cyan);
                edge.raycastTarget = false;
                edge.rectTransform.anchorMin = mins[i];
                edge.rectTransform.anchorMax = maxs[i];
                edge.rectTransform.sizeDelta = i < 2 ? new Vector2(0f, 2f) : new Vector2(2f, 0f);
                edge.rectTransform.anchoredPosition = Vector2.zero;
            }
            return rt;
        }

        /// <summary>Hover selects (mouse), click / tap activates.</summary>
        private static void Hook(GameObject go, Action onEnter, Action onClick)
        {
            EventTrigger trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter());
            trigger.triggers.Add(enter);
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => onClick());
            trigger.triggers.Add(click);
        }

        private static RawImage CreateRaw(string name, Transform parent, Texture texture)
        {
            RawImage img = UIFactory.CreateRect(name, parent).gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.raycastTarget = false;
            return img;
        }

        private static void AddShadow(Text t)
        {
            Shadow s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.8f);
            s.effectDistance = new Vector2(3f, -3f);
        }

        /// <summary>"ABC" -> "A B C" (legacy Text has no letter spacing).</summary>
        private static string Spaced(string s) => string.Join(" ", s.ToCharArray().Select(c => c == ' ' ? " " : c.ToString()));

        private static Texture2D GradientTexture()
        {
            var tex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float k = x / 255f;
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Lerp(0.88f, 0f, Mathf.SmoothStep(0f, 1f, k))));
            }
            tex.Apply();
            return tex;
        }
    }
}
