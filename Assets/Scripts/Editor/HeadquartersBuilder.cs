using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Unity.Cinemachine;
using Cybertrace.Gameplay;
using Cybertrace.Story;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Builds the NEXUS Headquarters scene for Chapters 1 and 2:
    /// plaza -> reception -> security checkpoint -> executive corridor (+ meeting rooms) -> CEO office.
    /// The Chapter 2 wing (IT department, research office) is added by HeadquartersChapter2Builder.
    /// Creates architecture with PBR materials, lights, light/reflection probes, post-processing,
    /// the player, evidence E01–E05, computers, NPC spots and the Chapter 1 director.
    /// Furniture and characters come from the HQ Dressing Profile (see Apply HQ Dressing).
    /// Layout units are metres. +Z is "north" (deeper into the building).
    /// </summary>
    public static class HeadquartersBuilder
    {
        public const string ScenePath = "Assets/Scenes/Levels/Headquarters.unity";
        public const string ProfilePath = "Assets/Settings/HQ_Dressing.asset";
        private const string GeneratedFolder = "Assets/Art/Generated";

        internal const float Wall = 0.2f;

        // ------------------------------------------------------------------ Materials
        internal static Material mPlaza, mMarble, mCarpet, mWoodFloor, mWall, mAccent, mCeiling, mWood,
                                mMetal, mWhiteSolid, mGlass, mPanel, mTeal, mRed, mScreen, mPaper, mTape, mMarker;

        [MenuItem("CYBERTRACE/Build Headquarters (Chapters 1, 2, 4)", priority = 20)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("CYBERTRACE", "Rebuild Headquarters? Manual changes to that scene will be lost.", "Rebuild", "Cancel"))
                return;

            TestSceneBuilder.CreateFolderStructure();
            StoryDataCreator.CreateChapterOne();
            HQDressingProfile profile = GetOrCreateProfile();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadMaterials(profile);
            SetupSkyAndAmbient(profile);

            Transform architecture = new GameObject("Architecture").transform;
            BuildPlaza(architecture);
            BuildReception(architecture);
            BuildCheckpoint(architecture);
            BuildCorridor(architecture);
            BuildCeoOffice(architecture);
            BoxUVMapper.Apply(architecture, TexturedMaterials(architecture)); // real-world texture scale

            BuildLighting();
            BuildProbes();
            BuildPostProcessing();

            // Player starts outside, facing the entrance.
            PlayerRig rig = PlayerRigBuilder.Create(new Vector3(0f, 0.05f, -6f), 0f);
            UniversalAdditionalCameraData camData = rig.MainCamera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            GameplaySystemsInstaller.Install();
            Transform gameplay = new GameObject("Gameplay").transform;
            DialogueTrigger receptionist = BuildGameplay(gameplay, profile);
            BuildDirector(gameplay, rig, receptionist, profile);
            HeadquartersChapter2Builder.AddRooms(profile); // IT department, research office, Chapter 2 + sequencer
            HeadquartersChapter4Builder.AddRooms(profile); // conference room, boardroom, executive archive, Chapter 4
            AILabBuilder.AddEpilogue(profile);               // the ending outside HQ (after Chapter 5 in the AI lab)
            WireAudio(profile);

            new GameObject("Dressing");
            ApplyDressing(profile);

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorUtil.AddSceneToBuild(ScenePath);
            Selection.activeObject = profile;
            Debug.Log("CYBERTRACE: Headquarters built. Next: fill the HQ_Dressing profile (now selected), run " +
                      "CYBERTRACE > Apply HQ Dressing, then Window > Rendering > Lighting > Generate Lighting.");
        }

        public static HQDressingProfile GetOrCreateProfile()
        {
            HQDressingProfile profile = AssetDatabase.LoadAssetAtPath<HQDressingProfile>(ProfilePath);
            if (profile != null) return profile;
            EditorUtil.EnsureFolder("Assets/Settings");
            profile = ScriptableObject.CreateInstance<HQDressingProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ================================================================== Materials & sky

        internal static void LoadMaterials(HQDressingProfile p)
        {
            mPlaza      = p.plazaFloor     ? p.plazaFloor     : EditorUtil.Lit("HQ_PlazaConcrete", new Color(0.42f, 0.43f, 0.45f), 0.25f);
            mMarble     = p.receptionFloor ? p.receptionFloor : EditorUtil.Lit("HQ_MarbleFloor", new Color(0.8f, 0.8f, 0.82f), 0.85f);
            mCarpet     = p.corridorFloor  ? p.corridorFloor  : EditorUtil.Lit("HQ_NavyCarpet", new Color(0.1f, 0.13f, 0.2f), 0.08f);
            mWoodFloor  = p.officeFloor    ? p.officeFloor    : EditorUtil.Lit("HQ_DarkWoodFloor", new Color(0.24f, 0.16f, 0.11f), 0.55f);
            mWall       = p.walls          ? p.walls          : EditorUtil.Lit("HQ_Wall", new Color(0.8f, 0.81f, 0.83f), 0.3f);
            mAccent     = p.accentWall     ? p.accentWall     : EditorUtil.Lit("HQ_NavyAccent", new Color(0.07f, 0.1f, 0.18f), 0.45f);
            mCeiling    = p.ceiling        ? p.ceiling        : EditorUtil.Lit("HQ_Ceiling", new Color(0.9f, 0.9f, 0.9f), 0.1f);
            mWood       = p.wood           ? p.wood           : EditorUtil.Lit("HQ_Walnut", new Color(0.33f, 0.22f, 0.15f), 0.6f);
            mMetal      = EditorUtil.Lit("HQ_CharcoalMetal", new Color(0.14f, 0.15f, 0.17f), 0.65f, 0.85f);
            mWhiteSolid = EditorUtil.Lit("HQ_WhiteSolidSurface", new Color(0.92f, 0.92f, 0.93f), 0.7f);
            mGlass      = EditorUtil.Glass("HQ_Glass", new Color(0.75f, 0.88f, 0.92f, 0.16f));
            mPanel      = EditorUtil.Emissive("HQ_CeilingPanel", new Color(1f, 0.98f, 0.94f), 1.6f);
            mTeal       = EditorUtil.Emissive("HQ_TealStrip", new Color(0f, 0.78f, 0.78f), 2.5f);
            mRed        = EditorUtil.Emissive("HQ_RedWarning", new Color(0.86f, 0.15f, 0.2f), 2f);
            mScreen     = EditorUtil.Emissive("HQ_Screen", new Color(0.1f, 0.45f, 0.55f), 1.4f);
            mPaper      = EditorUtil.Lit("HQ_Paper", new Color(0.93f, 0.91f, 0.85f), 0.15f);
            mTape       = EditorUtil.Lit("HQ_CrimeTape", new Color(0.95f, 0.78f, 0.08f), 0.4f);
            mMarker     = EditorUtil.Lit("HQ_EvidenceMarker", new Color(0.98f, 0.8f, 0.05f), 0.5f);
        }

        // Sky look. Exposure and rotation are on M_HQ_Sky if you want to tweak them by eye.
        public const float SkyExposure = 1.0f;
        public const float SkyRotation = 0f;
        public const float AmbientIntensity = 1.15f;

        /// <summary>HDRI sky (Skybox/Panoramic, works in URP) + image-based ambient light and reflections.</summary>
        public static void SetupSkyAndAmbient(HQDressingProfile p)
        {
            if (p.skyHdri != null)
            {
                Shader panoramic = Shader.Find("Skybox/Panoramic");
                if (panoramic != null)
                {
                    string path = $"{EditorUtil.GeneratedMaterials}/M_HQ_Sky.mat";
                    Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
                    bool isNew = sky == null;
                    if (isNew)
                    {
                        EditorUtil.EnsureFolder(EditorUtil.GeneratedMaterials);
                        sky = new Material(panoramic);
                        sky.SetFloat("_Exposure", SkyExposure);
                        sky.SetFloat("_Rotation", SkyRotation);
                        AssetDatabase.CreateAsset(sky, path);
                    }
                    sky.SetTexture("_MainTex", p.skyHdri);
                    // One 360° latitude-longitude image (not 6 frames), mono.
                    sky.SetFloat("_Mapping", 1f);
                    sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
                    sky.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
                    sky.SetFloat("_ImageType", 0f);
                    sky.SetFloat("_Layout", 0f);
                    EditorUtility.SetDirty(sky);
                    RenderSettings.skybox = sky;
                }
                else Debug.LogWarning("CYBERTRACE: Skybox/Panoramic shader not found; sky left unchanged.");
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = AmbientIntensity;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = false;
            DynamicGI.UpdateEnvironment(); // refresh ambient light from the new sky right away
        }

        /// <summary>Every material under root that has a colour texture (these need metre-based UVs).</summary>
        public static HashSet<Material> TexturedMaterials(Transform root)
        {
            var set = new HashSet<Material>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) set.Add(m);
            }
            return set;
        }

        // ================================================================== Architecture

        internal static void BuildPlaza(Transform root)
        {
            Transform t = Group(root, "Plaza");
            Box(t, "PlazaFloor", new Vector3(0f, -0.1f, -8f), new Vector3(24f, 0.2f, 16f), mPlaza);
        }

        internal static void BuildReception(Transform root)
        {
            Transform t = Group(root, "Reception");
            const float h = 6f;
            Box(t, "Floor", new Vector3(0f, -0.1f, 6f), new Vector3(14f, 0.2f, 12f), mMarble);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, 6f), new Vector3(14f, 0.1f, 12f), mCeiling);

            // South glass facade with a 3 m opening (doors slid open)
            GlassFacadeZ(t, -7f, 7f, 0f, h, -1.5f, 1.5f);
            // West: navy accent wall. East: plain wall.
            WallAlongZ(t, "Wall_W", 0f, 12f, -7f, h, mAccent);
            WallAlongZ(t, "Wall_E", 0f, 12f, 7f, h, mWall);
            // North: opening to the checkpoint
            WallAlongX(t, "Wall_N", -7f, 7f, 12f, h, mAccent, (-2f, 2f, 3.2f));

            // NEXUS logo + teal strip on the north wall (left of the opening)
            WorldText(t, "Logo", "NEXUS CYBERDEFENSE", new Vector3(-4.5f, 3.8f, 11.88f), 0f, 7f, 0.9f, 70, new Color(0f, 0.85f, 0.85f));
            WorldText(t, "Tagline", "Every system has a guardian.", new Vector3(-4.5f, 3.1f, 11.88f), 0f, 7f, 0.4f, 30, new Color(0.8f, 0.85f, 0.9f));
            Box(t, "LogoStrip", new Vector3(-4.5f, 2.6f, 11.88f), new Vector3(4.5f, 0.04f, 0.02f), mTeal, false);

            // Ceiling light panels (3 x 3 grid)
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z < 3; z++)
                    Box(t, "LightPanel", new Vector3(x * 4f, h - 0.01f, 2.5f + z * 3.5f), new Vector3(2.2f, 0.02f, 1.2f), mPanel, false);

            // Built-in reception counter (replaced by the profile's receptionDesk if you assign one)
            Transform counter = Group(t, "ReceptionCounter (built-in)");
            Box(counter, "Body", new Vector3(-4f, 0.55f, 8f), new Vector3(3.6f, 1.1f, 0.8f), mWhiteSolid);
            Box(counter, "Top", new Vector3(-4f, 1.13f, 7.95f), new Vector3(3.8f, 0.05f, 1.0f), mWood);
            Box(counter, "TealLine", new Vector3(-4f, 0.25f, 7.59f), new Vector3(3.6f, 0.03f, 0.02f), mTeal, false);
        }

        internal static void BuildCheckpoint(Transform root)
        {
            Transform t = Group(root, "SecurityCheckpoint");
            const float h = 3.2f;
            Box(t, "Floor", new Vector3(0f, -0.1f, 15f), new Vector3(8f, 0.2f, 6f), mMarble);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, 15f), new Vector3(8f, 0.1f, 6f), mCeiling);
            WallAlongZ(t, "Wall_W", 12f, 18f, -4f, h, mWall);
            WallAlongZ(t, "Wall_E", 12f, 18f, 4f, h, mWall);
            WallAlongX(t, "Wall_N", -4f, 4f, 18f, h, mWall, (-1.5f, 1.5f, 3f));

            Box(t, "LightPanel_A", new Vector3(0f, h - 0.01f, 13.5f), new Vector3(2.4f, 0.02f, 0.6f), mPanel, false);
            Box(t, "LightPanel_B", new Vector3(0f, h - 0.01f, 16.5f), new Vector3(2.4f, 0.02f, 0.6f), mPanel, false);

            // CCTV wall: screens (emissive) on the west wall
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                    Box(t, "CCTV_Screen", new Vector3(-3.88f, 1.6f + j * 0.6f, 13.6f + i * 0.9f), new Vector3(0.02f, 0.5f, 0.82f), mScreen, false);
            WorldText(t, "Sign", "SECURITY CHECKPOINT", new Vector3(0f, 2.75f, 12.12f), 0f, 4f, 0.35f, 28, new Color(0.8f, 0.85f, 0.9f));
            WorldText(t, "Warning", "AUTHORISED PERSONNEL ONLY", new Vector3(0f, 2.75f, 17.88f), 0f, 4f, 0.3f, 24, new Color(0.9f, 0.25f, 0.3f));

            // Built-in guard desk
            Transform desk = Group(t, "GuardDesk (built-in)");
            Box(desk, "Body", new Vector3(-2.7f, 0.5f, 15.5f), new Vector3(0.8f, 1.0f, 2.2f), mWhiteSolid);
            Box(desk, "Top", new Vector3(-2.68f, 1.03f, 15.5f), new Vector3(1.0f, 0.05f, 2.3f), mWood);
        }

        internal static void BuildCorridor(Transform root)
        {
            Transform t = Group(root, "ExecutiveCorridor");
            const float h = 3f;
            Box(t, "Floor", new Vector3(0f, -0.1f, 28f), new Vector3(3f, 0.2f, 20f), mCarpet);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, 28f), new Vector3(3f, 0.1f, 20f), mCeiling);
            WallAlongZ(t, "Wall_W", 18f, 38f, -1.5f, h, mWall);

            // East side: glass partitions into two meeting rooms, solid wall at both ends
            GlassPartitionAlongZ(t, 20f, 36f, 1.5f, h);
            WallAlongZ(t, "Wall_E_Start", 18f, 20f, 1.5f, h, mWall);
            WallAlongZ(t, "Wall_E_End", 36f, 38f, 1.5f, h, mWall);
            for (int i = 0; i < 2; i++)
            {
                float z0 = 20f + i * 8f;
                Transform room = Group(t, "MeetingRoom_" + (i + 1));
                Box(room, "Floor", new Vector3(4.25f, -0.1f, z0 + 4f), new Vector3(5.5f, 0.2f, 8f), mCarpet);
                Box(room, "Ceiling", new Vector3(4.25f, h + 0.05f, z0 + 4f), new Vector3(5.5f, 0.1f, 8f), mCeiling);
                WallAlongZ(room, "Wall_E", z0, z0 + 8f, 7f, h, mAccent);
                WallAlongX(room, "Wall_S", 1.5f, 7f, z0, h, mWall);
                if (i == 1) WallAlongX(room, "Wall_N", 1.5f, 7f, z0 + 8f, h, mWall);
                Box(room, "LightPanel", new Vector3(4.25f, h - 0.01f, z0 + 4f), new Vector3(2.4f, 0.02f, 1.2f), mPanel, false);
                Box(room, "WallScreen", new Vector3(6.88f, 1.6f, z0 + 4f), new Vector3(0.02f, 1.0f, 1.8f), mScreen, false);
            }

            // Light panels + teal floor strips (the cyber identity)
            for (int i = 0; i < 6; i++)
                Box(t, "LightPanel", new Vector3(0f, h - 0.01f, 19.5f + i * 3.4f), new Vector3(1.2f, 0.02f, 1.2f), mPanel, false);
            Box(t, "TealStrip_W", new Vector3(-1.38f, 0.04f, 28f), new Vector3(0.03f, 0.03f, 20f), mTeal, false);
            Box(t, "TealStrip_E", new Vector3(1.38f, 0.04f, 28f), new Vector3(0.03f, 0.03f, 20f), mTeal, false);

            // West wall: framed screens showing the DEADLOCK brand
            for (int i = 0; i < 3; i++)
            {
                float z = 22f + i * 6f;
                Box(t, "Frame", new Vector3(-1.38f, 1.6f, z), new Vector3(0.04f, 1.0f, 1.7f), mMetal);
                Box(t, "Screen", new Vector3(-1.355f, 1.6f, z), new Vector3(0.01f, 0.9f, 1.6f), mScreen, false);
            }
            WorldText(t, "DeadlockSign", "DEADLOCK \u2014 AI SECURITY PLATFORM", new Vector3(-1.34f, 2.45f, 28f), -90f, 6f, 0.3f, 26, new Color(0f, 0.85f, 0.85f));
        }

        internal static void BuildCeoOffice(Transform root)
        {
            Transform t = Group(root, "CEOOffice");
            const float h = 3.2f;
            Box(t, "Floor", new Vector3(0f, -0.1f, 42f), new Vector3(10f, 0.2f, 8f), mWoodFloor);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, 42f), new Vector3(10f, 0.1f, 8f), mCeiling);
            WallAlongX(t, "Wall_S", -5f, 5f, 38f, h, mWall, (-0.8f, 0.8f, 2.4f));
            WallAlongZ(t, "Wall_W", 38f, 46f, -5f, h, mAccent);
            WallAlongZ(t, "Wall_E", 38f, 46f, 5f, h, mWall);
            // North: floor-to-ceiling window with city view
            GlassFacadeZ(t, -5f, 5f, 46f, h, 0f, 0f);

            // Door: glass slab swung open
            GameObject door = Box(t, "Door (open)", new Vector3(-0.8f, 1.2f, 38.75f), new Vector3(0.04f, 2.4f, 1.5f), mGlass);
            door.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            Box(t, "DoorFrame_Top", new Vector3(0f, 2.43f, 38f), new Vector3(1.7f, 0.06f, 0.24f), mMetal);

            // Recessed lights
            for (int x = -1; x <= 1; x += 2)
                for (int z = 0; z < 2; z++)
                    Box(t, "LightPanel", new Vector3(x * 2.5f, h - 0.01f, 40f + z * 3.5f), new Vector3(1.0f, 0.02f, 1.0f), mPanel, false);

            // Crime scene: tape across the doorway (no collision) and a red warning sign
            GameObject tapeA = Box(t, "CrimeTape_A", new Vector3(0f, 1.15f, 37.88f), new Vector3(1.9f, 0.07f, 0.005f), mTape, false);
            tapeA.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            GameObject tapeB = Box(t, "CrimeTape_B", new Vector3(0f, 1.25f, 37.87f), new Vector3(1.9f, 0.07f, 0.005f), mTape, false);
            tapeB.transform.rotation = Quaternion.Euler(0f, 0f, -9f);
            Box(t, "WarningPanel", new Vector3(1.35f, 1.5f, 37.88f), new Vector3(0.5f, 0.3f, 0.02f), mRed, false);
            WorldText(t, "CrimeSceneSign", "CRIME SCENE \u2014 DO NOT ENTER", new Vector3(1.35f, 1.85f, 37.87f), 0f, 1.6f, 0.15f, 14, new Color(1f, 0.85f, 0.85f));
        }

        // ================================================================== Lighting

        internal static void BuildLighting()
        {
            Transform t = new GameObject("Lighting").transform;

            Light sun = NewLight(t, "Sun", LightType.Directional, new Vector3(0f, 10f, 0f), new Color(1f, 0.96f, 0.9f), 1.6f, 0f, LightmapBakeType.Mixed);
            sun.transform.rotation = Quaternion.Euler(38f, 160f, 0f);
            sun.shadows = LightShadows.Soft;

            // Reception: bright, airy
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z < 3; z++)
                    NewLight(t, "Reception_Light", LightType.Point, new Vector3(x * 4f, 5.4f, 2.5f + z * 3.5f), new Color(1f, 0.97f, 0.92f), 2.2f, 9f, LightmapBakeType.Baked);

            NewLight(t, "Checkpoint_Light_A", LightType.Point, new Vector3(0f, 2.8f, 13.5f), new Color(0.95f, 0.97f, 1f), 1.5f, 6f, LightmapBakeType.Baked);
            NewLight(t, "Checkpoint_Light_B", LightType.Point, new Vector3(0f, 2.8f, 16.5f), new Color(0.95f, 0.97f, 1f), 1.5f, 6f, LightmapBakeType.Baked);
            NewLight(t, "CCTV_Glow", LightType.Point, new Vector3(-3.4f, 1.9f, 14.5f), new Color(0.2f, 0.7f, 0.8f), 0.8f, 3f, LightmapBakeType.Baked);

            for (int i = 0; i < 6; i++)
                NewLight(t, "Corridor_Light", LightType.Point, new Vector3(0f, 2.6f, 19.5f + i * 3.4f), new Color(1f, 0.96f, 0.9f), 1.2f, 5f, LightmapBakeType.Baked);
            NewLight(t, "MeetingRoom1_Light", LightType.Point, new Vector3(4.25f, 2.6f, 24f), new Color(0.85f, 0.9f, 1f), 0.6f, 6f, LightmapBakeType.Baked);
            NewLight(t, "MeetingRoom2_Light", LightType.Point, new Vector3(4.25f, 2.6f, 32f), new Color(0.85f, 0.9f, 1f), 0.6f, 6f, LightmapBakeType.Baked);

            // CEO office: slightly warmer and lower, but still readable
            for (int x = -1; x <= 1; x += 2)
                for (int z = 0; z < 2; z++)
                    NewLight(t, "CEO_Light", LightType.Point, new Vector3(x * 2.5f, 2.8f, 40f + z * 3.5f), new Color(1f, 0.93f, 0.84f), 1.2f, 6f, LightmapBakeType.Baked);
            NewLight(t, "DeskLamp_Light", LightType.Point, new Vector3(0.7f, 1.15f, 43.3f), new Color(1f, 0.85f, 0.65f), 0.9f, 2.5f, LightmapBakeType.Mixed);
            NewLight(t, "CrimeScene_RedAccent", LightType.Point, new Vector3(1.35f, 1.5f, 37.6f), new Color(0.9f, 0.15f, 0.2f), 0.5f, 2f, LightmapBakeType.Baked);
        }

        internal static Light NewLight(Transform parent, string name, LightType type, Vector3 position, Color color,
                                      float intensity, float range, LightmapBakeType bake)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            if (type != LightType.Directional) light.range = range;
            light.lightmapBakeType = bake;
            light.shadows = bake == LightmapBakeType.Baked ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        internal static void BuildProbes()
        {
            Transform t = new GameObject("Probes").transform;
            // (centre, size) of each room
            var rooms = new List<(string name, Vector3 centre, Vector3 size)>
            {
                ("Reception", new Vector3(0f, 3f, 6f), new Vector3(14f, 6f, 12f)),
                ("Checkpoint", new Vector3(0f, 1.6f, 15f), new Vector3(8f, 3.2f, 6f)),
                ("Corridor", new Vector3(0f, 1.5f, 28f), new Vector3(3f, 3f, 20f)),
                ("CEOOffice", new Vector3(0f, 1.6f, 42f), new Vector3(10f, 3.2f, 8f)),
            };

            var probePositions = new List<Vector3>();
            foreach (var room in rooms)
            {
                // Reflection probe: makes the marble floor and glass reflect the right room.
                GameObject probeGO = new GameObject("ReflectionProbe_" + room.name);
                probeGO.transform.SetParent(t, false);
                probeGO.transform.position = room.centre;
                ReflectionProbe probe = probeGO.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = room.size;
                probe.boxProjection = true;

                // Light probes: let moving characters pick up the baked light of each room.
                Vector3 min = room.centre - room.size * 0.5f;
                for (float x = min.x + 1f; x < min.x + room.size.x; x += 2.5f)
                    for (float z = min.z + 1f; z < min.z + room.size.z; z += 2.5f)
                    {
                        probePositions.Add(new Vector3(x, 0.4f, z));
                        probePositions.Add(new Vector3(x, 1.8f, z));
                    }
            }

            LightProbeGroup group = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            group.transform.SetParent(t, false);
            group.probePositions = probePositions.ToArray();
        }

        internal static void BuildPostProcessing()
        {
            string path = "Assets/Settings/PP_Headquarters.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);

                Tonemapping tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.Neutral);

                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.0f);
                bloom.intensity.Override(0.35f);
                bloom.scatter.Override(0.6f);

                ColorAdjustments color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.25f);
                color.contrast.Override(8f);
                color.saturation.Override(-6f);

                WhiteBalance balance = profile.Add<WhiteBalance>(true);
                balance.temperature.Override(-6f); // slightly cool, tech look

                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.28f);
                vignette.smoothness.Override(0.4f);

                foreach (VolumeComponent component in profile.components)
                    AssetDatabase.AddObjectToAsset(component, profile);
                AssetDatabase.SaveAssets();
            }

            Volume volume = new GameObject("PostProcessing (Global Volume)").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// Connects the profile's sounds to the open scene: office ambience loop, notification
        /// sound (director + notification pop-ups) and the UI click. Safe to run again.
        /// </summary>
        public static void WireAudio(HQDressingProfile p)
        {
            // Office ambience: one 2D looping source (several copies of one clip would phase).
            GameObject old = GameObject.Find("Ambience");
            while (old != null && old.GetComponent<AudioSource>() != null && old.transform.parent == null)
            {
                Object.DestroyImmediate(old); // remove the 3 sources older builds made
                old = GameObject.Find("Ambience");
            }
            if (p.officeAmbience != null)
            {
                GameObject go = GameObject.Find("Audio_OfficeAmbience");
                if (go == null) go = new GameObject("Audio_OfficeAmbience");
                AudioSource source = go.GetComponent<AudioSource>();
                if (source == null) source = go.AddComponent<AudioSource>();
                source.clip = p.officeAmbience;
                source.loop = true;
                source.playOnAwake = true;
                source.volume = 0.25f;     // background bed: under dialogue and SFX
                source.spatialBlend = 0f;
                source.priority = 200;     // first to drop if too many sounds play
            }

            var director = Object.FindAnyObjectByType<ChapterOneDirector>();
            if (director != null)
            {
                if (p.notificationSound != null) EditorUtil.SetRef(director, "notificationSound", p.notificationSound);
                AudioSource sfx = director.GetComponent<AudioSource>();
                if (sfx != null) sfx.volume = 0.7f;
            }

            var chapterTwo = Object.FindAnyObjectByType<ChapterTwoDirector>();
            if (chapterTwo != null)
            {
                AudioClip alert = p.alertSound != null ? p.alertSound : p.notificationSound;
                if (alert != null) EditorUtil.SetRef(chapterTwo, "alertSound", alert);
            }

            var notification = Object.FindAnyObjectByType<Cybertrace.UI.NotificationUI>();
            if (notification != null && p.notificationSound != null) EditorUtil.SetRef(notification, "sound", p.notificationSound);

            var uiAudio = Object.FindAnyObjectByType<Cybertrace.UI.UIAudio>();
            if (uiAudio == null)
            {
                var systems = Object.FindAnyObjectByType<EvidenceManager>();
                if (systems != null) uiAudio = systems.gameObject.AddComponent<Cybertrace.UI.UIAudio>();
            }
            if (uiAudio != null && p.computerClick != null) EditorUtil.SetRef(uiAudio, "clickSound", p.computerClick);

            // Buttons built in the Editor (pause menu) need the click component too.
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
                if (button.GetComponent<Cybertrace.UI.UIClickSound>() == null && button.transition != Selectable.Transition.None)
                    button.gameObject.AddComponent<Cybertrace.UI.UIClickSound>();
        }

        // ================================================================== Gameplay

        internal static DialogueTrigger BuildGameplay(Transform root, HQDressingProfile profile)
        {
            EvidenceData e01 = StoryDataCreator.LoadEvidence("E01");
            EvidenceData e02 = StoryDataCreator.LoadEvidence("E02");
            EvidenceData e03 = StoryDataCreator.LoadEvidence("E03");
            EvidenceData e04 = StoryDataCreator.LoadEvidence("E04");
            EvidenceData e05 = StoryDataCreator.LoadEvidence("E05");

            // ---- NPCs (visual model is added by Apply HQ Dressing)
            DialogueTrigger receptionist = NpcSpot(root, "NPC_Receptionist", new Vector3(-4f, 0f, 8.9f), 180f, "receptionist",
                StoryDataCreator.LoadDialogue("DLG_Ch1_Receptionist"), StoryDataCreator.LoadDialogue("DLG_Ch1_Receptionist_Repeat"));
            NpcSpot(root, "NPC_SecurityGuard", new Vector3(-3.4f, 0f, 15.5f), 90f, "security guard",
                StoryDataCreator.LoadDialogue("DLG_Ch1_Guard"), null);

            // ---- E03: security terminal at the checkpoint
            ComputerTerminal security = Terminal(root, "SecurityTerminal (E03)", new Vector3(-2.55f, 1.3f, 15.5f), new Vector3(0.25f, 0.45f, 0.65f),
                "security terminal", "NEXUS SECURITY \u2014 CHECKPOINT 1", "guard.station",
                new TerminalEntry { title = "Executive floor access log", content = e03 != null ? e03.readableText : "", grantsEvidence = e03 },
                new TerminalEntry { title = "CCTV archive", content = "CCTV ARCHIVE \u2014 EXEC FLOOR\n\nStatus: PURGED at 23:04\nRequested by: [hidden]\n\nNo footage available for last night." });
            Box(security.transform, "Screen", security.transform.position + new Vector3(0.1f, 0f, 0f), new Vector3(0.02f, 0.32f, 0.55f), mScreen, false)
                .transform.rotation = Quaternion.identity;

            // ---- CEO office evidence
            // E01: hidden in the desk drawer (chair side of the desk)
            EvidenceItem usb = EvidenceSpot(root, "Evidence_E01_DeskDrawer", new Vector3(0.55f, 0.55f, 43.65f), new Vector3(0.5f, 0.3f, 0.25f),
                e01, "Search", "desk drawer", false);

            // E02: handwritten note on the desk
            EvidenceItem note = EvidenceSpot(root, "Evidence_E02_Note", new Vector3(-0.4f, 0.79f, 43.0f), new Vector3(0.3f, 0.06f, 0.25f),
                e02, "Inspect", "", true);
            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
            paper.name = "Paper";
            Object.DestroyImmediate(paper.GetComponent<Collider>());
            paper.transform.SetParent(note.transform, false);
            paper.transform.localRotation = Quaternion.Euler(90f, 12f, 0f);
            paper.transform.localScale = new Vector3(0.21f, 0.15f, 1f);
            paper.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            paper.GetComponent<Renderer>().sharedMaterial = mPaper;

            // E04: Adrian's computer (login history + the USB contents)
            ComputerTerminal ceoComputer = Terminal(root, "CEOComputer (E04)", new Vector3(0f, 1.0f, 43.45f), new Vector3(0.65f, 0.45f, 0.25f),
                "Adrian's computer", "NEXUS WORKSTATION CEO-01", "a.cross",
                new TerminalEntry { title = "Login history", content = e04 != null ? e04.readableText : "", grantsEvidence = e04 },
                new TerminalEntry { title = "Mail", content = "MAILBOX: a.cross@nexus-cd.com\n\n0 messages.\n\nThe mailbox has been wiped." },
                new TerminalEntry
                {
                    title = "USB: A.C. BACKUP",
                    requiresEvidenceId = "E01",
                    lockedText = "No device connected.\nFind something to plug in.",
                    setsFlag = "ch1_usb_email_read",
                    content =
                        "DEVICE: A.C. BACKUP  (encrypted volume)\n\n" +
                        "\u25A0 /PROJECT_DL_CORE      [password protected]\n" +
                        "\u25A0 /NET_TRANSFERS        [password protected]\n" +
                        "\u25B8 recovered_mail_0413.eml   (partially recovered)\n\n" +
                        "From: a.cross\nTo: [unknown]\nSubject: RE: DL modifications\n\n" +
                        "\"...the changes to DEADLOCK were never authorised. Data is leaving the network through a connection " +
                        "that shouldn't exist. I'm keeping copies of everything until I know who...\"\n\n" +
                        "<color=#DB3845>[remaining data corrupted]</color>"
                });
            Box(ceoComputer.transform, "Screen", ceoComputer.transform.position + new Vector3(0f, 0f, 0.02f), new Vector3(0.58f, 0.34f, 0.01f), mScreen, false);

            // E05: broken glass on the floor
            EvidenceItem glass = EvidenceSpot(root, "Evidence_E05_BrokenGlass", new Vector3(1.6f, 0.05f, 42.4f), new Vector3(0.7f, 0.1f, 0.7f),
                e05, "Inspect", "broken glass", false);
            Mesh shard = ShardMesh();
            var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                GameObject piece = new GameObject("Shard");
                piece.transform.SetParent(glass.transform, false);
                piece.transform.localPosition = new Vector3((float)rng.NextDouble() * 0.6f - 0.3f, -0.045f, (float)rng.NextDouble() * 0.6f - 0.3f);
                piece.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.5f + (float)rng.NextDouble();
                piece.transform.localScale = new Vector3(s, 1f, s);
                piece.AddComponent<MeshFilter>().sharedMesh = shard;
                piece.AddComponent<MeshRenderer>().sharedMaterial = mGlass;
            }

            // Yellow evidence markers (numbered tents like real crime scenes)
            Mesh marker = MarkerMesh();
            Vector3[] markerSpots = { new Vector3(1.25f, 0f, 42.1f), new Vector3(-0.9f, 0f, 44.1f), new Vector3(-0.2f, 0f, 42.6f) };
            for (int i = 0; i < markerSpots.Length; i++)
            {
                GameObject m = new GameObject("EvidenceMarker_" + (i + 1));
                m.transform.SetParent(root, false);
                m.transform.position = markerSpots[i];
                m.transform.rotation = Quaternion.Euler(0f, 20f * i - 15f, 0f);
                m.AddComponent<MeshFilter>().sharedMesh = marker;
                m.AddComponent<MeshRenderer>().sharedMaterial = mMarker;
            }

            // Body spot (model added by Apply HQ Dressing)
            GameObject bodySpot = new GameObject("AdrianCross_BodySpot");
            bodySpot.transform.SetParent(root, false);
            bodySpot.transform.SetPositionAndRotation(new Vector3(-1.4f, 0f, 44.6f), Quaternion.Euler(0f, 100f, 0f));

            return receptionist;
        }

        internal static void BuildDirector(Transform root, PlayerRig rig, DialogueTrigger receptionist, HQDressingProfile profile)
        {
            // Arrival camera: inside the lobby, filming Alex as he walks through the doors.
            CinemachineCamera arrival = new GameObject("Cam_Arrival").AddComponent<CinemachineCamera>();
            arrival.transform.position = new Vector3(4.2f, 1.8f, 4.5f);
            arrival.transform.rotation = Quaternion.LookRotation(new Vector3(-4.2f, 0f, -8f));
            arrival.LookAt = rig.CameraTarget;
            arrival.gameObject.AddComponent<CinemachineRotationComposer>();
            LensSettings lens = arrival.Lens;
            lens.FieldOfView = 40f;
            arrival.Lens = lens;
            arrival.enabled = false;

            GameObject go = new GameObject("ChapterOneDirector");
            go.transform.SetParent(root, false);
            ChapterOneDirector director = go.AddComponent<ChapterOneDirector>();
            AudioSource sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.ignoreListenerPause = true;

            EditorUtil.SetRef(director, "playerMovement", rig.Movement);
            EditorUtil.SetRef(director, "cameraManager", rig.CameraManager);
            EditorUtil.SetRef(director, "arrivalCamera", arrival);
            EditorUtil.SetRef(director, "receptionistDialogue", StoryDataCreator.LoadDialogue("DLG_Ch1_Receptionist"));
            EditorUtil.SetRef(director, "receptionist", receptionist);
            EditorUtil.SetRef(director, "endingDialogue", StoryDataCreator.LoadDialogue("DLG_Ch1_Ending"));
            EditorUtil.SetRef(director, "sfxSource", sfx);

            var fader = Object.FindAnyObjectByType<Cybertrace.UI.ScreenFader>();
            if (fader != null) EditorUtil.SetBool(fader, "startBlack", true); // no flash of the scene before the opening

            // Sounds are connected by WireAudio().
        }

        internal static DialogueTrigger NpcSpot(Transform parent, string name, Vector3 position, float yaw, string displayName,
                                               DialogueData dialogue, DialogueData repeat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.35f;
            DialogueTrigger trigger = go.AddComponent<DialogueTrigger>();
            EditorUtil.SetString(trigger, "actionLabel", "Talk to");
            EditorUtil.SetString(trigger, "displayName", displayName);
            EditorUtil.SetRef(trigger, "dialogue", dialogue);
            if (repeat != null) EditorUtil.SetRef(trigger, "repeatDialogue", repeat);
            return trigger;
        }

        internal static ComputerTerminal Terminal(Transform parent, string name, Vector3 position, Vector3 colliderSize,
                                                 string displayName, string terminalName, string user, params TerminalEntry[] entries)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<BoxCollider>().size = colliderSize;
            ComputerTerminal terminal = go.AddComponent<ComputerTerminal>();
            EditorUtil.SetString(terminal, "actionLabel", "Use");
            EditorUtil.SetString(terminal, "displayName", displayName);
            EditorUtil.SetString(terminal, "terminalName", terminalName);
            EditorUtil.SetString(terminal, "userName", user);

            // Entries are plain serializable classes: write them through SerializedObject.
            SerializedObject so = new SerializedObject(terminal);
            SerializedProperty list = so.FindProperty("entries");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("title").stringValue = entries[i].title;
                e.FindPropertyRelative("content").stringValue = entries[i].content;
                e.FindPropertyRelative("requiresEvidenceId").stringValue = entries[i].requiresEvidenceId ?? "";
                e.FindPropertyRelative("lockedText").stringValue = entries[i].lockedText ?? "ACCESS DENIED";
                e.FindPropertyRelative("grantsEvidence").objectReferenceValue = entries[i].grantsEvidence;
                e.FindPropertyRelative("setsFlag").stringValue = entries[i].setsFlag ?? "";
                e.FindPropertyRelative("requiresFlag").stringValue = entries[i].requiresFlag ?? "";
                e.FindPropertyRelative("puzzleId").stringValue = entries[i].puzzleId ?? "";
                e.FindPropertyRelative("intrusionText").stringValue = entries[i].intrusionText ?? "";
                e.FindPropertyRelative("intrusionSetsFlag").stringValue = entries[i].intrusionSetsFlag ?? "";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return terminal;
        }

        internal static EvidenceItem EvidenceSpot(Transform parent, string name, Vector3 position, Vector3 colliderSize,
                                                 EvidenceData evidence, string verb, string displayName, bool hide)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.isTrigger = true; // the ray still finds it; the player doesn't bump into it
            EvidenceItem item = go.AddComponent<EvidenceItem>();
            EditorUtil.SetRef(item, "evidence", evidence);
            EditorUtil.SetString(item, "actionLabel", verb);
            EditorUtil.SetString(item, "displayName", displayName);
            EditorUtil.SetBool(item, "hideWhenCollected", hide);
            return item;
        }

        // ================================================================== Dressing (furniture & characters)

        [MenuItem("CYBERTRACE/Apply HQ Dressing", priority = 21)]
        public static void ApplyDressingMenu()
        {
            HQDressingProfile profile = GetOrCreateProfile();
            if (!HeadquartersIsOpen())
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Open the Headquarters scene first.", "OK");
                return;
            }
            ApplyDressing(profile);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("CYBERTRACE: dressing applied. Save the scene, then Generate Lighting.");
        }

        /// <summary>True when the open scene is Headquarters (or a new, unsaved build of it).</summary>
        internal static bool HeadquartersIsOpen()
        {
            string path = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            return GameObject.Find("Dressing") != null && (string.IsNullOrEmpty(path) || path == ScenePath);
        }

        public static void ApplyDressing(HQDressingProfile p)
        {
            // The office furniture and people belong to Headquarters only. Other scenes (AILab, ServerRoom)
            // also have a "Dressing" group, so never dress them by accident.
            if (!HeadquartersIsOpen())
            {
                Debug.Log("CYBERTRACE: saved to the HQ_Dressing profile. Open Headquarters and run Apply HQ Dressing to see it there.");
                return;
            }
            // Alex: re-attach the model saved by Characters > 2, so a rebuilt player is never a capsule.
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && p.alexModel != null) CharacterSetupTool.AttachAlex(player, p.alexModel);

            GameObject rootGO = GameObject.Find("Dressing");
            if (rootGO == null) rootGO = new GameObject("Dressing");
            Transform root = rootGO.transform;
            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);

            // Built-in counters hide when a real prefab is assigned
            SetActiveIfFound("ReceptionCounter (built-in)", p.receptionDesk == null);
            SetActiveIfFound("GuardDesk (built-in)", p.securityDesk == null);

            // Reception
            Place(root, p.receptionDesk, new Vector3(-4f, 0f, 8f), 0f);
            Place(root, p.sofa, new Vector3(5.2f, 0f, 3.6f), -90f);
            Place(root, p.sofa, new Vector3(5.2f, 0f, 7.2f), -90f);
            Place(root, p.coffeeTable, new Vector3(3.9f, 0f, 5.4f), 0f);
            Place(root, p.plant, new Vector3(6.3f, 0f, 0.8f), 0f);
            Place(root, p.plant, new Vector3(-6.3f, 0f, 0.8f), 0f);
            Place(root, p.plant, new Vector3(6.3f, 0f, 11.2f), 0f);
            Place(root, p.plant, new Vector3(-1.9f, 0f, 11.5f), 0f);
            Place(root, p.wallScreen, new Vector3(6.88f, 2.2f, 9.5f), -90f);
            Place(root, p.monitor, new Vector3(-3.4f, 1.15f, 8.2f), 0f);

            // Checkpoint
            Place(root, p.securityDesk, new Vector3(-2.7f, 0f, 15.5f), -90f);
            Place(root, p.turnstile, new Vector3(-1.6f, 0f, 14f), 0f);
            Place(root, p.turnstile, new Vector3(1.6f, 0f, 14f), 0f);
            Place(root, p.monitor, new Vector3(-2.6f, 1.05f, 15.5f), -90f);
            Place(root, p.plant, new Vector3(3.5f, 0f, 17.4f), 0f);

            // Meeting rooms
            for (int i = 0; i < 2; i++)
            {
                float zc = 24f + i * 8f;
                Place(root, p.meetingTable, new Vector3(4.25f, 0f, zc), 90f);
                for (int c = -1; c <= 1; c++)
                {
                    Place(root, p.officeChair, new Vector3(3.3f, 0f, zc + c * 1.1f), 90f);
                    Place(root, p.officeChair, new Vector3(5.2f, 0f, zc + c * 1.1f), -90f);
                }
                Place(root, p.plant, new Vector3(6.5f, 0f, zc - 3.4f), 0f);
            }
            Place(root, p.plant, new Vector3(-1.1f, 0f, 37.4f), 0f);

            // CEO office (desk faces the door; Adrian sat on the window side)
            // Empty slots here get free Poly Haven models (the crime scene must never be a bare room).
            var ceoReport = new System.Text.StringBuilder();
            GameObject deskPrefab = p.executiveDesk != null ? p.executiveDesk : PolishTool.CeoFallback("Desk", ceoReport);
            GameObject ceoSofa = p.sofa != null ? p.sofa : PolishTool.CeoFallback("Sofa", ceoReport);
            GameObject ceoTable = p.coffeeTable != null ? p.coffeeTable : PolishTool.CeoFallback("CoffeeTable", ceoReport);
            GameObject ceoShelf = p.bookshelf != null ? p.bookshelf : PolishTool.CeoFallback("Bookshelf", ceoReport);
            GameObject ceoCabinet = p.cabinet != null ? p.cabinet : PolishTool.CeoFallback("Cabinet", ceoReport);
            GameObject ceoChair = p.executiveChair != null ? p.executiveChair : p.officeChair;
            if (ceoReport.Length > 0) Debug.Log("CYBERTRACE: CEO office furniture made from Poly Haven (CC0):\n" + ceoReport);

            GameObject ceoDesk = Place(root, deskPrefab, new Vector3(0f, 0f, 43.2f), 0f);
            Place(root, ceoChair, new Vector3(0.4f, 0f, 44.4f), 150f); // pushed back, turned
            // Things on the desk sit on its real top. No desk = leave them out (they would float over Adrian's body).
            float deskTop = TopOf(ceoDesk);
            if (deskTop > 0.3f)
            {
                Place(root, p.monitor, new Vector3(0f, deskTop, 43.45f), 0f);
                Place(root, p.keyboard, new Vector3(0f, deskTop, 43.75f), 0f);
                Place(root, p.deskLamp, new Vector3(0.7f, deskTop, 43.3f), 200f);
                Place(root, p.paperStack, new Vector3(-0.75f, deskTop, 43.3f), 15f);
                LiftNoteOntoDesk(deskTop);
            }
            Place(root, ceoShelf, new Vector3(-4.65f, 0f, 41f), 90f);
            Place(root, ceoShelf, new Vector3(-4.65f, 0f, 43f), 90f);
            Place(root, ceoCabinet, new Vector3(-4.6f, 0f, 45.2f), 90f);
            // Sofa against the east wall, facing into the office (checked from the model: back to the wall).
            PolishTool.TurnBackTo(Place(root, ceoSofa, new Vector3(4.5f, 0f, 40.6f), -90f), Vector3.right);
            Place(root, ceoTable, new Vector3(3.3f, 0f, 40.6f), p.coffeeTable != null ? 0f : 90f); // ours: long side along the sofa
            Place(root, p.drinksCart, new Vector3(4.4f, 0f, 44.6f), -90f);
            Place(root, p.plant, new Vector3(4.5f, 0f, 38.5f), 0f);
            Place(root, p.plant, new Vector3(-4.5f, 0f, 38.5f), 0f);
            Place(root, p.officeChair, new Vector3(-0.5f, 0f, 41.9f), 0f);
            Place(root, p.officeChair, new Vector3(0.6f, 0f, 41.9f), -10f);
            GameObject tumbler = Place(root, p.tumbler, new Vector3(1.75f, 0.04f, 42.55f), 0f);
            if (tumbler != null) tumbler.transform.rotation = Quaternion.Euler(90f, 35f, 0f); // tipped over
            GameObject usbModel = Place(root, p.usbDrive, new Vector3(0.55f, 0.62f, 43.65f), 30f);
            if (usbModel != null) foreach (Collider c in usbModel.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            // Characters
            PlaceCharacter("NPC_Receptionist", p.receptionist);
            PlaceCharacter("NPC_SecurityGuard", p.securityGuard);
            PlaceCharacter("AdrianCross_BodySpot", p.adrianBody);

            // Chapter 2 and 4 rooms (only if they have been added)
            HeadquartersChapter2Builder.ApplyChapter2Dressing(root, p);
            HeadquartersChapter4Builder.ApplyChapter4Dressing(root, p);

            // Polish: seated staff, cups/tea/notepads on tables, darker mood lighting (needs the rooms above)
            PolishTool.ApplyPolishDressing(root, p);
            PolishTool.TuneOpenScene();
        }

        /// <summary>
        /// E02 (handwritten note) lies ON the desk whatever its height: a taller desk used to swallow the paper and its
        /// pick-up box. The box is also made a bit bigger so it's easy to aim at.
        /// </summary>
        private static void LiftNoteOntoDesk(float deskTop)
        {
            foreach (EvidenceItem item in Object.FindObjectsByType<EvidenceItem>(FindObjectsInactive.Include))
            {
                if (item.name != "Evidence_E02_Note") continue;
                Vector3 pos = item.transform.position;
                item.transform.position = new Vector3(pos.x, deskTop + 0.03f, pos.z);
                BoxCollider box = item.GetComponent<BoxCollider>();
                if (box != null) { box.size = new Vector3(0.4f, 0.14f, 0.35f); box.center = new Vector3(0f, 0.03f, 0f); }
                Transform paper = item.transform.Find("Paper");
                if (paper != null)
                {
                    paper.localPosition = new Vector3(0f, -0.022f, 0f); // 8 mm above the desk top: never z-fights or hides
                    paper.localScale = new Vector3(0.21f, 0.297f, 1f);  // A4 sheet, easy to spot
                }
            }
        }

        /// <summary>Highest point of an object's meshes (e.g. a desk top), or -1 if there is none.</summary>
        private static float TopOf(GameObject go)
        {
            if (go == null) return -1f;
            float top = -1f;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }

        internal static GameObject Place(Transform root, GameObject prefab, Vector3 position, float yaw)
        {
            if (prefab == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (Transform child in instance.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            return instance;
        }

        internal static void PlaceCharacter(string spotName, GameObject prefab)
        {
            GameObject spot = GameObject.Find(spotName);
            if (spot == null) return;
            Transform old = spot.transform.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (prefab == null) return;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, spot.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
        }

        internal static void SetActiveIfFound(string name, bool active)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == name) t.gameObject.SetActive(active);
        }

        // ================================================================== Geometry helpers

        internal static Transform Group(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>Architectural box (floor slab, wall, trim) with collider and static flags for baking.</summary>
        internal static GameObject Box(Transform parent, string name, Vector3 centre, Vector3 size, Material material, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = centre;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        /// <summary>Wall running along X at a fixed Z, with optional doorway openings (from x, to x, opening height).</summary>
        internal static void WallAlongX(Transform parent, string name, float x0, float x1, float z, float height, Material material,
                                       params (float from, float to, float openHeight)[] openings)
        {
            float cursor = x0;
            foreach (var o in openings)
            {
                if (o.from > cursor) Box(parent, name, new Vector3((cursor + o.from) * 0.5f, height * 0.5f, z), new Vector3(o.from - cursor, height, Wall), material);
                float headerH = height - o.openHeight;
                if (headerH > 0.01f)
                    Box(parent, name + "_Header", new Vector3((o.from + o.to) * 0.5f, o.openHeight + headerH * 0.5f, z), new Vector3(o.to - o.from, headerH, Wall), material);
                cursor = o.to;
            }
            if (x1 > cursor) Box(parent, name, new Vector3((cursor + x1) * 0.5f, height * 0.5f, z), new Vector3(x1 - cursor, height, Wall), material);
        }

        internal static void WallAlongZ(Transform parent, string name, float z0, float z1, float x, float height, Material material)
        {
            Box(parent, name, new Vector3(x, height * 0.5f, (z0 + z1) * 0.5f), new Vector3(Wall, height, z1 - z0), material);
        }

        /// <summary>Glass wall along X with metal mullions every ~2 m and an optional open doorway.</summary>
        internal static void GlassFacadeZ(Transform parent, float x0, float x1, float z, float height, float doorFrom, float doorTo)
        {
            Transform t = Group(parent, "GlassFacade");
            bool hasDoor = doorTo > doorFrom;
            float cursor = x0;
            if (hasDoor)
            {
                GlassPanel(t, cursor, doorFrom, z, height);
                // Header above the doors
                Box(t, "DoorHeader", new Vector3((doorFrom + doorTo) * 0.5f, 2.7f + (height - 2.7f) * 0.5f, z), new Vector3(doorTo - doorFrom, height - 2.7f, 0.03f), mGlass);
                Box(t, "DoorHeaderFrame", new Vector3((doorFrom + doorTo) * 0.5f, 2.7f, z), new Vector3(doorTo - doorFrom, 0.08f, 0.12f), mMetal);
                cursor = doorTo;
            }
            GlassPanel(t, cursor, x1, z, height);

            // Mullions and top/bottom frames
            for (float x = x0; x <= x1 + 0.01f; x += 2f)
            {
                if (hasDoor && x > doorFrom + 0.05f && x < doorTo - 0.05f) continue;
                Box(t, "Mullion", new Vector3(x, height * 0.5f, z), new Vector3(0.08f, height, 0.12f), mMetal);
            }
            Box(t, "FrameBottom", new Vector3((x0 + x1) * 0.5f, 0.04f, z), new Vector3(x1 - x0, 0.08f, 0.12f), mMetal, false);
            Box(t, "FrameTop", new Vector3((x0 + x1) * 0.5f, height - 0.04f, z), new Vector3(x1 - x0, 0.08f, 0.12f), mMetal, false);
            if (hasDoor)
            {
                Box(t, "DoorFrame_L", new Vector3(doorFrom, 1.35f, z), new Vector3(0.08f, 2.7f, 0.12f), mMetal);
                Box(t, "DoorFrame_R", new Vector3(doorTo, 1.35f, z), new Vector3(0.08f, 2.7f, 0.12f), mMetal);
                // Sliding doors, parked open beside the opening
                Box(t, "SlidingDoor_L", new Vector3(doorFrom - 0.75f, 1.35f, z - 0.1f), new Vector3(1.5f, 2.7f, 0.03f), mGlass);
                Box(t, "SlidingDoor_R", new Vector3(doorTo + 0.75f, 1.35f, z - 0.1f), new Vector3(1.5f, 2.7f, 0.03f), mGlass);
            }
        }

        internal static void GlassPanel(Transform t, float a, float b, float z, float height)
        {
            if (b - a < 0.05f) return;
            Box(t, "Glass", new Vector3((a + b) * 0.5f, height * 0.5f, z), new Vector3(b - a, height, 0.03f), mGlass);
        }

        /// <summary>Glass partition along Z (corridor into meeting rooms) with framed glass doors.</summary>
        internal static void GlassPartitionAlongZ(Transform parent, float z0, float z1, float x, float height)
        {
            Transform t = Group(parent, "GlassPartition");
            Box(t, "Glass", new Vector3(x, height * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.03f, height, z1 - z0), mGlass);
            for (float z = z0; z <= z1 + 0.01f; z += 2f)
                Box(t, "Mullion", new Vector3(x, height * 0.5f, z), new Vector3(0.1f, height, 0.06f), mMetal);
            Box(t, "FrameTop", new Vector3(x, height - 0.03f, (z0 + z1) * 0.5f), new Vector3(0.1f, 0.06f, z1 - z0), mMetal, false);
            Box(t, "FrameBottom", new Vector3(x, 0.03f, (z0 + z1) * 0.5f), new Vector3(0.1f, 0.06f, z1 - z0), mMetal, false);
            // Frosted privacy band
            Box(t, "FrostBand", new Vector3(x - 0.02f, 1.3f, (z0 + z1) * 0.5f), new Vector3(0.005f, 0.35f, z1 - z0),
                EditorUtil.Glass("HQ_FrostedGlass", new Color(0.9f, 0.95f, 0.97f, 0.55f), 0.4f), false);
        }

        /// <summary>
        /// Crisp world-space text (logo, signs) using a small world canvas.
        /// yaw = the direction the READER looks (a canvas reads correctly from behind its forward axis).
        /// </summary>
        internal static void WorldText(Transform parent, string name, string content, Vector3 position, float yaw,
                                      float widthMetres, float heightMetres, int fontSize, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rect = (RectTransform)go.transform;
            const float pixelsPerMetre = 100f;
            rect.sizeDelta = new Vector2(widthMetres * pixelsPerMetre, heightMetres * pixelsPerMetre);
            rect.position = position;
            rect.rotation = Quaternion.Euler(0f, yaw, 0f);
            rect.localScale = Vector3.one / pixelsPerMetre;

            Text text = Cybertrace.UI.UIFactory.CreateText("Text", go.transform, content, fontSize, TextAnchor.MiddleCenter, color, FontStyle.Bold);
            Cybertrace.UI.UIFactory.Stretch(text.rectTransform);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ================================================================== Small generated meshes

        internal static Mesh ShardMesh()
        {
            string path = $"{GeneratedFolder}/Mesh_GlassShard.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            EditorUtil.EnsureFolder(GeneratedFolder);
            mesh = new Mesh { name = "GlassShard" };
            mesh.vertices = new[]
            {
                new Vector3(-0.03f, 0f, -0.02f), new Vector3(0.035f, 0f, -0.01f), new Vector3(0.0f, 0f, 0.045f),
                new Vector3(0.0f, 0.006f, 0.005f),
            };
            mesh.triangles = new[] { 0, 3, 1, 1, 3, 2, 2, 3, 0, 0, 1, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static Mesh MarkerMesh()
        {
            string path = $"{GeneratedFolder}/Mesh_EvidenceMarker.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            EditorUtil.EnsureFolder(GeneratedFolder);
            // Folded "tent" card: two sloped faces, 12 cm wide, 11 cm tall.
            const float w = 0.06f, d = 0.045f, h = 0.11f;
            mesh = new Mesh { name = "EvidenceMarker" };
            mesh.vertices = new[]
            {
                // front face
                new Vector3(-w, 0f, -d), new Vector3(w, 0f, -d), new Vector3(w, h, 0f), new Vector3(-w, h, 0f),
                // back face
                new Vector3(w, 0f, d), new Vector3(-w, 0f, d), new Vector3(-w, h, 0f), new Vector3(w, h, 0f),
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
