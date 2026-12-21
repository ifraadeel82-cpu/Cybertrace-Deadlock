using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cybertrace.Controls;
using Cybertrace.Gameplay;
using Cybertrace.Menu;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Build Main Menu: makes Assets/Scenes/MainMenu.unity (first scene of the game) from the concept image:
    /// a dark investigation room (CCTV wall, evidence board, desk with case file, photos, laptop and lamp, city window,
    /// server cabinet, red security light), slow cinematic camera, intro cinematic and the menu (MainMenuController).
    /// The CCTV pictures are real stills from the Headquarters scene's security cameras.
    /// </summary>
    public static partial class PolishTool
    {
        public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string MenuArt = "Assets/Art/Menu";
        private const string MenuAudio = "Assets/Audio/Menu";
        private const string MenuProfilePath = "Assets/Settings/PP_MainMenu.asset";

        // Headquarters cameras used for the menu's CCTV wall (index into CctvCams) - same order as CctvOverlay_1..6.
        private static readonly int[] MenuFeedCams = { 0, 3, 4, 5, 8, 11 };

        [MenuItem("CYBERTRACE/Build Main Menu (Intro + Menu)", priority = 2)]
        public static void BuildMainMenu()
        {
            if (Application.isPlaying) { EditorUtility.DisplayDialog("CYBERTRACE", "Stop Play mode first.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var report = new StringBuilder();

            SetUpMenuImports(report);
            List<Texture2D> feeds = CaptureCctvStills(report);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform root = new GameObject("MainMenu_Room").transform;

            RoomShell(root);
            GameObject desk = MenuDesk(root, report, out float top);
            DressMenuDesk(root, desk, top, report);
            EvidenceBoard(root);
            CctvFeeds feedsComponent = MenuCctvWall(root, feeds);
            WindowAndCity(root);
            RoomExtras(root, report);
            LightPulse alarm = MenuLights(root);
            DustMotes(root);
            MenuCamera cam = MenuCameraAndShots(root);
            MenuPostProcessing();

            // Input, UI events, menu
            GameObject inputGo = new GameObject("MenuInput");
            PlayerInputHandler input = inputGo.AddComponent<PlayerInputHandler>();
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            GameObject menuGo = new GameObject("MainMenu");
            MainMenuController menu = menuGo.AddComponent<MainMenuController>();
            EditorUtil.SetRef(menu, "input", input);
            EditorUtil.SetRef(menu, "menuCamera", cam);
            EditorUtil.SetRef(menu, "cctv", feedsComponent);
            EditorUtil.SetRef(menu, "alarmLight", alarm);
            EditorUtil.SetRef(menu, "titleTexture", Tex("Title"));
            EditorUtil.SetRef(menu, "noiseTexture", Tex("Noise"));
            EvidenceData[] evidence = AssetDatabase.FindAssets("t:EvidenceData")
                .Select(g => AssetDatabase.LoadAssetAtPath<EvidenceData>(AssetDatabase.GUIDToAssetPath(g))).Where(e => e != null).ToArray();
            EditorUtil.SetRefArray(menu, "evidence", evidence);
            EditorUtil.SetRef(menu, "music", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_tension.ogg"));
            string[,] sounds = { { "bootBlip", "boot_blip" }, { "moveSound", "menu_move" }, { "selectSound", "menu_select" },
                                 { "glitchSound", "glitch" }, { "alarmSound", "breach_alarm" }, { "titleHit", "title_hit" } };
            for (int i = 0; i < sounds.GetLength(0); i++)
                EditorUtil.SetRef(menu, sounds[i, 0], AssetDatabase.LoadAssetAtPath<AudioClip>($"{MenuAudio}/{sounds[i, 1]}.wav"));
            report.AppendLine($"[OK]   Menu: {evidence.Length} evidence files for the Evidence Archive");

            EditorUtil.EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MainMenuScenePath);
            PutMainMenuFirstInBuild();
            report.AppendLine("[OK]   " + MainMenuScenePath + " saved and set as the FIRST scene in Build Settings");

            Debug.Log("CYBERTRACE: main menu built.\n" + report);
            EditorUtility.DisplayDialog("CYBERTRACE",
                "Main menu ready. MainMenu is open: press Play to see the intro and menu.\n\n" + report, "OK");
        }

        /// <summary>MainMenu at index 0 (the game starts there), every other scene keeps its order after it.</summary>
        internal static void PutMainMenuFirstInBuild()
        {
            if (!File.Exists(MainMenuScenePath)) return;
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != MainMenuScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(MainMenuScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ================================================================== Art import

        private static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{MenuArt}/{name}.png");

        private static void SetUpMenuImports(StringBuilder report)
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MenuArt }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                string file = Path.GetFileNameWithoutExtension(path);
                bool ui = file == "Title" || file == "Noise";
                bool repeat = file == "Noise";
                bool changed = false;
                if (ti.alphaIsTransparency != true) { ti.alphaIsTransparency = true; changed = true; }
                if (ui && ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (ui && ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; changed = true; }
                TextureWrapMode wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (ti.wrapMode != wrap) { ti.wrapMode = wrap; changed = true; }
                if (file == "Skyline" && ti.maxTextureSize < 4096) { ti.maxTextureSize = 4096; changed = true; }
                if (ti.anisoLevel < 4) { ti.anisoLevel = 4; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
            report.AppendLine("[OK]   Menu pictures imported (Assets/Art/Menu)");
        }

        // ================================================================== CCTV stills from Headquarters

        /// <summary>
        /// Opens Headquarters and takes a picture from six of its security cameras (graded like CCTV: cold, grainy).
        /// People are hidden for the pictures (in the editor they would stand in their bind pose).
        /// </summary>
        private static List<Texture2D> CaptureCctvStills(StringBuilder report)
        {
            var result = new List<Texture2D>();
            if (!File.Exists(HeadquartersBuilder.ScenePath))
            {
                report.AppendLine("[INFO] Headquarters not built yet: CCTV wall uses a placeholder picture");
                return result;
            }
            EditorSceneManager.OpenScene(HeadquartersBuilder.ScenePath, OpenSceneMode.Single);
            foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                a.gameObject.SetActive(false);

            const int w = 1024, h = 576;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            GameObject camGo = new GameObject("TempCctvCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.targetTexture = rt;
            cam.enabled = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;

            EditorUtil.EnsureFolder(MenuArt);
            for (int i = 0; i < MenuFeedCams.Length; i++)
            {
                var c = CctvCams[MenuFeedCams[i]];
                camGo.transform.SetPositionAndRotation(c.pos, Quaternion.LookRotation(c.look - c.pos));
                RenderNow(cam, rt);
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                GradeCctv(tex, i);
                string path = $"{MenuArt}/Cctv_{i + 1}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                result.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            rt.Release();
            report.AppendLine($"[OK]   {result.Count} CCTV stills taken from Headquarters cameras");
            return result;
        }

        private static void RenderNow(Camera cam, RenderTexture rt)
        {
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) { RenderPipeline.SubmitRenderRequest(cam, request); return; }
            }
            catch (System.Exception e) { Debug.LogWarning("CYBERTRACE: render request failed, using Camera.Render. " + e.Message); }
            cam.Render();
        }

        /// <summary>Security-camera look: auto brightness, mostly grey with a cold blue tint, grain.</summary>
        private static void GradeCctv(Texture2D tex, int seed)
        {
            Color32[] px = tex.GetPixels32();
            double sum = 0;
            for (int i = 0; i < px.Length; i += 7) sum += (px[i].r * 0.3 + px[i].g * 0.59 + px[i].b * 0.11) / 255.0;
            float mean = (float)(sum / (px.Length / 7.0));
            float gain = Mathf.Clamp(0.36f / Mathf.Max(0.02f, mean), 0.6f, 6f);
            var rng = new System.Random(seed);
            for (int i = 0; i < px.Length; i++)
            {
                float r = px[i].r / 255f, g = px[i].g / 255f, b = px[i].b / 255f;
                float l = (r * 0.3f + g * 0.59f + b * 0.11f) * gain;
                l = Mathf.Pow(Mathf.Clamp01(l), 0.9f) + (float)(rng.NextDouble() - 0.5) * 0.06f;
                Color c = Color.Lerp(new Color(r * gain, g * gain, b * gain), new Color(l, l, l), 0.7f);
                c = new Color(c.r * 0.78f, c.g * 0.92f, c.b * 1.1f);
                px[i] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
        }

        // ================================================================== Room

        private static Material TexturedOr(string folder, string name, Color fallback)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>($"{EnvironmentAssetsInstaller.TexturesFolder}/{folder}/{name}.mat");
            return m != null ? m : EditorUtil.Lit("Menu_" + name, fallback, 0.3f);
        }

        private static GameObject MBox(Transform parent, string name, Vector3 centre, Vector3 size, Material m, bool uv = false)
        {
            GameObject go = HeadquartersBuilder.Box(parent, name, centre, size, m, false);
            if (uv) BoxUVMapper.Apply(go);
            return go;
        }

        private static void RoomShell(Transform root)
        {
            Transform t = HeadquartersBuilder.Group(root, "Shell");
            Material floor = TexturedOr("Carpet", "M_Carpet", new Color(0.08f, 0.09f, 0.12f));
            Material wall = TexturedOr("Plaster", "M_Plaster_NavyAccent", new Color(0.09f, 0.11f, 0.15f));
            Material ceiling = EditorUtil.Lit("Menu_Ceiling", new Color(0.05f, 0.055f, 0.065f), 0.2f);
            Material trim = EditorUtil.Lit("Menu_Trim", new Color(0.03f, 0.035f, 0.04f), 0.5f, 0.3f);

            MBox(t, "Floor", new Vector3(-0.15f, -0.05f, 0.6f), new Vector3(7.2f, 0.1f, 5.6f), floor, true);
            MBox(t, "Ceiling", new Vector3(-0.15f, 3.25f, 0.6f), new Vector3(7.2f, 0.1f, 5.6f), ceiling);
            MBox(t, "BackWall", new Vector3(-0.15f, 1.6f, 3.15f), new Vector3(7.2f, 3.3f, 0.1f), wall, true);
            MBox(t, "LeftWall", new Vector3(-3.7f, 1.6f, 0.6f), new Vector3(0.1f, 3.3f, 5.6f), wall, true);
            MBox(t, "FrontWall", new Vector3(-0.15f, 1.6f, -2.2f), new Vector3(7.2f, 3.3f, 0.1f), wall, true);
            // Right wall with a big window (z 0.55 .. 2.35, y 0.85 .. 2.75)
            MBox(t, "RightWall_Low", new Vector3(3.4f, 0.425f, 0.6f), new Vector3(0.1f, 0.85f, 5.6f), wall, true);
            MBox(t, "RightWall_High", new Vector3(3.4f, 3.0f, 0.6f), new Vector3(0.1f, 0.5f, 5.6f), wall, true);
            MBox(t, "RightWall_Front", new Vector3(3.4f, 1.8f, -0.9f), new Vector3(0.1f, 1.9f, 2.9f), wall, true);
            MBox(t, "RightWall_Back", new Vector3(3.4f, 1.8f, 2.75f), new Vector3(0.1f, 1.9f, 0.8f), wall, true);
            MBox(t, "Skirting", new Vector3(-0.15f, 0.05f, 3.09f), new Vector3(7.2f, 0.1f, 0.02f), trim);
        }

        private static GameObject MenuDesk(Transform root, StringBuilder report, out float top)
        {
            Vector3 centre = new Vector3(0.45f, 0f, 0.6f);
            GameObject prefab = CeoFallback("Desk", report);
            GameObject desk;
            if (prefab != null)
            {
                desk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                Bounds b = BoundsOf(desk);
                if (b.size.z > b.size.x) desk.transform.Rotate(0f, 90f, 0f, Space.World);
                b = BoundsOf(desk);
                desk.transform.position += new Vector3(centre.x - b.center.x, -b.min.y, centre.z - b.center.z);
                top = BoundsOf(desk).max.y;
            }
            else
            {
                desk = new GameObject("Desk");
                desk.transform.SetParent(root, false);
                Material wood = EditorUtil.Lit("Menu_DeskWood", new Color(0.13f, 0.09f, 0.07f), 0.55f);
                Material metal = EditorUtil.Lit("Menu_DeskMetal", new Color(0.08f, 0.08f, 0.09f), 0.6f, 0.7f);
                MBox(desk.transform, "Top", centre + new Vector3(0f, 0.75f, 0f), new Vector3(2.2f, 0.05f, 0.95f), wood);
                for (int i = 0; i < 4; i++)
                    MBox(desk.transform, "Leg", centre + new Vector3(i < 2 ? -1.02f : 1.02f, 0.36f, i % 2 == 0 ? -0.4f : 0.4f), new Vector3(0.05f, 0.72f, 0.05f), metal);
                top = 0.775f;
            }
            desk.name = "InvestigationDesk";
            return desk;
        }

        private static GameObject PlaceProp(Transform parent, GameObject prefab, Vector3 position, float yaw)
        {
            if (prefab == null) return null;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.position = position;
            Bounds b = BoundsOf(go);
            go.transform.position += new Vector3(0f, position.y - b.min.y, 0f); // bottom on the surface
            return go;
        }

        private static Material LitTex(string name, Texture tex, float smoothness = 0.15f)
        {
            string path = $"{MenuArt}/Materials/M_{name}.mat";
            EditorUtil.EnsureFolder($"{MenuArt}/Materials");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material UnlitTex(string name, Texture tex, bool transparent, Color tint)
        {
            string path = $"{MenuArt}/Materials/M_{name}.mat";
            EditorUtil.EnsureFolder($"{MenuArt}/Materials");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                m = new Material(unlit != null ? unlit : Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (transparent) MakeTransparent(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>A flat picture (quad) lying on a surface, text side up and readable from the -Z side.</summary>
        private static GameObject FlatQuad(Transform parent, string name, Material m, Vector3 position, Vector2 size, float yaw)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, yaw, 0f));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A picture (quad) on a wall or screen, facing -Z (towards the room / camera) unless yaw says otherwise.</summary>
        private static GameObject WallQuad(Transform parent, string name, Material m, Vector3 position, Vector2 size, float yaw = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void DressMenuDesk(Transform root, GameObject desk, float top, StringBuilder report)
        {
            Transform t = HeadquartersBuilder.Group(root, "DeskItems");
            Vector3 c = BoundsOf(desk).center;
            c.y = top;

            // Case file stack with the top folder showing "CASE FILE #001 / TOP SECRET"
            Material manila = EditorUtil.Lit("Menu_Manila", new Color(0.7f, 0.56f, 0.36f), 0.15f);
            Vector3 file = c + new Vector3(-0.62f, 0f, -0.12f);
            float[] yaws = { 8f, 19f, 13f };
            for (int i = 0; i < 3; i++)
            {
                GameObject folder = MBox(t, "Folder", file + new Vector3(0.01f * i, 0.007f + i * 0.013f, 0.005f * i), new Vector3(0.34f, 0.012f, 0.25f), manila);
                folder.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
            }
            FlatQuad(t, "CaseFile_Cover", LitTex("CaseFile", Tex("CaseFile"), 0.1f), file + new Vector3(0.02f, 0.0335f, 0.01f), new Vector2(0.34f, 0.243f), 13f);

            // Scattered photographs
            Vector3[] spots = { new Vector3(-0.3f, 0f, -0.26f), new Vector3(-0.1f, 0f, -0.31f), new Vector3(0.12f, 0f, -0.27f), new Vector3(-0.22f, 0f, -0.05f), new Vector3(0.0f, 0f, -0.12f) };
            float[] photoYaw = { -9f, 6f, -14f, 21f, -3f };
            for (int i = 0; i < spots.Length; i++)
                FlatQuad(t, "Photo_" + (i + 1), LitTex("Photo_" + (i + 1), Tex("Photo_" + (i + 1)), 0.35f),
                         c + spots[i] + Vector3.up * (0.0015f + i * 0.0007f), new Vector2(0.17f, 0.12f), photoYaw[i]);

            // Keyboard (user side = -Z), laptop turned to the user, mug, lamp, pens, notepad
            PlaceProp(t, AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/Desk_Keyboard.prefab") ?? MakeKeyboard(report), c + new Vector3(0.28f, 0f, -0.08f), -4f);
            GameObject laptop = PlaceProp(t, AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/Desk_Laptop.prefab") ?? MakeLaptop(report),
                                          c + new Vector3(0.78f, 0f, 0.02f), 180f - 14f);
            if (laptop != null)
            {
                Transform screen = laptop.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "LaptopScreen");
                if (screen != null) screen.GetComponent<Renderer>().sharedMaterial = UnlitTex("LaptopScreen", Tex("Screen_MenuLaptop"), false, new Color(0.9f, 0.9f, 0.9f));
            }
            MakeMug(t, c + new Vector3(1.05f, 0f, -0.16f));
            PlaceProp(t, OfficeProp("PH_DeskLamp"), c + new Vector3(-0.92f, 0f, 0.25f), 120f);
            PlaceProp(t, AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/PH_Stationery.prefab"), c + new Vector3(-0.35f, 0f, 0.28f), 10f);
            PlaceProp(t, AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/PH_Notepads.prefab"), c + new Vector3(0.05f, 0f, 0.24f), -8f);
        }

        /// <summary>Black ceramic mug (not drinking, just on the desk).</summary>
        private static void MakeMug(Transform parent, Vector3 at)
        {
            Material ceramic = EditorUtil.Lit("Menu_MugCeramic", new Color(0.04f, 0.045f, 0.05f), 0.85f);
            GameObject mug = new GameObject("Mug");
            mug.transform.SetParent(parent, false);
            mug.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, -30f, 0f));
            Mesh cyl = PrimitiveMesh(PrimitiveType.Cylinder), cube = PrimitiveMesh(PrimitiveType.Cube);
            Child(mug, "Body", cyl, ceramic, new Vector3(0f, 0.05f, 0f), new Vector3(0.085f, 0.05f, 0.085f), Vector3.zero);
            Child(mug, "HandleTop", cube, ceramic, new Vector3(0.058f, 0.078f, 0f), new Vector3(0.03f, 0.012f, 0.014f), Vector3.zero);
            Child(mug, "HandleBottom", cube, ceramic, new Vector3(0.058f, 0.026f, 0f), new Vector3(0.03f, 0.012f, 0.014f), Vector3.zero);
            Child(mug, "HandleSide", cube, ceramic, new Vector3(0.07f, 0.052f, 0f), new Vector3(0.012f, 0.06f, 0.014f), Vector3.zero);
        }

        private static void EvidenceBoard(Transform root)
        {
            Transform t = HeadquartersBuilder.Group(root, "EvidenceBoard");
            WallQuad(t, "Corkboard", LitTex("Corkboard", Tex("Corkboard"), 0.1f), new Vector3(-0.75f, 1.7f, 3.09f), new Vector2(1.8f, 1.23f));
        }

        private static CctvFeeds MenuCctvWall(Transform root, List<Texture2D> stills)
        {
            Transform t = HeadquartersBuilder.Group(root, "CCTV_Wall");
            Material bezel = EditorUtil.Lit("Menu_MonitorBezel", new Color(0.02f, 0.022f, 0.025f), 0.7f, 0.3f);
            Material mount = EditorUtil.Lit("Menu_Mount", new Color(0.04f, 0.045f, 0.05f), 0.5f, 0.5f);
            Texture placeholder = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScreensFolder}/Screen_CCTV.png");
            var feeds = stills.Count > 0 ? stills.Cast<Texture>().ToArray() : Enumerable.Repeat(placeholder, 6).ToArray();
            var labels = Enumerable.Range(1, 6).Select(i => (Texture)Tex("CctvOverlay_" + i)).ToArray();

            MBox(t, "Mount", new Vector3(1.7f, 2.29f, 3.085f), new Vector3(2.66f, 1.56f, 0.03f), mount);
            var screens = new List<Renderer>();
            var overlays = new List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 1.06f : 2.34f, y = i < 2 ? 2.66f : 1.92f;
                MBox(t, "Monitor_" + (i + 1), new Vector3(x, y, 3.04f), new Vector3(1.26f, 0.73f, 0.06f), bezel);
                screens.Add(WallQuad(t, "Feed_" + (i + 1), UnlitTex("CctvFeed_" + (i + 1), feeds[i % feeds.Length], false, Color.white),
                                     new Vector3(x, y, 3.0085f), new Vector2(1.2f, 0.675f)).GetComponent<Renderer>());
                overlays.Add(WallQuad(t, "FeedLabel_" + (i + 1), UnlitTex("CctvLabel_" + (i + 1), labels[i % labels.Length], true, Color.white),
                                      new Vector3(x, y, 3.006f), new Vector2(1.2f, 0.675f)).GetComponent<Renderer>());
            }

            // Shelf with three small monitors running system logs
            MBox(t, "Shelf", new Vector3(1.7f, 1.06f, 2.93f), new Vector3(2.7f, 0.04f, 0.36f), mount);
            string[] logs = { "Log_Server", "Log_System", "Log_AI" };
            for (int i = 0; i < 3; i++)
            {
                float x = 0.75f + i * 0.95f;
                MBox(t, "LogMonitor_" + (i + 1), new Vector3(x, 1.25f, 2.95f), new Vector3(0.52f, 0.31f, 0.03f), bezel);
                GameObject s = WallQuad(t, "LogScreen_" + (i + 1), ScreenMaterial(logs[i]), new Vector3(x, 1.25f, 2.934f), new Vector2(0.48f, 0.27f));
                ScreenScroll scroll = s.AddComponent<ScreenScroll>();
                scroll.visible = 0.28f;
                scroll.speed = 0.03f + i * 0.01f;
                MBox(t, "LogStand_" + (i + 1), new Vector3(x, 1.1f, 2.96f), new Vector3(0.05f, 0.06f, 0.05f), bezel);
            }

            CctvFeeds component = t.gameObject.AddComponent<CctvFeeds>();
            component.screens = screens.ToArray();
            component.overlays = overlays.ToArray();
            component.feeds = feeds;
            component.labels = labels;
            component.noise = Tex("Noise");
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void WindowAndCity(Transform root)
        {
            Transform t = HeadquartersBuilder.Group(root, "Window");
            Material frame = EditorUtil.Lit("Menu_WindowFrame", new Color(0.03f, 0.035f, 0.04f), 0.6f, 0.6f);
            GameObject glass = MBox(t, "Glass", new Vector3(3.4f, 1.8f, 1.45f), new Vector3(0.02f, 1.9f, 1.8f), EditorUtil.Glass("Menu_WindowGlass", new Color(0.25f, 0.4f, 0.55f, 0.18f)));
            glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            MBox(t, "Mullion", new Vector3(3.38f, 1.8f, 1.45f), new Vector3(0.05f, 1.9f, 0.05f), frame);
            MBox(t, "Sill", new Vector3(3.36f, 0.86f, 1.45f), new Vector3(0.1f, 0.03f, 1.84f), frame);
            // The city far away (self-lit picture), seen through the window.
            WallQuad(t, "CitySkyline", UnlitTex("Skyline", Tex("Skyline"), false, new Color(0.9f, 0.9f, 0.95f)), new Vector3(16f, 2.2f, 1.0f), new Vector2(32f, 8f), 90f);
        }

        private static void RoomExtras(Transform root, StringBuilder report)
        {
            Transform t = HeadquartersBuilder.Group(root, "Extras");
            GameObject cab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/IT_NetworkCabinet.prefab") ?? MakeNetworkCabinet(report);
            GameObject rack = PlaceProp(t, cab, new Vector3(3.0f, 0f, 2.75f), 180f);
            if (rack != null) rack.AddComponent<LedBlink>();
            GameObject rack2 = PlaceProp(t, cab, new Vector3(-3.3f, 0f, 2.75f), 180f);
            if (rack2 != null) rack2.AddComponent<LedBlink>();
            PlaceProp(t, OfficeProp("PH_FloorPlant"), new Vector3(2.55f, 0f, 2.6f), 30f);
            PlaceProp(t, CeoFallback("Cabinet", report), new Vector3(-2.4f, 0f, 2.75f), 180f);
        }

        private static LightPulse MenuLights(Transform root)
        {
            Transform t = HeadquartersBuilder.Group(root, "Lights");
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.065f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.05f);

            Vector3 desk = new Vector3(0.45f, 0.78f, 0.6f);
            MenuSpot(t, "DeskLamp_Spot", desk + new Vector3(-0.6f, 0.62f, 0.15f), desk + new Vector3(-0.35f, 0f, -0.15f), new Color(1f, 0.8f, 0.58f), 3.5f, 3f, 80f, true);
            MenuSpot(t, "CeilingStrip_Spot", new Vector3(1.3f, 3.15f, 1.5f), new Vector3(1.2f, 0f, 1.4f), new Color(0.78f, 0.88f, 1f), 2.2f, 6f, 120f, false);
            MenuSpot(t, "Window_CityGlow", new Vector3(6f, 2.6f, 1.4f), new Vector3(-1f, 0.6f, 1.2f), new Color(0.3f, 0.5f, 1f), 2.5f, 12f, 70f, false);
            HeadquartersBuilder.NewLight(t, "CCTV_Glow", LightType.Point, new Vector3(1.7f, 2.2f, 2.45f), new Color(0.35f, 0.6f, 1f), 1.4f, 4f, LightmapBakeType.Realtime);
            HeadquartersBuilder.NewLight(t, "Laptop_Glow", LightType.Point, desk + new Vector3(0.75f, 0.25f, -0.15f), new Color(0.2f, 0.75f, 0.9f), 0.5f, 1.3f, LightmapBakeType.Realtime);

            // Ceiling light strip (glowing panel)
            MBox(t, "CeilingStrip", new Vector3(1.3f, 3.18f, 1.5f), new Vector3(2.6f, 0.03f, 0.2f), EditorUtil.Emissive("Menu_CeilingStrip", new Color(0.8f, 0.9f, 1f), 2.2f));

            // Red security light (pulses; flashes during the intro's breach alert)
            Material red = EditorUtil.Emissive("Menu_AlarmRed", new Color(1f, 0.1f, 0.1f), 2f);
            GameObject dome = MBox(t, "AlarmDome", new Vector3(-1.9f, 3.15f, 2.3f), new Vector3(0.14f, 0.07f, 0.14f), red);
            Light alarm = HeadquartersBuilder.NewLight(t, "Alarm_Red", LightType.Point, new Vector3(-1.9f, 3.0f, 2.3f), new Color(1f, 0.12f, 0.12f), 1f, 4.5f, LightmapBakeType.Realtime);
            LightPulse pulse = dome.AddComponent<LightPulse>();
            pulse.target = alarm;
            pulse.glow = dome.GetComponent<Renderer>();
            pulse.minIntensity = 0.05f;
            pulse.maxIntensity = 1.4f;
            pulse.pulsesPerSecond = 0.45f;
            return pulse;
        }

        private static Light MenuSpot(Transform t, string name, Vector3 pos, Vector3 target, Color color, float intensity, float range, float angle, bool shadows)
        {
            Light l = HeadquartersBuilder.NewLight(t, name, LightType.Spot, pos, color, intensity, range, LightmapBakeType.Realtime);
            l.transform.rotation = Quaternion.LookRotation(target - pos);
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.5f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        private static void DustMotes(Transform root)
        {
            GameObject go = new GameObject("DustMotes");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0.2f, 1.5f, 1.0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 14f;
            main.startSpeed = 0.02f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.012f);
            main.startColor = new Color(1f, 0.95f, 0.85f, 0.35f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            var emission = ps.emission;
            emission.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.6f, 2.2f, 3f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.03f;
            noise.frequency = 0.2f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            Shader particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            string path = $"{MenuArt}/Materials/M_Dust.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null && particles != null)
            {
                m = new Material(particles);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m != null)
            {
                m.SetTexture("_BaseMap", Tex("Dust"));
                MakeTransparent(m);
                EditorUtility.SetDirty(m);
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
            }
        }

        private static MenuCamera MenuCameraAndShots(Transform root)
        {
            Transform shots = HeadquartersBuilder.Group(root, "CameraShots");
            GameObject camGo = new GameObject("MenuCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.015f, 0.025f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            MenuCamera mc = camGo.AddComponent<MenuCamera>();
            mc.shotMenu = MenuShot(shots, "Shot_Menu", new Vector3(-0.6f, 1.45f, -1.25f), new Vector3(0.9f, 1.35f, 3f));
            mc.shotCctv = MenuShot(shots, "Shot_CCTV", new Vector3(1.7f, 2.0f, 0.55f), new Vector3(1.7f, 2.25f, 3f));
            mc.shotDesk = MenuShot(shots, "Shot_CaseFile", new Vector3(-0.05f, 1.3f, -0.2f), new Vector3(-0.12f, 0.78f, 0.5f));
            camGo.transform.SetPositionAndRotation(mc.shotMenu.position, mc.shotMenu.rotation);
            return mc;
        }

        private static Transform MenuShot(Transform shots, string name, Vector3 pos, Vector3 look)
        {
            Transform s = new GameObject(name).transform;
            s.SetParent(shots, false);
            s.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            return s;
        }

        private static void MenuPostProcessing()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MenuProfilePath);
            if (profile == null)
            {
                EditorUtil.EnsureFolder("Assets/Settings");
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, MenuProfilePath);
                profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.85f);
                bloom.intensity.Override(0.9f);
                bloom.scatter.Override(0.65f);
                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.42f);
                vignette.smoothness.Override(0.45f);
                FilmGrain grain = profile.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Medium1);
                grain.intensity.Override(0.25f);
                profile.Add<ChromaticAberration>(true).intensity.Override(0.12f);
                ColorAdjustments color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.35f);
                color.contrast.Override(15f);
                color.saturation.Override(-8f);
                DepthOfField dof = profile.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(5f);
                dof.gaussianEnd.Override(14f);
                dof.gaussianMaxRadius.Override(1f);
                foreach (VolumeComponent component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                AssetDatabase.SaveAssets();
            }
            GameObject go = new GameObject("PostProcessing");
            Volume v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
        }
    }
}
