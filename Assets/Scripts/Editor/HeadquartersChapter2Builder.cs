using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.Story;
using static Cybertrace.EditorTools.HeadquartersBuilder;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Adds the Chapter 2 wing to the Headquarters scene, in place (Chapter 1 stays untouched):
    /// - two locked doors in the corridor's west wall (they open with story flags),
    /// - the IT department (workstations, server racks, network wall, Ethan's desk and terminal),
    /// - the research office (project board, research terminal with the hacker message),
    /// - lights + probes for both rooms, Ethan's spot, the Chapter 2 director,
    /// - a ChapterSequencer that runs Chapter 1 then Chapter 2.
    /// Safe to run again: it removes its own old objects first.
    /// Layout (metres, +Z north): IT x[-12,-1.5] z[18,30], research x[-9,-1.5] z[30,38].
    /// </summary>
    public static class HeadquartersChapter2Builder
    {
        private const float H = 3f;           // room height (same as the corridor)
        private const float DoorH = 2.3f;
        private const float CorridorX = -1.5f;
        private const float ItDoorZ0 = 23.2f, ItDoorZ1 = 24.6f;
        private const float ReDoorZ0 = 33.0f, ReDoorZ1 = 34.4f;

        private const string WingName = "Chapter2Wing";
        private const string GameplayName = "Chapter2";

        // Desk centres. Everyone sits on the south (-Z) side, facing north (+Z).
        public static readonly Vector3[] ItDesks =
        {
            new Vector3(-8.6f, 0f, 20.6f), new Vector3(-6.4f, 0f, 20.6f), new Vector3(-4.2f, 0f, 20.6f),
            new Vector3(-8.6f, 0f, 26.2f), new Vector3(-6.4f, 0f, 26.2f),
        };
        public static readonly Vector3 EthanDesk = new Vector3(-4.2f, 0f, 28.6f);
        public static readonly Vector3[] ResearchDesks = { new Vector3(-7.0f, 0f, 37.2f), new Vector3(-4.4f, 0f, 37.2f) };
        public static readonly Vector3 EthanSpot = new Vector3(-5.5f, 0f, 27.6f);
        public const float EthanYaw = 145f; // looking toward the IT door

        // Server racks along the IT west wall (front faces +X).
        public static List<Vector3> RackSpots()
        {
            var spots = new List<Vector3>();
            for (int i = 0; i < 10; i++) spots.Add(new Vector3(-11.45f, 0f, 19.3f + i * 0.64f));
            spots.Add(new Vector3(-8.45f, 0f, 31.0f)); // research office cabinet
            return spots;
        }

        [MenuItem("CYBERTRACE/Add Chapter 2 Rooms To Open Headquarters", priority = 22)]
        public static void AddMenu()
        {
            if (GameObject.Find("ExecutiveCorridor") == null || Object.FindAnyObjectByType<ChapterOneDirector>() == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Open the Headquarters scene first (CYBERTRACE > Build Headquarters makes it).", "OK");
                return;
            }
            HQDressingProfile profile = GetOrCreateProfile();
            AddRooms(profile);
            WireAudio(profile);
            ApplyDressing(profile);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("CYBERTRACE: Chapter 2 rooms added. Save the scene, then Generate Lighting again.");
        }

        /// <summary>Called by the menu above and by Build Headquarters.</summary>
        public static void AddRooms(HQDressingProfile profile)
        {
            StoryDataCreator.CreateChapterTwo();
            GameplaySystemsInstaller.Install(); // puzzle screens + E06 in the evidence list
            LoadMaterials(profile);

            // Remove a previous run
            DestroyIfFound(WingName);
            Transform gameplayRoot = FindOrCreateRoot("Gameplay");
            Transform oldGameplay = gameplayRoot.Find(GameplayName);
            if (oldGameplay != null) Object.DestroyImmediate(oldGameplay.gameObject);

            Transform architecture = FindOrCreateRoot("Architecture");
            Transform wing = Group(architecture, WingName);
            OpenCorridorWall(wing);
            BuildItDepartment(Group(wing, "ITDepartment"));
            BuildResearchOffice(Group(wing, "ResearchOffice"));
            BoxUVMapper.Apply(wing, TexturedMaterials(wing));
            BuildDoors(wing);
            BuildLights(Group(wing, "Lights"));
            BuildProbes(Group(wing, "Probes"));

            Transform gameplay = Group(gameplayRoot, GameplayName);
            ChapterTwoDirector director = BuildGameplay(gameplay);
            BuildSequencer(gameplayRoot, director);
        }

        // ================================================================== Architecture

        /// <summary>Replaces the corridor's solid west wall with one that has two doorways.</summary>
        private static void OpenCorridorWall(Transform wing)
        {
            Transform corridor = GameObject.Find("ExecutiveCorridor").transform;
            Transform oldWall = corridor.Find("Wall_W");
            if (oldWall != null) Object.DestroyImmediate(oldWall.gameObject);
            // The third framed screen (z = 34) sat where the research door goes.
            for (int i = corridor.childCount - 1; i >= 0; i--)
            {
                Transform c = corridor.GetChild(i);
                if ((c.name == "Frame" || c.name == "Screen") && Mathf.Abs(c.position.z - 34f) < 0.1f)
                    Object.DestroyImmediate(c.gameObject);
            }

            Transform t = Group(wing, "CorridorWestWall");
            WallAlongZWithDoors(t, "Wall_W", 18f, 38f, CorridorX, H, mWall, ItDoorZ0, ItDoorZ1, ReDoorZ0, ReDoorZ1);
        }

        private static void WallAlongZWithDoors(Transform parent, string name, float z0, float z1, float x, float height, Material material,
                                                float doorA0, float doorA1, float doorB0, float doorB1)
        {
            WallAlongZ(parent, name, z0, doorA0, x, height, material);
            WallAlongZ(parent, name, doorA1, doorB0, x, height, material);
            WallAlongZ(parent, name, doorB1, z1, x, height, material);
            float header = height - DoorH;
            Box(parent, name + "_Header", new Vector3(x, DoorH + header * 0.5f, (doorA0 + doorA1) * 0.5f), new Vector3(Wall, header, doorA1 - doorA0), material);
            Box(parent, name + "_Header", new Vector3(x, DoorH + header * 0.5f, (doorB0 + doorB1) * 0.5f), new Vector3(Wall, header, doorB1 - doorB0), material);
        }

        private static void BuildItDepartment(Transform t)
        {
            // Shell: navy carpet, accent west wall behind the servers
            Box(t, "Floor", new Vector3(-6.75f, -0.1f, 24f), new Vector3(10.5f, 0.2f, 12f), mCarpet);
            Box(t, "Ceiling", new Vector3(-6.75f, H + 0.05f, 24f), new Vector3(10.5f, 0.1f, 12f), mCeiling);
            WallAlongX(t, "Wall_S", -12f, -4f, 18f, H, mWall);  // x[-4,-1.5] is the checkpoint's wall
            WallAlongZ(t, "Wall_W", 18f, 30f, -12f, H, mAccent);
            WallAlongX(t, "Wall_N", -12f, -1.5f, 30f, H, mWall); // shared with the research office

            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 3; z++)
                    Box(t, "LightPanel", new Vector3(-9.5f + x * 4.7f, H - 0.01f, 21f + z * 3.5f), new Vector3(1.2f, 0.02f, 1.2f), mPanel, false);
            Box(t, "TealStrip", new Vector3(-10.9f, 0.04f, 22.5f), new Vector3(0.03f, 0.03f, 7f), mTeal, false);

            // Network operations wall (north)
            Box(t, "NetworkWall_Frame", new Vector3(-8f, 1.75f, 29.89f), new Vector3(4.6f, 1.9f, 0.02f), mMetal, false);
            Box(t, "NetworkWall_Screen", new Vector3(-8f, 1.75f, 29.87f), new Vector3(4.4f, 1.7f, 0.02f), mScreen, false);
            WorldText(t, "NetworkWall_Title", "NEXUS NETWORK OPERATIONS", new Vector3(-8f, 2.78f, 29.86f), 0f, 4.4f, 0.3f, 26, new Color(0f, 0.85f, 0.85f));
            Box(t, "AlertPanel", new Vector3(-5.1f, 1.9f, 29.88f), new Vector3(1.1f, 0.5f, 0.02f), mRed, false);
            WorldText(t, "AlertText", "INTRUSION DETECTION", new Vector3(-5.1f, 1.9f, 29.86f), 0f, 1.1f, 0.5f, 14, new Color(1f, 0.92f, 0.92f));
            WorldText(t, "DeptSign", "IT SECURITY", new Vector3(-11.88f, 2.6f, 24f), -90f, 3f, 0.4f, 30, new Color(0.8f, 0.85f, 0.9f));

            // Built-in server racks (hidden when the profile has a serverRack prefab)
            Transform racks = Group(t, "ServerRacks (built-in)");
            List<Vector3> spots = RackSpots();
            for (int i = 0; i < spots.Count - 1; i++) Rack(racks, spots[i], i);

            // Built-in desks (hidden when the profile has an officeDesk prefab)
            Transform desks = Group(t, "IT_Desks (built-in)");
            foreach (Vector3 d in ItDesks) Desk(desks, d, true);
            Desk(desks, EthanDesk, false); // Ethan's monitor is part of his terminal
        }

        private static void BuildResearchOffice(Transform t)
        {
            Box(t, "Floor", new Vector3(-5.25f, -0.1f, 34f), new Vector3(7.5f, 0.2f, 8f), mMarble);
            Box(t, "Ceiling", new Vector3(-5.25f, H + 0.05f, 34f), new Vector3(7.5f, 0.1f, 8f), mCeiling);
            WallAlongZ(t, "Wall_W", 30f, 38f, -9f, H, mAccent);
            WallAlongX(t, "Wall_N", -9f, -5f, 38f, H, mWall); // x[-5,-1.5] is the CEO office's wall

            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 2; z++)
                    Box(t, "LightPanel", new Vector3(-7f + x * 3.4f, H - 0.01f, 32f + z * 3.8f), new Vector3(1.0f, 0.02f, 1.0f), mPanel, false);
            WorldText(t, "Sign", "DEADLOCK RESEARCH LAB", new Vector3(-5.25f, 2.65f, 37.88f), 0f, 4f, 0.35f, 26, new Color(0f, 0.85f, 0.85f));

            // Project board (hidden when the profile has a whiteboard prefab)
            Transform board = Group(t, "Whiteboard (built-in)");
            Box(board, "Frame", new Vector3(-8.88f, 1.55f, 34f), new Vector3(0.03f, 1.28f, 2.68f), mMetal, false);
            Box(board, "Board", new Vector3(-8.86f, 1.55f, 34f), new Vector3(0.02f, 1.2f, 2.6f), mWhiteSolid, false);
            Box(board, "Tray", new Vector3(-8.82f, 0.93f, 34f), new Vector3(0.08f, 0.03f, 2.4f), mMetal, false);
            WorldText(board, "Notes", "DEADLOCK \u2014 PROJECT BOARD\n\u2022 Threat model v4\n\u2022 Config freeze\n\u2022 Server facility sync",
                      new Vector3(-8.84f, 1.6f, 34f), -90f, 2.4f, 1.0f, 16, new Color(0.08f, 0.12f, 0.22f));

            Transform cabinet = Group(t, "Research_Rack (built-in)");
            Rack(cabinet, RackSpots()[RackSpots().Count - 1], 3);

            Transform desks = Group(t, "Research_Desks (built-in)");
            Desk(desks, ResearchDesks[0], false); // research terminal sits here
            Desk(desks, ResearchDesks[1], true);
        }

        /// <summary>Built-in server rack: charcoal body, glass door, blinking-look LED rows.</summary>
        private static void Rack(Transform parent, Vector3 floorSpot, int index)
        {
            Vector3 c = floorSpot;
            Box(parent, "Rack", new Vector3(c.x, 1.05f, c.z), new Vector3(0.9f, 2.1f, 0.6f), mMetal);
            Box(parent, "RackDoor", new Vector3(c.x + 0.46f, 1.05f, c.z), new Vector3(0.02f, 1.95f, 0.52f), mGlass, false);
            for (int row = 0; row < 7; row++)
            {
                bool red = (index * 7 + row) % 11 == 4; // a few warning lights
                Box(parent, "LED", new Vector3(c.x + 0.455f, 0.35f + row * 0.25f, c.z - 0.12f), new Vector3(0.01f, 0.02f, 0.18f),
                    red ? mRed : mTeal, false);
            }
        }

        /// <summary>Built-in desk (top, side panels, modesty panel) with an optional monitor.</summary>
        private static void Desk(Transform parent, Vector3 c, bool withMonitor)
        {
            Box(parent, "DeskTop", new Vector3(c.x, 0.73f, c.z), new Vector3(1.6f, 0.04f, 0.8f), mWhiteSolid);
            Box(parent, "DeskSide", new Vector3(c.x - 0.76f, 0.355f, c.z), new Vector3(0.04f, 0.71f, 0.72f), mMetal);
            Box(parent, "DeskSide", new Vector3(c.x + 0.76f, 0.355f, c.z), new Vector3(0.04f, 0.71f, 0.72f), mMetal);
            Box(parent, "DeskPanel", new Vector3(c.x, 0.5f, c.z + 0.34f), new Vector3(1.48f, 0.4f, 0.03f), mMetal, false);
            if (withMonitor) Monitor(parent, new Vector3(c.x, 1.0f, c.z + 0.2f));
        }

        private static void Monitor(Transform parent, Vector3 centre)
        {
            Box(parent, "MonitorStand", new Vector3(centre.x, 0.83f, centre.z + 0.03f), new Vector3(0.06f, 0.16f, 0.06f), mMetal, false);
            Box(parent, "MonitorBezel", centre, new Vector3(0.62f, 0.38f, 0.03f), mMetal, false);
            Box(parent, "MonitorScreen", centre + new Vector3(0f, 0f, -0.017f), new Vector3(0.58f, 0.34f, 0.005f), mScreen, false);
        }

        // ================================================================== Doors

        private static void BuildDoors(Transform wing)
        {
            Transform t = Group(wing, "Doors");
            Door(t, "Door_ITDepartment", "IT department", ItDoorZ0, ItDoorZ1, "ch1_complete");
            Door(t, "Door_ResearchOffice", "Research office", ReDoorZ0, ReDoorZ1, ChapterTwoDirector.FlagResearchUnlocked);

            WorldText(t, "Sign_IT", "IT DEPARTMENT", new Vector3(-1.37f, 2.55f, (ItDoorZ0 + ItDoorZ1) * 0.5f), -90f, 1.6f, 0.3f, 20, new Color(0.8f, 0.85f, 0.9f));
            WorldText(t, "Sign_Research", "RESEARCH DIVISION", new Vector3(-1.37f, 2.55f, (ReDoorZ0 + ReDoorZ1) * 0.5f), -90f, 1.6f, 0.3f, 18, new Color(0.9f, 0.25f, 0.3f));
        }

        /// <summary>Frosted glass pocket door: slides north into the wall when its story flag is set.</summary>
        private static void Door(Transform parent, string name, string displayName, float z0, float z1, string flag)
        {
            float zc = (z0 + z1) * 0.5f;
            float width = z1 - z0;

            Box(parent, "Jamb", new Vector3(CorridorX, DoorH * 0.5f, z0), new Vector3(0.26f, DoorH, 0.06f), mMetal);
            Box(parent, "Jamb", new Vector3(CorridorX, DoorH * 0.5f, z1), new Vector3(0.26f, DoorH, 0.06f), mMetal);
            Box(parent, "Lintel", new Vector3(CorridorX, DoorH + 0.03f, zc), new Vector3(0.26f, 0.06f, width), mMetal, false);
            Box(parent, "CardReader", new Vector3(CorridorX + 0.12f, 1.25f, z0 - 0.25f), new Vector3(0.03f, 0.16f, 0.1f), mScreen, false);

            GameObject doorGO = new GameObject(name);
            doorGO.transform.SetParent(parent, false);
            doorGO.transform.position = new Vector3(CorridorX, 0f, zc);

            // Moving parts must NOT be static (static objects are batched and can't move).
            GameObject panel = Box(doorGO.transform, "Panel", new Vector3(CorridorX, DoorH * 0.5f, zc), new Vector3(0.05f, DoorH - 0.02f, width - 0.04f), mGlass);
            GameObject frost = Box(panel.transform, "FrostBand", new Vector3(CorridorX, 1.3f, zc), new Vector3(0.06f, 0.5f, width - 0.1f),
                                   EditorUtil.Glass("HQ_FrostedGlass", new Color(0.9f, 0.95f, 0.97f, 0.55f), 0.4f), false);
            GameObject strip = Box(panel.transform, "TealStrip", new Vector3(CorridorX, 0.9f, zc), new Vector3(0.065f, 0.02f, width - 0.1f), mTeal, false);
            foreach (GameObject go in new[] { panel, frost, strip }) GameObjectUtility.SetStaticEditorFlags(go, 0);

            StoryDoor door = doorGO.AddComponent<StoryDoor>();
            EditorUtil.SetString(door, "actionLabel", "Open");
            EditorUtil.SetString(door, "displayName", displayName);
            EditorUtil.SetString(door, "unlockFlag", flag);
            EditorUtil.SetRef(door, "panel", panel.transform);
            SerializedObject so = new SerializedObject(door);
            so.FindProperty("openOffset").vector3Value = new Vector3(0f, 0f, width); // slides into the wall
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================== Lights & probes

        private static void BuildLights(Transform t)
        {
            Color warm = new Color(1f, 0.96f, 0.9f), cool = new Color(0.92f, 0.96f, 1f);
            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 3; z++)
                    NewLight(t, "IT_Light", LightType.Point, new Vector3(-9.5f + x * 4.7f, 2.6f, 21f + z * 3.5f), warm, 1.3f, 6f, LightmapBakeType.Baked);
            NewLight(t, "ServerGlow", LightType.Point, new Vector3(-10.5f, 1.4f, 22.2f), new Color(0.1f, 0.75f, 0.8f), 0.8f, 4f, LightmapBakeType.Baked);
            NewLight(t, "NetworkWallGlow", LightType.Point, new Vector3(-8f, 1.8f, 29.2f), new Color(0.2f, 0.6f, 0.75f), 0.6f, 4f, LightmapBakeType.Baked);
            NewLight(t, "AlertGlow", LightType.Point, new Vector3(-5.1f, 1.9f, 29.5f), new Color(0.9f, 0.15f, 0.2f), 0.4f, 2f, LightmapBakeType.Baked);

            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 2; z++)
                    NewLight(t, "Research_Light", LightType.Point, new Vector3(-7f + x * 3.4f, 2.6f, 32f + z * 3.8f), cool, 1.2f, 6f, LightmapBakeType.Baked);
        }

        private static void BuildProbes(Transform t)
        {
            var rooms = new List<(string name, Vector3 centre, Vector3 size)>
            {
                ("ITDepartment", new Vector3(-6.75f, 1.5f, 24f), new Vector3(10.5f, 3f, 12f)),
                ("ResearchOffice", new Vector3(-5.25f, 1.5f, 34f), new Vector3(7.5f, 3f, 8f)),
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
            LightProbeGroup group = new GameObject("LightProbes_Chapter2").AddComponent<LightProbeGroup>();
            group.transform.SetParent(t, false);
            group.probePositions = positions.ToArray();
        }

        // ================================================================== Gameplay

        private static ChapterTwoDirector BuildGameplay(Transform root)
        {
            EvidenceData e06 = StoryDataCreator.LoadEvidence("E06");

            // ---- Ethan (model added by Apply HQ Dressing)
            GameObject ethanGO = new GameObject("NPC_Ethan");
            ethanGO.transform.SetParent(root, false);
            ethanGO.transform.SetPositionAndRotation(EthanSpot, Quaternion.Euler(0f, EthanYaw, 0f));
            CapsuleCollider col = ethanGO.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.35f;
            ScriptedInteractable ethan = ethanGO.AddComponent<ScriptedInteractable>();

            // ---- Ethan's workstation: the USB note (Caesar) and the admin login records
            string solvedCaesar = ComputerUI_SolvedFlag(ChapterTwoDirector.PuzzleCaesar);
            ComputerTerminal ethanPc = Terminal(root, "EthanWorkstation (E06)", EthanDesk + new Vector3(0f, 1.0f, 0.2f), new Vector3(0.65f, 0.45f, 0.25f),
                "Ethan's workstation", "NEXUS IT SECURITY \u2014 WS-114", "e.cole",
                new TerminalEntry
                {
                    title = "USB: A.C. BACKUP (encrypted note)",
                    requiresFlag = ChapterTwoDirector.FlagEthanAgreed,
                    lockedText = "Workstation locked.\nEthan has to let you use it.",
                    puzzleId = ChapterTwoDirector.PuzzleCaesar,
                    grantsEvidence = e06,
                    content =
                        "ENCRYPTED NOTE  \u2014  WKH HQHPB LV LQVLGH\n" +
                        "DECODED (Caesar cipher, shift 3):  <color=#00C7C7>THE ENEMY IS INSIDE</color>\n\n" +
                        "\u25B8 recovered email\n\n" + (e06 != null ? e06.readableText : ""),
                },
                new TerminalEntry
                {
                    title = "Admin login records",
                    requiresFlag = solvedCaesar,
                    lockedText = "Decode the USB note first.",
                    puzzleId = ChapterTwoDirector.PuzzleLogs,
                    content =
                        "ADMIN LOGIN RECORDS \u2014 FLAGGED ENTRY\n\n" +
                        "<color=#DB3845>22:58   admin-ecole   185.220.101.7   ADMIN   SECURITY-SYS</color>\n\n" +
                        "Origin: OUTSIDE the NEXUS network.\nAccount owner: E. COLE (IT Security)\n\n" +
                        "The same login appears in the executive floor access records.",
                });
            Monitor(ethanPc.transform, EthanDesk + new Vector3(0f, 1.0f, 0.2f));

            // ---- Research terminal: hidden directories, connections, deleted configs (+ hacker message)
            ComputerTerminal research = Terminal(root, "ResearchTerminal", ResearchDesks[0] + new Vector3(0f, 1.0f, 0.2f), new Vector3(0.65f, 0.45f, 0.25f),
                "research terminal", "NEXUS RESEARCH \u2014 DEADLOCK LAB", "research.shared",
                new TerminalEntry
                {
                    title = "Project directories",
                    content =
                        "/projects/DEADLOCK\n" +
                        "   /core_model\n   /threat_feeds\n   /docs\n" +
                        "   <color=#DB3845>/.dl_mod          [hidden]</color>\n" +
                        "   <color=#DB3845>/.ext_transfer    [hidden]</color>\n\n" +
                        "Two hidden directories were created by an administrator account.",
                },
                new TerminalEntry
                {
                    title = "Network connections",
                    content =
                        "UNAPPROVED CONNECTIONS \u2014 DEADLOCK LAB\n\n" +
                        "02:14   /.ext_transfer  \u2192  [external host]   1.2 GB\n" +
                        "02:16   /.ext_transfer  \u2192  [external host]   0.9 GB\n" +
                        "02:21   /.ext_transfer  \u2192  [external host]   2.4 GB\n\n" +
                        "<color=#DB3845>These connections bypass the NEXUS firewall.</color>",
                },
                new TerminalEntry
                {
                    title = "Senior staff mail",
                    content =
                        "MAIL SERVER \u2014 SENIOR STAFF (headers only)\n\n" +
                        "RE: DL-config                 [sender hidden]\n" +
                        "RE: external transfer         [sender hidden]\n" +
                        "RE: board briefing            [sender hidden]\n\n" +
                        "The senders' names were removed from the server.",
                },
                new TerminalEntry
                {
                    title = "DEADLOCK configuration archive",
                    content =
                        "CONFIG ARCHIVE \u2014 DEADLOCK\n\n" +
                        "deadlock_original.cfg      <color=#DB3845>DELETED</color>\n" +
                        "deadlock_original.bak      <color=#DB3845>DELETED</color>\n" +
                        "deadlock_live.cfg          MODIFIED  (unsigned)\n\n" +
                        "The original DEADLOCK configuration has been removed.",
                    intrusionText = "YOU ARE NOT SUPPOSED TO SEE THIS.\n\nStop accessing restricted files.\nYour investigation is putting people in danger.",
                    intrusionSetsFlag = ChapterTwoDirector.FlagIntrusion,
                });
            Monitor(research.transform, ResearchDesks[0] + new Vector3(0f, 1.0f, 0.2f));

            // ---- Where the player stands if Chapter 2 is started from a save / for testing
            GameObject start = new GameObject("Ch2_StartPoint");
            start.transform.SetParent(root, false);
            start.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 23.9f), Quaternion.Euler(0f, -90f, 0f)); // facing the IT door

            // ---- Director
            GameObject go = new GameObject("ChapterTwoDirector");
            go.transform.SetParent(root, false);
            ChapterTwoDirector director = go.AddComponent<ChapterTwoDirector>();
            AudioSource sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("chapterNumber").intValue = 2;
            SetStrings(so.FindProperty("earlierEvidence"), "E01", "E02", "E03", "E04", "E05");
            SetStrings(so.FindProperty("earlierFlags"), "ch1_usb_email_read", "ch1_complete");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtil.SetRef(director, "startPoint", start.transform);
            EditorUtil.SetRef(director, "ethan", ethan);
            EditorUtil.SetRef(director, "sfxSource", sfx);
            EditorUtil.SetRef(director, "ethanRefuses", StoryDataCreator.LoadDialogue("DLG_Ch2_EthanRefuses"));
            EditorUtil.SetRef(director, "ethanWrongEvidence", StoryDataCreator.LoadDialogue("DLG_Ch2_EthanWrongEvidence"));
            EditorUtil.SetRef(director, "ethanAgrees", StoryDataCreator.LoadDialogue("DLG_Ch2_EthanAgrees"));
            EditorUtil.SetRef(director, "ethanHint", StoryDataCreator.LoadDialogue("DLG_Ch2_EthanHint"));
            EditorUtil.SetRef(director, "afterCipher", StoryDataCreator.LoadDialogue("DLG_Ch2_AfterCipher"));
            EditorUtil.SetRef(director, "afterLogs", StoryDataCreator.LoadDialogue("DLG_Ch2_AfterLogs"));
            EditorUtil.SetRef(director, "ethanNervous", StoryDataCreator.LoadDialogue("DLG_Ch2_EthanNervous"));
            EditorUtil.SetRef(director, "endingDialogue", StoryDataCreator.LoadDialogue("DLG_Ch2_Ending"));
            return director;
        }

        /// <summary>One ChapterSequencer runs Chapter 1, then Chapter 2 (and later chapters).</summary>
        private static void BuildSequencer(Transform gameplayRoot, ChapterTwoDirector chapterTwo)
        {
            ChapterSequencer sequencer = Object.FindAnyObjectByType<ChapterSequencer>();
            if (sequencer == null)
            {
                GameObject go = new GameObject("ChapterSequencer");
                go.transform.SetParent(gameplayRoot, false);
                sequencer = go.AddComponent<ChapterSequencer>();
            }
            ChapterOneDirector chapterOne = Object.FindAnyObjectByType<ChapterOneDirector>();
            EditorUtil.SetRefArray(sequencer, "chapters", new Object[] { chapterOne, chapterTwo });
            PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
            if (player != null) EditorUtil.SetRef(sequencer, "player", player.transform);
            EditorUtil.SetString(sequencer, "nextSceneName", "ServerRoom"); // Chapter 3 (build it with Build Server Room)
        }

        // ================================================================== Dressing (called by Apply HQ Dressing)

        public static void ApplyChapter2Dressing(Transform root, HQDressingProfile p)
        {
            if (GameObject.Find(WingName) == null) return;

            SetActiveIfFound("IT_Desks (built-in)", p.officeDesk == null);
            SetActiveIfFound("Research_Desks (built-in)", p.officeDesk == null);
            SetActiveIfFound("ServerRacks (built-in)", p.serverRack == null);
            SetActiveIfFound("Research_Rack (built-in)", p.serverRack == null);
            SetActiveIfFound("Whiteboard (built-in)", p.whiteboard == null);

            var desks = new List<Vector3>(ItDesks) { EthanDesk };
            desks.AddRange(ResearchDesks);
            foreach (Vector3 d in desks)
            {
                Place(root, p.officeDesk, d, 180f);                                  // desk faces the person (south)
                Place(root, p.officeChair, d + new Vector3(0f, 0f, -0.75f), 0f);     // seated facing north
                Place(root, p.keyboard, d + new Vector3(0f, 0.75f, -0.1f), 180f);
                bool isTerminal = d == EthanDesk || d == ResearchDesks[0];
                // Built-in desks already have monitors; terminals always have their own screen.
                if (!isTerminal && p.officeDesk != null) Place(root, p.monitor, d + new Vector3(0f, 0.75f, 0.2f), 180f);
            }
            foreach (Vector3 rack in RackSpots()) Place(root, p.serverRack, rack, 90f); // fronts face the room (east)
            Place(root, p.whiteboard, new Vector3(-8.85f, 0f, 34f), 90f);
            Place(root, p.paperStack, EthanDesk + new Vector3(0.55f, 0.75f, 0f), 20f);
            Place(root, p.paperStack, ResearchDesks[1] + new Vector3(-0.5f, 0.75f, 0f), -10f);
            Place(root, p.plant, new Vector3(-2.1f, 0f, 18.6f), 0f);
            Place(root, p.plant, new Vector3(-2.1f, 0f, 30.6f), 0f);
            Place(root, p.cabinet, new Vector3(-2.2f, 0f, 37.4f), 180f);

            PlaceCharacter("NPC_Ethan", p.ethan);
        }

        // ================================================================== Helpers

        private static string ComputerUI_SolvedFlag(string puzzleId) => Cybertrace.UI.ComputerUI.SolvedFlag(puzzleId);

        private static void SetStrings(SerializedProperty array, params string[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        private static Transform FindOrCreateRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            return go.transform;
        }

        private static void DestroyIfFound(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
