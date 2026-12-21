using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using Cybertrace.Cameras;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.Story;
using static Cybertrace.EditorTools.HeadquartersBuilder;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Builds the AILab scene for Chapter 5 (DEADLOCK: The Final Truth), and adds the epilogue to Headquarters.
    /// Entry corridor -> dark laboratory: glowing AI core, central DEADLOCK terminal, server archive (west),
    /// Adrian's archive cabinet + investigation archive (east), purge console and security locker (north).
    /// Layout (metres, +Z north): corridor x[-1.5,1.5] z[-5,0], lab x[-9,9] z[0,18].
    /// Reuses the HQ materials/helpers, the ServerRoom consoles, racks and doors, and the HQ_Dressing profile.
    /// </summary>
    public static class AILabBuilder
    {
        public const string ScenePath = "Assets/Scenes/Levels/AILab.unity";
        private const float H = 4.2f;
        private const float DoorH = 2.3f;
        private const string GunshotPath = "Assets/Audio/SFX/sfx_gunshot.wav";

        private static Material mFloor, mCore, mDarkWall;

        [MenuItem("CYBERTRACE/Build AI Lab (Chapter 5)", priority = 24)]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("CYBERTRACE", "Rebuild AILab? Manual changes to that scene will be lost.", "Rebuild", "Cancel"))
                return;

            TestSceneBuilder.CreateFolderStructure();
            StoryDataCreator.CreateChapterOne();
            StoryDataCreator.CreateChapterTwo();
            StoryDataCreator.CreateChapterThree();
            StoryDataCreator.CreateChapterFour();
            StoryDataCreator.CreateChapterFive();
            HQDressingProfile profile = GetOrCreateProfile();

            // The epilogue plays in Headquarters: add it there first (opens, edits and saves that scene).
            bool epilogue = AddEpilogueToHeadquartersScene(profile);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadMaterials(profile);
            mFloor = EditorUtil.Lit("LAB_Floor", new Color(0.09f, 0.1f, 0.12f), 0.85f, 0.25f);
            mDarkWall = EditorUtil.Lit("LAB_Wall", new Color(0.07f, 0.09f, 0.13f), 0.35f, 0.1f);
            mCore = EditorUtil.Emissive("LAB_CoreGlow", new Color(0f, 0.8f, 0.85f), 3f);
            SetupSkyAndAmbient(profile);
            RenderSettings.ambientIntensity = 0.35f; // a dark room: the glow does the work

            Transform architecture = new GameObject("Architecture").transform;
            BuildCorridor(Group(architecture, "EntryCorridor"));
            BuildLab(Group(architecture, "Laboratory"));
            BoxUVMapper.Apply(architecture, TexturedMaterials(architecture));

            FacilityAlarm alarm = BuildLighting();
            BuildProbes();
            BuildPostProcessing();

            PlayerRig rig = PlayerRigBuilder.Create(new Vector3(0f, 0.05f, 1.4f), 0f);
            UniversalAdditionalCameraData camData = rig.MainCamera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            GameplaySystemsInstaller.Install();
            Transform gameplay = new GameObject("Gameplay").transform;
            BuildGameplay(gameplay, rig, alarm, profile);
            WireAudio(profile);
            GameObject ambience = GameObject.Find("Audio_OfficeAmbience");
            if (ambience != null) ambience.GetComponent<AudioSource>().volume = 0.06f; // near silence: the lab hums

            new GameObject("Dressing");
            ApplyCharacters(profile);

            PolishTool.TuneOpenScene();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorUtil.AddSceneToBuild(ScenePath);
            Debug.Log("CYBERTRACE: AILab built" + (epilogue ? " and the epilogue added to Headquarters." : ". Build Headquarters first for the epilogue.") +
                      " Save, then Generate Lighting.");
        }

        // ================================================================== Architecture

        private static void BuildCorridor(Transform t)
        {
            const float h = 3f;
            Box(t, "Floor", new Vector3(0f, -0.1f, -2.5f), new Vector3(3f, 0.2f, 5f), mFloor);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, -2.5f), new Vector3(3f, 0.1f, 5f), mCeiling);
            WallAlongZ(t, "Wall_W", -5f, 0f, -1.5f, h, mDarkWall);
            WallAlongZ(t, "Wall_E", -5f, 0f, 1.5f, h, mDarkWall);
            WallAlongX(t, "Wall_S", -1.5f, 1.5f, -5f, h, mDarkWall);
            Box(t, "LightStrip", new Vector3(0f, h - 0.01f, -2.5f), new Vector3(0.2f, 0.02f, 4f), mPanel, false);
            WorldText(t, "Sign", "AI RESEARCH LABORATORY  \u2022  LEVEL 5 CLEARANCE", new Vector3(0f, 2.6f, -0.12f), 0f, 2.8f, 0.3f, 16, new Color(0.9f, 0.25f, 0.3f));
        }

        private static void BuildLab(Transform t)
        {
            Box(t, "Floor", new Vector3(0f, -0.1f, 9f), new Vector3(18f, 0.2f, 18f), mFloor);
            Box(t, "Ceiling", new Vector3(0f, H + 0.05f, 9f), new Vector3(18f, 0.1f, 18f), mCeiling);
            WallAlongX(t, "Wall_S", -9f, 9f, 0f, H, mDarkWall, (-0.8f, 0.8f, DoorH));
            WallAlongX(t, "Wall_N", -9f, 9f, 18f, H, mAccent);
            WallAlongZ(t, "Wall_W", 0f, 18f, -9f, H, mDarkWall);
            WallAlongZ(t, "Wall_E", 0f, 18f, 9f, H, mDarkWall);

            // Teal floor strips leading to the core, red strip under the north wall
            Box(t, "TealStrip_W", new Vector3(-1.4f, 0.03f, 4f), new Vector3(0.04f, 0.03f, 6f), mTeal, false);
            Box(t, "TealStrip_E", new Vector3(1.4f, 0.03f, 4f), new Vector3(0.04f, 0.03f, 6f), mTeal, false);
            Box(t, "RedStrip_N", new Vector3(0f, 0.03f, 17.85f), new Vector3(17.6f, 0.03f, 0.04f), mRed, false);
            for (int i = 0; i < 4; i++)
                Box(t, "CeilingStrip", new Vector3(-6f + i * 4f, H - 0.01f, 9f), new Vector3(0.15f, 0.02f, 14f), mPanel, false);

            // ---- The AI core: platform, glass column, glowing heart
            Transform core = Group(t, "AICore");
            Cylinder(core, "Platform", new Vector3(0f, 0.05f, 10.5f), new Vector3(5f, 0.05f, 5f), mMetal, true);
            Cylinder(core, "PlatformRing", new Vector3(0f, 0.11f, 10.5f), new Vector3(4.2f, 0.01f, 4.2f), mTeal, false);
            Cylinder(core, "GlassColumn", new Vector3(0f, 1.95f, 10.5f), new Vector3(1.8f, 1.85f, 1.8f), mGlass, true);
            Cylinder(core, "CoreGlow", new Vector3(0f, 1.95f, 10.5f), new Vector3(0.55f, 1.75f, 0.55f), mCore, false);
            Cylinder(core, "CapTop", new Vector3(0f, 3.85f, 10.5f), new Vector3(2.1f, 0.06f, 2.1f), mMetal, false);
            WorldText(core, "CoreLabel", "DEADLOCK  CORE", new Vector3(0f, 4.0f, 9.4f), 0f, 2.4f, 0.3f, 22, new Color(0f, 0.85f, 0.85f));

            // ---- Central terminal desk (three screens facing the player, who stands south of it)
            Transform desk = Group(t, "CentralTerminal");
            Box(desk, "Desk", new Vector3(0f, 0.375f, 7.7f), new Vector3(2.6f, 0.75f, 0.7f), mMetal);
            Box(desk, "DeskTop", new Vector3(0f, 0.77f, 7.65f), new Vector3(2.7f, 0.04f, 0.85f), mWhiteSolid);
            for (int i = -1; i <= 1; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * -18f, 0f);
                Vector3 c = new Vector3(i * 0.72f, 1.08f, 7.85f - Mathf.Abs(i) * 0.1f);
                GameObject bezel = Box(desk, "MonitorBezel", c, new Vector3(0.66f, 0.42f, 0.03f), mMetal, false);
                GameObject screen = Box(desk, "MonitorScreen", c + turn * new Vector3(0f, 0f, -0.017f), new Vector3(0.62f, 0.38f, 0.005f), mScreen, false);
                bezel.transform.rotation = turn;
                screen.transform.rotation = turn;
                Box(desk, "MonitorStand", new Vector3(c.x, 0.86f, c.z + 0.04f), new Vector3(0.06f, 0.16f, 0.06f), mMetal, false);
            }

            // ---- North wall: big status screen
            Box(t, "WallScreen_Frame", new Vector3(0f, 2.6f, 17.89f), new Vector3(6.2f, 2.3f, 0.02f), mMetal, false);
            Box(t, "WallScreen", new Vector3(0f, 2.6f, 17.87f), new Vector3(6f, 2.1f, 0.02f), mScreen, false);
            WorldText(t, "WallScreenTitle", "DEADLOCK  \u2022  ADAPTIVE DEFENCE SYSTEM  \u2022  A. CROSS", new Vector3(0f, 3.95f, 17.86f), 0f, 6f, 0.3f, 22, new Color(0f, 0.85f, 0.85f));

            // ---- West: server archive (rack wall, gap for its console)
            Transform racks = Group(t, "ServerArchive");
            for (int i = 0; i < 20; i++)
            {
                float z = 2.4f + i * 0.64f;
                if (z > 7.9f && z < 10.6f) continue; // the archive console stands here
                ServerRoomBuilder.Rack(racks, new Vector3(-8.45f, 0f, z), true, i + 70);
            }
            WorldText(t, "Sign_ServerArchive", "SERVER ARCHIVE", new Vector3(-8.88f, 3.2f, 9.2f), -90f, 2f, 0.3f, 18, new Color(0.8f, 0.85f, 0.9f));

            // ---- East: Adrian's archive cabinet
            Transform cabinet = Group(t, "AdrianArchive");
            Box(cabinet, "Cabinet", new Vector3(8.55f, 1.0f, 11.2f), new Vector3(0.7f, 2.0f, 1.8f), mWood);
            for (int d = 0; d < 4; d++)
                Box(cabinet, "DrawerLine", new Vector3(8.19f, 0.45f + d * 0.45f, 11.2f), new Vector3(0.01f, 0.015f, 1.7f), mMetal, false);
            WorldText(cabinet, "Label", "A. CROSS  \u2022  PRIVATE", new Vector3(8.18f, 2.2f, 11.2f), 90f, 1.6f, 0.25f, 14, new Color(0.9f, 0.85f, 0.75f));
            WorldText(t, "Sign_Investigation", "INVESTIGATION ARCHIVE", new Vector3(8.88f, 3.2f, 4.6f), 90f, 2.4f, 0.3f, 18, new Color(0.8f, 0.85f, 0.9f));

            // ---- North-west purge console area, north-east security locker
            Box(t, "PurgeWarning", new Vector3(-4.5f, 2.35f, 17.88f), new Vector3(1.4f, 0.3f, 0.02f), mRed, false);
            WorldText(t, "PurgeText", "DATA PURGE CONTROL", new Vector3(-4.5f, 2.35f, 17.86f), 0f, 1.4f, 0.3f, 14, Color.white);
            Transform locker = Group(t, "SecurityLocker");
            Box(locker, "Locker", new Vector3(5.5f, 1.0f, 17.55f), new Vector3(1.2f, 2.0f, 0.6f), mMetal);
            Box(locker, "Stripe", new Vector3(5.5f, 1.6f, 17.24f), new Vector3(1.1f, 0.05f, 0.01f), mRed, false);
            WorldText(locker, "Label", "SECURITY", new Vector3(5.5f, 2.15f, 17.23f), 0f, 1.2f, 0.25f, 14, new Color(0.8f, 0.85f, 0.9f));
        }

        /// <summary>Cylinder piece of architecture (static, baked).</summary>
        private static GameObject Cylinder(Transform parent, string name, Vector3 centre, Vector3 scale, Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = centre;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        // ================================================================== Lighting

        /// <summary>Dark lab lit by the core and the screens. Room lights are Mixed so the purge alarm can dim them.</summary>
        private static FacilityAlarm BuildLighting()
        {
            Transform t = new GameObject("Lighting").transform;
            var room = new List<Light>();
            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 2; z++)
                    room.Add(NewLight(t, "Lab_Light", LightType.Point, new Vector3(-4.5f + x * 9f, 3.9f, 5f + z * 8f),
                                      new Color(0.8f, 0.88f, 1f), 0.8f, 8f, LightmapBakeType.Mixed));
            room.Add(NewLight(t, "Corridor_Light", LightType.Point, new Vector3(0f, 2.7f, -2.5f), new Color(0.85f, 0.9f, 1f), 0.9f, 5f, LightmapBakeType.Mixed));

            NewLight(t, "Core_Glow", LightType.Point, new Vector3(0f, 1.9f, 10.5f), new Color(0.1f, 0.8f, 0.85f), 2.6f, 8f, LightmapBakeType.Baked);
            NewLight(t, "Terminal_Glow", LightType.Point, new Vector3(0f, 1.3f, 7.1f), new Color(0.2f, 0.7f, 0.85f), 0.9f, 3f, LightmapBakeType.Baked);
            NewLight(t, "ArchiveGlow_W", LightType.Point, new Vector3(-7.6f, 1.3f, 9f), new Color(0.1f, 0.75f, 0.8f), 1.1f, 6f, LightmapBakeType.Baked);
            NewLight(t, "Investigation_Glow", LightType.Point, new Vector3(7.5f, 1.5f, 4.6f), new Color(0.2f, 0.6f, 0.75f), 0.6f, 3f, LightmapBakeType.Baked);
            NewLight(t, "Cabinet_Lamp", LightType.Point, new Vector3(7.7f, 2.4f, 11.2f), new Color(1f, 0.85f, 0.65f), 0.7f, 3.5f, LightmapBakeType.Baked);
            NewLight(t, "WallScreen_Glow", LightType.Point, new Vector3(0f, 2.6f, 16.8f), new Color(0.1f, 0.6f, 0.75f), 0.9f, 6f, LightmapBakeType.Baked);
            NewLight(t, "Purge_RedGlow", LightType.Point, new Vector3(-4.5f, 2.2f, 17.2f), new Color(0.9f, 0.12f, 0.15f), 0.6f, 3f, LightmapBakeType.Baked);

            var beacons = new List<Light>();
            Vector3[] beaconSpots = { new Vector3(-4f, 4.05f, 9f), new Vector3(4f, 4.05f, 9f) };
            foreach (Vector3 spot in beaconSpots)
            {
                Light beacon = NewLight(t, "AlarmBeacon", LightType.Spot, spot, new Color(1f, 0.1f, 0.12f), 6f, 14f, LightmapBakeType.Realtime);
                beacon.spotAngle = 70f;
                beacon.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
                beacon.shadows = LightShadows.None;
                beacons.Add(beacon);
                Box(t, "BeaconHousing", spot + Vector3.up * 0.08f, new Vector3(0.18f, 0.12f, 0.18f), mRed, false);
            }

            FacilityAlarm alarm = t.gameObject.AddComponent<FacilityAlarm>();
            EditorUtil.SetRefArray(alarm, "roomLights", room.ToArray());
            EditorUtil.SetRefArray(alarm, "alarmLights", beacons.ToArray());
            return alarm;
        }

        private static void BuildProbes()
        {
            Transform t = new GameObject("Probes").transform;
            var rooms = new List<(string name, Vector3 centre, Vector3 size)>
            {
                ("Corridor", new Vector3(0f, 1.5f, -2.5f), new Vector3(3f, 3f, 5f)),
                ("Laboratory", new Vector3(0f, 2.1f, 9f), new Vector3(18f, 4.2f, 18f)),
            };
            var positions = new List<Vector3>();
            foreach (var room in rooms)
            {
                GameObject probeGO = new GameObject("ReflectionProbe_" + room.name);
                probeGO.transform.SetParent(t, false);
                probeGO.transform.position = room.centre;
                ReflectionProbe probe = probeGO.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = room.size;
                probe.boxProjection = true;

                Vector3 min = room.centre - room.size * 0.5f;
                for (float x = min.x + 1f; x < min.x + room.size.x; x += 2.5f)
                    for (float z = min.z + 1f; z < min.z + room.size.z; z += 2.5f)
                    {
                        positions.Add(new Vector3(x, 0.4f, z));
                        positions.Add(new Vector3(x, 1.8f, z));
                    }
            }
            LightProbeGroup group = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            group.transform.SetParent(t, false);
            group.probePositions = positions.ToArray();
        }

        // ================================================================== Gameplay

        private static void BuildGameplay(Transform root, PlayerRig rig, FacilityAlarm alarm, HQDressingProfile profile)
        {
            EvidenceData e11 = StoryDataCreator.LoadEvidence("E11");
            EvidenceData e12 = StoryDataCreator.LoadEvidence("E12");
            EvidenceData e13 = StoryDataCreator.LoadEvidence("E13");
            EvidenceData e14 = StoryDataCreator.LoadEvidence("E14");

            StoryDoor entrance = ServerRoomBuilder.Door(root, "Door_LabEntrance", "Laboratory door", new Vector3(0f, 0f, 0f), true, 1.6f, false);

            // ---- Central DEADLOCK terminal (E12 behind the configuration puzzle)
            ComputerTerminal central = Terminal(root, "CentralTerminal (E12)", new Vector3(0f, 1.05f, 7.75f), new Vector3(2.3f, 0.5f, 0.3f),
                "central DEADLOCK terminal", "DEADLOCK \u2014 CORE CONTROL", "a.cross",
                new TerminalEntry
                {
                    title = "Original DEADLOCK configuration",
                    puzzleId = ChapterFiveDirector.PuzzleConfig,
                    content = e12 != null ? e12.readableText : "",
                    grantsEvidence = e12,
                },
                new TerminalEntry
                {
                    title = "System status",
                    content = "DEADLOCK CORE v1.0  \u2014  ONLINE\n\n" +
                              "Monitored clients: 214\n" +
                              "Outbound transfers (24 h): <color=#DB3845>3.2 TB</color>\n" +
                              "Configuration last changed: 6 weeks ago (unsigned)\n\n" +
                              "Original configuration archived by A. Cross.",
                });

            // The purge-abort prompt sits in front of the central terminal (only active during the purge).
            GameObject abortGO = new GameObject("PurgeAbort");
            abortGO.transform.SetParent(root, false);
            abortGO.transform.position = new Vector3(0f, 1.05f, 7.45f);
            BoxCollider abortCol = abortGO.AddComponent<BoxCollider>();
            abortCol.isTrigger = true;
            abortCol.size = new Vector3(2.6f, 0.9f, 0.6f);
            ScriptedInteractable abort = abortGO.AddComponent<ScriptedInteractable>();

            // Screens shown at the end (hidden until then)
            GameObject recovered = TextGroup(root, "Screen_ArchiveRecovered", "DEADLOCK SYSTEM \u2014 ARCHIVE RECOVERED\nCASE CLOSED", new Color(0f, 0.9f, 0.85f));
            GameObject corrupted = TextGroup(root, "Screen_ArchiveCorrupted", "DEADLOCK SYSTEM \u2014 ARCHIVE CORRUPTED", new Color(0.95f, 0.25f, 0.3f));

            // ---- Server archive console (E11)
            Terminal(root, "ServerArchive (E11)", ServerRoomBuilder.Console(root, new Vector3(-7.4f, 0f, 9.25f), 90f), new Vector3(0.25f, 0.45f, 0.65f),
                "server archive", "DEADLOCK \u2014 SERVER ARCHIVE", "archive",
                new TerminalEntry { title = "Private relay messages", content = e11 != null ? e11.readableText : "", grantsEvidence = e11 },
                new TerminalEntry
                {
                    title = "Archive index",
                    content = "ARCHIVE INDEX\n\n" +
                              "/archive/original      DEADLOCK source + configuration (A. Cross)\n" +
                              "/archive/relay         private relay mailbox\n" +
                              "/archive/finance       linked to the executive ledger\n\n" +
                              "Retention: permanent. Purge requires executive authorisation.",
                });

            // ---- Investigation archive console (E14, optional)
            Terminal(root, "InvestigationArchive (E14)", ServerRoomBuilder.Console(root, new Vector3(7.4f, 0f, 4.6f), -90f), new Vector3(0.25f, 0.45f, 0.65f),
                "investigation archive", "NEXUS SECURITY \u2014 INVESTIGATION ARCHIVE", "police.liaison",
                new TerminalEntry { title = "Forensic report: CEO office glass", content = e14 != null ? e14.readableText : "", grantsEvidence = e14 },
                new TerminalEntry
                {
                    title = "Case NX-0613",
                    content = "CASE NX-0613 \u2014 DEATH OF DR. ADRIAN CROSS\n\n" +
                              "Status: open\nLead: A. Morgan (independent)\n\n" +
                              "Evidence shared with NEXUS security on request.",
                });

            // ---- Adrian's archive cabinet (E13, optional)
            EvidenceSpot(root, "Evidence_E13_MeetingRecord", new Vector3(8.15f, 1.1f, 11.2f), new Vector3(0.3f, 1.2f, 1.6f),
                e13, "Open", "Adrian's archive cabinet", false);

            // ---- Purge console (Marcus starts the purge here)
            ServerRoomBuilder.Console(root, new Vector3(-4.5f, 0f, 16.9f), 0f);

            // ---- Marcus (fighter model added by Apply Characters)
            GameObject enemyGO = new GameObject("Enemy_Marcus");
            enemyGO.transform.SetParent(root, false);
            enemyGO.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -3.6f), Quaternion.identity);
            CharacterController cc = enemyGO.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            Health health = enemyGO.AddComponent<Health>();
            SerializedObject hso = new SerializedObject(health);
            hso.FindProperty("maxHealth").floatValue = 110f;
            hso.ApplyModifiedPropertiesWithoutUndo();
            EnemyAI enemy = enemyGO.AddComponent<EnemyAI>();
            SerializedObject eso = new SerializedObject(enemy);
            eso.FindProperty("moveSpeed").floatValue = 2.6f;
            eso.FindProperty("damage").floatValue = 13f;
            eso.FindProperty("windup").floatValue = 0.5f;
            eso.ApplyModifiedPropertiesWithoutUndo();

            Transform marcusStop = ServerRoomBuilder.Point(root, "MarcusStopPoint", new Vector3(-1.5f, 0.05f, 2.6f), 0f);
            Transform purgePoint = ServerRoomBuilder.Point(root, "PurgePoint", new Vector3(-4.5f, 0.05f, 15.9f), 0f); // a step back from the console: no pushing into it
            Transform lockerPoint = ServerRoomBuilder.Point(root, "LockerPoint", new Vector3(5.5f, 0.05f, 16.5f), 0f);
            Transform playerFight = ServerRoomBuilder.Point(root, "PlayerFightStart", new Vector3(1.3f, 0.05f, 4.2f), -90f);
            Transform marcusFight = ServerRoomBuilder.Point(root, "MarcusFightStart", new Vector3(-1.3f, 0.05f, 4.2f), 90f);

            // ---- Cinematic camera + shots
            CinemachineCamera cinematic = new GameObject("CinematicCamera").AddComponent<CinemachineCamera>();
            cinematic.transform.SetParent(root, false);
            cinematic.enabled = false;
            Transform shotStart = Shot(root, "TerminalShot_Start", new Vector3(0f, 1.75f, 3.2f), new Vector3(0f, 1.3f, 7.8f));
            Transform shotEnd = Shot(root, "TerminalShot_End", new Vector3(0f, 1.45f, 6.5f), new Vector3(0f, 1.3f, 7.9f));

            // ---- Director + sequencer
            Transform start = ServerRoomBuilder.Point(root, "Ch5_StartPoint", new Vector3(0f, 0.05f, 1.4f), 0f);
            GameObject go = new GameObject("ChapterFiveDirector");
            go.transform.SetParent(root, false);
            ChapterFiveDirector director = go.AddComponent<ChapterFiveDirector>();

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("chapterNumber").intValue = 5;
            SetStrings(so.FindProperty("earlierEvidence"), "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08", "E09", "E10");
            SetStrings(so.FindProperty("earlierFlags"), "ch1_usb_email_read", "ch1_complete", "ch2_research_unlocked", "ch2_complete", "ch3_complete", "ch4_complete");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtil.SetRef(director, "startPoint", start);
            EditorUtil.SetRef(director, "playerMovement", rig.Movement);
            EditorUtil.SetRef(director, "playerLook", rig.Look);
            EditorUtil.SetRef(director, "playerCombat", rig.Root.GetComponent<PlayerCombat>());
            EditorUtil.SetRef(director, "playerAnimator", rig.Root.GetComponent<PlayerAnimator>());
            EditorUtil.SetRef(director, "cameraManager", rig.CameraManager);
            EditorUtil.SetRef(director, "marcus", enemy);
            EditorUtil.SetRef(director, "marcusStopPoint", marcusStop);
            EditorUtil.SetRef(director, "purgePoint", purgePoint);
            EditorUtil.SetRef(director, "lockerPoint", lockerPoint);
            EditorUtil.SetRef(director, "playerFightStart", playerFight);
            EditorUtil.SetRef(director, "marcusFightStart", marcusFight);
            EditorUtil.SetRef(director, "entranceDoor", entrance);
            EditorUtil.SetRef(director, "alarm", alarm);
            EditorUtil.SetRef(director, "centralTerminal", central);
            EditorUtil.SetRef(director, "purgeAbort", abort);
            EditorUtil.SetRef(director, "screenRecovered", recovered);
            EditorUtil.SetRef(director, "screenCorrupted", corrupted);
            EditorUtil.SetRef(director, "cinematicCamera", cinematic);
            EditorUtil.SetRef(director, "terminalShotStart", shotStart);
            EditorUtil.SetRef(director, "terminalShotEnd", shotEnd);
            EditorUtil.SetRef(director, "gunshot", AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotPath));
            var pistolReport = new System.Text.StringBuilder();
            GameObject pistol = PolishTool.MakePistol(pistolReport);
            if (pistol == null) Debug.LogWarning("CYBERTRACE: Alex's pistol was not built.\n" + pistolReport);
            EditorUtil.SetRef(director, "pistolPrefab", pistol);
            EditorUtil.SetRef(director, "bloodParticleMaterial", BloodParticleMaterial());
            EditorUtil.SetRef(director, "bloodPoolMaterial", BloodPoolMaterial());
            foreach (var pair in new[]
            {
                ("intro", "DLG_Ch5_Intro"), ("contractorFound", "DLG_Ch5_ContractorFound"), ("configFound", "DLG_Ch5_ConfigFound"),
                ("meetingFound", "DLG_Ch5_MeetingFound"), ("forensicFound", "DLG_Ch5_ForensicFound"),
                ("confrontation", "DLG_Ch5_Confrontation"), ("purgeStarted", "DLG_Ch5_Purge"), ("purgeStopped", "DLG_Ch5_PurgeStopped"),
                ("purgeFailed", "DLG_Ch5_PurgeFailed"), ("struggle", "DLG_Ch5_Struggle"), ("finalWords", "DLG_Ch5_Final"),
            })
                EditorUtil.SetRef(director, pair.Item1, StoryDataCreator.LoadDialogue(pair.Item2));
            EditorUtil.SetString(director, "sceneAfter", "Headquarters"); // the epilogue plays outside HQ
            if (profile.alarmSound != null) EditorUtil.SetRef(alarm, "alarmClip", profile.alarmSound);

            ChapterSequencer sequencer = new GameObject("ChapterSequencer").AddComponent<ChapterSequencer>();
            sequencer.transform.SetParent(root, false);
            EditorUtil.SetRefArray(sequencer, "chapters", new Object[] { director });
            EditorUtil.SetRef(sequencer, "player", rig.Root.transform);

            var fader = Object.FindAnyObjectByType<Cybertrace.UI.ScreenFader>();
            if (fader != null) EditorUtil.SetBool(fader, "startBlack", true);
        }

        // ================================================================== Blood (ending)

        private const string BloodTexturePath = "Assets/Art/VFX/blood_pool.png";
        private const string VfxMaterials = "Assets/Materials/VFX";

        /// <summary>Dark red unlit particle material for the blood spray (URP Particles/Unlit, opaque so it never sorts wrongly).</summary>
        private static Material BloodParticleMaterial()
        {
            EditorUtil.EnsureFolder(VfxMaterials);
            string path = $"{VfxMaterials}/M_BloodSpray.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader;
            Color c = Color.white; // particle colours (blood red, in ShotEffects) are multiplied by this: keep it white
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Floor blood pool: URP Lit with our own splat texture (Assets/Art/VFX/blood_pool.png, made by script, no
        /// third-party content). Alpha clipping cuts the ragged edge; high smoothness makes it look wet.
        /// </summary>
        private static Material BloodPoolMaterial()
        {
            TextureImporter ti = AssetImporter.GetAtPath(BloodTexturePath) as TextureImporter;
            if (ti != null && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BloodTexturePath);
            Material m = EditorUtil.Lit("BloodPool", new Color(1f, 1f, 1f));
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            else Debug.LogWarning("CYBERTRACE: " + BloodTexturePath + " is missing (unzip the Step 7m zip with Replace).");
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_Metallic", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>World text floating just above the central terminal (reader looks north), in its own hidden group.</summary>
        private static GameObject TextGroup(Transform parent, string name, string content, Color color)
        {
            Transform g = Group(parent, name);
            WorldText(g, "Text", content, new Vector3(0f, 1.62f, 7.95f), 0f, 2.4f, 0.45f, 22, color);
            g.gameObject.SetActive(false);
            return g.gameObject;
        }

        private static Transform Shot(Transform parent, string name, Vector3 position, Vector3 lookAt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            return go.transform;
        }

        private static void SetStrings(SerializedProperty array, params string[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        // ================================================================== Save

        /// <summary>Removes the save file so the next Play starts at Chapter 1 (useful for full play-throughs).</summary>
        [MenuItem("CYBERTRACE/Delete Save Game", priority = 90)]
        public static void DeleteSave()
        {
            Cybertrace.Core.SaveSystem.Delete();
            Debug.Log("CYBERTRACE: save deleted. The next Play starts from Chapter 1 (or Test Start Chapter).");
        }

        // ================================================================== Characters

        [MenuItem("CYBERTRACE/Apply AI Lab Characters", priority = 25)]
        public static void ApplyCharactersMenu()
        {
            if (GameObject.Find("Enemy_Marcus") == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Open the AILab scene first.", "OK");
                return;
            }
            ApplyCharacters(GetOrCreateProfile());
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        /// <summary>Alex (profile's alexModel) and Marcus as a fighter (his Chapter 4 model + the fight animations).</summary>
        public static void ApplyCharacters(HQDressingProfile p)
        {
            CharacterSetupTool.PrepareMixamo(); // re-imports only clips whose settings changed (walk/run fix in Step 7n)
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && p.alexModel != null) CharacterSetupTool.AttachAlex(player, p.alexModel);
            if (player != null)
            {
                // The ending raises Alex's arms with IK (AimPose), which needs IK Pass on his controller.
                Animator alexAnimator = player.GetComponentInChildren<Animator>();
                if (alexAnimator != null)
                    CharacterSetupTool.EnableIKPass(alexAnimator.runtimeAnimatorController as AnimatorController);
            }

            if (p.marcus == null)
                Debug.LogWarning("CYBERTRACE: Marcus is not set up yet, so Chapter 5 uses a stand-in body. Select his Rocketbox .fbx, " +
                                 "run Characters > 0 then 10, then open AILab and run CYBERTRACE > Apply AI Lab Characters.");
            GameObject fighter = FighterVariant(p.marcus, "MarcusReed_Fighter");
            // Saving the controller/prefab can unload the profile object we were given ("has been destroyed"):
            // load it again from disk before writing to it. (This crash stopped Marcus being placed = T-pose.)
            if (p == null) p = GetOrCreateProfile();
            p.marcusFighter = fighter;
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();

            PlaceCharacter("Enemy_Marcus", p.marcusFighter);
            GameObject enemy = GameObject.Find("Enemy_Marcus");
            if (enemy == null) return;
            // Safety net: EnemyAI puts this controller back at runtime if the model's Animator ever has none.
            EditorUtil.SetRef(enemy.GetComponent<EnemyAI>(), "fallbackController",
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Controllers/AC_Marcus.controller"));
            Transform temp = enemy.transform.Find("TempBody (replaced by Marcus)");
            if (p.marcusFighter == null && temp == null)
            {
                GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule); // only until Marcus is set up (Characters > 10)
                capsule.name = "TempBody (replaced by Marcus)";
                Object.DestroyImmediate(capsule.GetComponent<Collider>());
                capsule.transform.SetParent(enemy.transform, false);
                capsule.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                capsule.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
                capsule.GetComponent<Renderer>().sharedMaterial = EditorUtil.Lit("Temp_Marcus", new Color(0.12f, 0.12f, 0.15f));
            }
            else if (p.marcusFighter != null && temp != null) Object.DestroyImmediate(temp.gameObject);
        }

        private static GameObject FighterVariant(GameObject standing, string name) => FighterVariant(standing, name, "AC_Marcus");

        /// <summary>
        /// A fighter copy of a character prefab with its own controller (rebuilt each time, only this prefab uses it):
        /// normal idle when walking/talking, fists up only in the fight. Used for Marcus (Ch5) and the attacker (Ch3).
        /// </summary>
        internal static GameObject FighterVariant(GameObject standing, string name, string controllerName)
        {
            if (standing == null) return null;
            AnimatorController controller = CharacterSetupTool.BuildFighterController(controllerName, true);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(standing);
            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator != null) animator.runtimeAnimatorController = controller;
            foreach (SkinnedMeshRenderer skinned in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = true; // never culled by stale bounds during the fight
            EditorUtil.EnsureFolder("Assets/Prefabs/Characters");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"Assets/Prefabs/Characters/{name}.prefab");
            Object.DestroyImmediate(instance);

            // Check what was saved (a missing controller or avatar = T-pose in Play mode).
            Animator saved = prefab != null ? prefab.GetComponentInChildren<Animator>() : null;
            if (saved == null) Debug.LogError($"CYBERTRACE: {name} has no Animator.");
            else if (saved.runtimeAnimatorController == null) Debug.LogError($"CYBERTRACE: {name} lost its Animator Controller (T-pose).");
            else if (saved.avatar == null || !saved.avatar.isHuman)
                Debug.LogError($"CYBERTRACE: {name}'s model has no Humanoid avatar (T-pose). Select Marcus's .fbx > Rig > Animation Type: Humanoid > Apply.");
            else Debug.Log($"CYBERTRACE: {name} OK (controller {saved.runtimeAnimatorController.name}, avatar {saved.avatar.name}).");
            return prefab;
        }

        // ================================================================== Epilogue (Headquarters)

        /// <summary>Opens Headquarters, adds/updates the epilogue and saves. Returns false if HQ isn't built yet.</summary>
        public static bool AddEpilogueToHeadquartersScene(HQDressingProfile profile)
        {
            if (!File.Exists(HeadquartersBuilder.ScenePath)) return false;
            EditorSceneManager.OpenScene(HeadquartersBuilder.ScenePath, OpenSceneMode.Single);
            bool ok = AddEpilogue(profile);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return ok;
        }

        /// <summary>Epilogue in the open Headquarters scene: outside camera, police lights, EpilogueDirector (chapter 6).</summary>
        public static bool AddEpilogue(HQDressingProfile profile)
        {
            GameObject gameplayGO = GameObject.Find("Gameplay");
            PlayerMovement movement = Object.FindAnyObjectByType<PlayerMovement>();
            if (gameplayGO == null || movement == null) return false;

            GameObject old = GameObject.Find("Epilogue");
            if (old != null) Object.DestroyImmediate(old);
            Transform root = Group(gameplayGO.transform, "Epilogue");

            Transform start = ServerRoomBuilder.Point(root, "Epilogue_StartPoint", new Vector3(0f, 0.05f, 4f), 180f);
            CinemachineCamera cam = new GameObject("EpilogueCamera").AddComponent<CinemachineCamera>();
            cam.transform.SetParent(root, false);
            cam.transform.SetPositionAndRotation(new Vector3(3.4f, 1.7f, -13.5f), Quaternion.LookRotation(new Vector3(0f, 2.4f, 0f) - new Vector3(3.4f, 1.7f, -13.5f)));
            cam.enabled = false;
            Transform camEnd = Shot(root, "EpilogueCamera_End", new Vector3(2.1f, 1.6f, -11f), new Vector3(0f, 1.7f, -3.5f));

            Transform police = Group(root, "PoliceLights");
            PoliceLight(police, new Vector3(-5f, 1.1f, -9.5f), 0f);
            PoliceLight(police, new Vector3(5.8f, 1.1f, -10.5f), 0.5f);
            PoliceLight(police, new Vector3(-8f, 1.1f, -13f), 0.25f);
            police.gameObject.SetActive(false);

            EpilogueDirector director = root.gameObject.AddComponent<EpilogueDirector>();
            SerializedObject so = new SerializedObject(director);
            so.FindProperty("chapterNumber").intValue = 6;
            SetStrings(so.FindProperty("earlierEvidence"), "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08", "E09", "E10", "E11", "E12", "E13", "E14");
            SetStrings(so.FindProperty("earlierFlags"), "ch1_complete", "ch2_complete", "ch3_complete", "ch4_complete", "ch5_complete", "ending_case_closed");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtil.SetRef(director, "startPoint", start);
            EditorUtil.SetRef(director, "playerMovement", movement);
            EditorUtil.SetRef(director, "playerLook", Object.FindAnyObjectByType<PlayerLook>());
            EditorUtil.SetRef(director, "cameraManager", Object.FindAnyObjectByType<CameraManager>());
            EditorUtil.SetRef(director, "cinematicCamera", cam);
            EditorUtil.SetRef(director, "cameraEnd", camEnd);
            EditorUtil.SetRef(director, "policeLights", police.gameObject);
            if (profile.notificationSound != null) EditorUtil.SetRef(director, "phoneSound", profile.notificationSound);

            HeadquartersChapter4Builder.RebuildSequencer(gameplayGO.transform);
            return true;
        }

        private static void PoliceLight(Transform parent, Vector3 position, float phase)
        {
            Light light = NewLight(parent, "PoliceLight", LightType.Point, position, Color.red, 4f, 10f, LightmapBakeType.Realtime);
            light.shadows = LightShadows.None;
            FlashingLight flash = light.gameObject.AddComponent<FlashingLight>();
            SerializedObject so = new SerializedObject(flash);
            so.FindProperty("phase").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
