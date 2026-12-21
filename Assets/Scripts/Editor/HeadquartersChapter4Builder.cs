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
    /// Adds Chapter 4 (The Betrayal) to the Headquarters scene, in place:
    /// - glass doors from the corridor into the two meeting rooms:
    ///     room 1 = CONFERENCE ROOM (Victoria), room 2 = EXECUTIVE BOARDROOM (Marcus),
    /// - the EXECUTIVE ARCHIVE behind the boardroom (records shelves + records terminal with E10),
    /// - Olivia's spot in the IT department, E09 on the research computer,
    /// - lights + probes, the Chapter 4 director, and the scene's ChapterSequencer (1, 2, 4).
    /// Also points the ServerRoom's Chapter 3 back to Headquarters, so the story continues here.
    /// Safe to run again: it removes its own old objects first.
    /// Layout (metres, +Z north): archive x[7,11.5] z[28,36].
    /// </summary>
    public static class HeadquartersChapter4Builder
    {
        private const float H = 3f;
        private const float DoorH = 2.3f;
        private const float PartitionX = 1.5f;                       // corridor's east glass wall
        private const float ConfDoorZ0 = 25.6f, ConfDoorZ1 = 27.0f;  // conference room (meeting room 1)
        private const float BoardDoorZ0 = 29.2f, BoardDoorZ1 = 30.6f; // boardroom (meeting room 2)
        private const float ArchiveWallX = 7f;                        // boardroom's east wall
        private const float ArchDoorZ0 = 34.2f, ArchDoorZ1 = 35.6f;
        private const float ArchiveX1 = 11.5f, ArchiveZ0 = 28f, ArchiveZ1 = 36f;

        public const string WingName = "Chapter4Wing";
        private const string GameplayName = "Chapter4";

        public static readonly Vector3 VictoriaSpot = new Vector3(5.4f, 0f, 21.3f);
        public const float VictoriaYaw = -50f;   // looking toward the conference room door
        public static readonly Vector3 MarcusSpot = new Vector3(5.5f, 0f, 29.6f);
        public const float MarcusYaw = -90f;  // looking toward the boardroom door
        public static readonly Vector3 OliviaSpot = new Vector3(-10.4f, 0f, 22.3f);
        public const float OliviaYaw = -90f;     // checking the server racks (turns to Alex when he walks up)
        public static readonly Vector3 RecordsDesk = new Vector3(10.6f, 0f, 30.2f);

        [MenuItem("CYBERTRACE/Add Chapter 4 To Open Headquarters", priority = 22)]
        public static void AddMenu()
        {
            if (GameObject.Find("ExecutiveCorridor") == null || GameObject.Find("Chapter2Wing") == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE",
                    "Open the Headquarters scene first (it needs the Chapter 2 rooms: CYBERTRACE > Build Headquarters makes everything).", "OK");
                return;
            }
            HQDressingProfile profile = GetOrCreateProfile();
            AddRooms(profile);
            ApplyDressing(profile);
            string hq = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            bool linked = LinkServerRoomToHeadquarters(hq);
            Debug.Log("CYBERTRACE: Chapter 4 added and the scene saved." +
                      (linked ? " ServerRoom now returns to Headquarters after Chapter 3." : " (ServerRoom not built yet.)") +
                      " Next: Generate Lighting again.");
        }

        /// <summary>Called by the menu above and by Build Headquarters.</summary>
        public static void AddRooms(HQDressingProfile profile)
        {
            StoryDataCreator.CreateChapterFour();
            GameplaySystemsInstaller.Install(); // E09/E10 in the evidence list
            LoadMaterials(profile);

            DestroyIfFound(WingName);
            Transform gameplayRoot = FindOrCreateRoot("Gameplay");
            Transform oldGameplay = gameplayRoot.Find(GameplayName);
            if (oldGameplay != null) Object.DestroyImmediate(oldGameplay.gameObject);

            Transform corridor = GameObject.Find("ExecutiveCorridor").transform;
            Transform wing = Group(FindOrCreateRoot("Architecture"), WingName);
            OpenMeetingRooms(corridor, wing);
            BuildArchive(Group(wing, "ExecutiveArchive"));
            BoxUVMapper.Apply(wing, TexturedMaterials(wing));
            BuildDoors(Group(wing, "Doors"));
            BuildLights(Group(wing, "Lights"));
            BuildProbes(Group(wing, "Probes"));

            Transform gameplay = Group(gameplayRoot, GameplayName);
            BuildGameplay(gameplay);
            RebuildSequencer(gameplayRoot);
        }

        // ================================================================== Architecture

        /// <summary>Doorways in the corridor's glass wall (meeting rooms) and in the boardroom's east wall (archive).</summary>
        private static void OpenMeetingRooms(Transform corridor, Transform wing)
        {
            // The original glass partition was one piece: rebuild it with two doorways.
            Transform oldGlass = corridor.Find("GlassPartition");
            if (oldGlass != null) Object.DestroyImmediate(oldGlass.gameObject);
            Transform glass = Group(wing, "CorridorGlass");
            GlassSegment(glass, 20f, ConfDoorZ0);
            GlassSegment(glass, ConfDoorZ1, BoardDoorZ0);
            GlassSegment(glass, BoardDoorZ1, 36f);

            // Boardroom east wall with the archive doorway
            Transform room2 = corridor.Find("MeetingRoom_2");
            if (room2 != null)
            {
                Transform oldWall = room2.Find("Wall_E");
                if (oldWall != null) Object.DestroyImmediate(oldWall.gameObject);
            }
            Transform wall = Group(wing, "BoardroomEastWall");
            WallAlongZ(wall, "Wall_E", 28f, ArchDoorZ0, ArchiveWallX, H, mAccent);
            WallAlongZ(wall, "Wall_E", ArchDoorZ1, 36f, ArchiveWallX, H, mAccent);
            float header = H - DoorH;
            Box(wall, "Wall_E_Header", new Vector3(ArchiveWallX, DoorH + header * 0.5f, (ArchDoorZ0 + ArchDoorZ1) * 0.5f),
                new Vector3(Wall, header, ArchDoorZ1 - ArchDoorZ0), mAccent);

            // Room signs (read from the corridor, looking east)
            WorldText(wing, "Sign_Conference", "CONFERENCE ROOM", new Vector3(1.43f, 2.55f, (ConfDoorZ0 + ConfDoorZ1) * 0.5f), 90f, 1.6f, 0.3f, 18, new Color(0.8f, 0.85f, 0.9f));
            WorldText(wing, "Sign_Boardroom", "EXECUTIVE BOARDROOM", new Vector3(1.43f, 2.55f, (BoardDoorZ0 + BoardDoorZ1) * 0.5f), 90f, 1.6f, 0.3f, 16, new Color(0.8f, 0.85f, 0.9f));
            WorldText(wing, "Sign_Archive", "EXECUTIVE ARCHIVE", new Vector3(6.88f, 2.55f, (ArchDoorZ0 + ArchDoorZ1) * 0.5f), 90f, 1.6f, 0.3f, 16, new Color(0.9f, 0.25f, 0.3f));
        }

        /// <summary>Same look as the HQ glass partition: glass, mullions every 2 m, top/bottom frame, frosted band.</summary>
        private static void GlassSegment(Transform t, float z0, float z1)
        {
            float x = PartitionX, zc = (z0 + z1) * 0.5f, len = z1 - z0;
            Box(t, "Glass", new Vector3(x, H * 0.5f, zc), new Vector3(0.03f, H, len), mGlass);
            Box(t, "Mullion", new Vector3(x, H * 0.5f, z0), new Vector3(0.1f, H, 0.06f), mMetal);
            Box(t, "Mullion", new Vector3(x, H * 0.5f, z1), new Vector3(0.1f, H, 0.06f), mMetal);
            for (float z = Mathf.Ceil(z0 / 2f) * 2f; z < z1 - 0.3f; z += 2f)
                if (z > z0 + 0.3f) Box(t, "Mullion", new Vector3(x, H * 0.5f, z), new Vector3(0.1f, H, 0.06f), mMetal);
            Box(t, "FrameTop", new Vector3(x, H - 0.03f, zc), new Vector3(0.1f, 0.06f, len), mMetal, false);
            Box(t, "FrameBottom", new Vector3(x, 0.03f, zc), new Vector3(0.1f, 0.06f, len), mMetal, false);
            Box(t, "FrostBand", new Vector3(x - 0.02f, 1.3f, zc), new Vector3(0.005f, 0.35f, len),
                EditorUtil.Glass("HQ_FrostedGlass", new Color(0.9f, 0.95f, 0.97f, 0.55f), 0.4f), false);
        }

        private static void BuildArchive(Transform t)
        {
            float cx = (ArchiveWallX + ArchiveX1) * 0.5f, cz = (ArchiveZ0 + ArchiveZ1) * 0.5f;
            float sx = ArchiveX1 - ArchiveWallX, sz = ArchiveZ1 - ArchiveZ0;
            Box(t, "Floor", new Vector3(cx, -0.1f, cz), new Vector3(sx, 0.2f, sz), mCarpet);
            Box(t, "Ceiling", new Vector3(cx, H + 0.05f, cz), new Vector3(sx, 0.1f, sz), mCeiling);
            WallAlongX(t, "Wall_S", ArchiveWallX, ArchiveX1, ArchiveZ0, H, mWall);
            WallAlongX(t, "Wall_N", ArchiveWallX, ArchiveX1, ArchiveZ1, H, mWall);
            WallAlongZ(t, "Wall_E", ArchiveZ0, ArchiveZ1, ArchiveX1, H, mAccent);

            for (int z = 0; z < 2; z++)
                Box(t, "LightPanel", new Vector3(cx, H - 0.01f, 30f + z * 4f), new Vector3(1.0f, 0.02f, 1.0f), mPanel, false);
            Box(t, "RedStrip", new Vector3(11.38f, 0.04f, cz), new Vector3(0.03f, 0.03f, sz - 0.4f), mRed, false);
            WorldText(t, "Sign", "RESTRICTED \u2014 FINANCE RECORDS", new Vector3(11.38f, 2.6f, 32f), 90f, 3.6f, 0.35f, 22, new Color(0.9f, 0.25f, 0.3f));

            // Built-in record shelves (hidden when the profile has a bookshelf prefab)
            Transform shelves = Group(t, "ArchiveShelves (built-in)");
            foreach (Vector3 s in ShelfSpots()) Shelf(shelves, s);

            // Built-in records desk (hidden when the profile has an officeDesk prefab). The terminal sits on it.
            Transform desk = Group(t, "ArchiveDesk (built-in)");
            Vector3 d = RecordsDesk;
            Box(desk, "DeskTop", new Vector3(d.x, 0.73f, d.z), new Vector3(0.8f, 0.04f, 1.6f), mWhiteSolid);
            Box(desk, "DeskSide", new Vector3(d.x, 0.355f, d.z - 0.76f), new Vector3(0.72f, 0.71f, 0.04f), mMetal);
            Box(desk, "DeskSide", new Vector3(d.x, 0.355f, d.z + 0.76f), new Vector3(0.72f, 0.71f, 0.04f), mMetal);
        }

        /// <summary>Shelf units along the north and south walls (fronts face the middle of the room).</summary>
        public static List<Vector3> ShelfSpots()
        {
            var spots = new List<Vector3>();
            for (int i = 0; i < 3; i++)
            {
                spots.Add(new Vector3(8.2f + i * 1.1f, 0f, 35.6f)); // north wall
                spots.Add(new Vector3(8.2f + i * 1.1f, 0f, 28.4f)); // south wall
            }
            return spots;
        }

        private static void Shelf(Transform parent, Vector3 c)
        {
            bool north = c.z > 32f;
            float back = north ? 0.15f : -0.15f;
            Box(parent, "ShelfBack", new Vector3(c.x, 1.0f, c.z + back), new Vector3(1.0f, 2.0f, 0.04f), mMetal);
            Box(parent, "ShelfSide", new Vector3(c.x - 0.5f, 1.0f, c.z), new Vector3(0.04f, 2.0f, 0.34f), mMetal);
            Box(parent, "ShelfSide", new Vector3(c.x + 0.5f, 1.0f, c.z), new Vector3(0.04f, 2.0f, 0.34f), mMetal);
            for (int row = 0; row < 5; row++)
            {
                float y = 0.05f + row * 0.48f;
                Box(parent, "Shelf", new Vector3(c.x, y, c.z), new Vector3(0.96f, 0.03f, 0.32f), mMetal, false);
                if (row == 4) continue;
                // Archive boxes: alternating navy and paper colour
                for (int b = 0; b < 3; b++)
                    Box(parent, "ArchiveBox", new Vector3(c.x - 0.3f + b * 0.3f, y + 0.17f, c.z), new Vector3(0.26f, 0.3f, 0.28f),
                        (row + b) % 2 == 0 ? mPaper : mAccent, false);
            }
        }

        // ================================================================== Doors

        private static void BuildDoors(Transform t)
        {
            // Corridor -> meeting rooms (door panel slides north along the glass)
            Door(t, "Door_ConferenceRoom", "Conference room", PartitionX, ConfDoorZ0, ConfDoorZ1, ChapterFourDirector.FlagVictoriaReady, "Open", false, 1f);
            Door(t, "Door_Boardroom", "Executive boardroom", PartitionX, BoardDoorZ0, BoardDoorZ1, ChapterFourDirector.FlagOliviaDone, "Open", false, 1f);
            // Boardroom -> archive: opens with the contractor's access card (E08); slides south into the solid wall
            Door(t, "Door_ExecutiveArchive", "executive archive", ArchiveWallX, ArchDoorZ0, ArchDoorZ1,
                 ChapterFourDirector.FlagMarcusDone, "Use access card on", true, -1f);
        }

        /// <summary>Glass sliding door in a wall along Z (same style as the Chapter 2 doors).</summary>
        private static void Door(Transform parent, string name, string displayName, float x, float z0, float z1, string flag, string verb, bool solid, float slide)
        {
            float zc = (z0 + z1) * 0.5f;
            float width = z1 - z0;
            Box(parent, "Jamb", new Vector3(x, DoorH * 0.5f, z0), new Vector3(0.26f, DoorH, 0.06f), mMetal);
            Box(parent, "Jamb", new Vector3(x, DoorH * 0.5f, z1), new Vector3(0.26f, DoorH, 0.06f), mMetal);
            Box(parent, "Lintel", new Vector3(x, DoorH + 0.03f, zc), new Vector3(0.26f, 0.06f, width), mMetal, false);
            Box(parent, "CardReader", new Vector3(x - 0.12f, 1.25f, z0 - 0.25f), new Vector3(0.03f, 0.16f, 0.1f), solid ? mRed : mScreen, false);

            GameObject doorGO = new GameObject(name);
            doorGO.transform.SetParent(parent, false);
            doorGO.transform.position = new Vector3(x, 0f, zc);

            Material panelMat = solid ? mMetal : mGlass;
            GameObject panel = Box(doorGO.transform, "Panel", new Vector3(x, DoorH * 0.5f, zc), new Vector3(0.05f, DoorH - 0.02f, width - 0.04f), panelMat);
            var parts = new List<GameObject> { panel };
            if (!solid)
                parts.Add(Box(panel.transform, "FrostBand", new Vector3(x, 1.3f, zc), new Vector3(0.06f, 0.5f, width - 0.1f),
                              EditorUtil.Glass("HQ_FrostedGlass", new Color(0.9f, 0.95f, 0.97f, 0.55f), 0.4f), false));
            parts.Add(Box(panel.transform, solid ? "RedStrip" : "TealStrip", new Vector3(x, 0.9f, zc), new Vector3(0.065f, 0.02f, width - 0.1f),
                          solid ? mRed : mTeal, false));
            foreach (GameObject go in parts) GameObjectUtility.SetStaticEditorFlags(go, 0); // moving parts must not be static

            StoryDoor door = doorGO.AddComponent<StoryDoor>();
            EditorUtil.SetString(door, "actionLabel", verb);
            EditorUtil.SetString(door, "displayName", displayName);
            EditorUtil.SetString(door, "unlockFlag", flag);
            EditorUtil.SetRef(door, "panel", panel.transform);
            SerializedObject so = new SerializedObject(door);
            so.FindProperty("openOffset").vector3Value = new Vector3(0f, 0f, width * slide);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================== Lights & probes

        private static void BuildLights(Transform t)
        {
            Color cool = new Color(0.92f, 0.96f, 1f);
            for (int z = 0; z < 2; z++)
                NewLight(t, "Archive_Light", LightType.Point, new Vector3(9.25f, 2.6f, 30f + z * 4f), cool, 1.1f, 6f, LightmapBakeType.Baked);
            NewLight(t, "Archive_RedGlow", LightType.Point, new Vector3(11.1f, 0.4f, 32f), new Color(0.9f, 0.15f, 0.2f), 0.35f, 2.5f, LightmapBakeType.Baked);
            NewLight(t, "TerminalGlow", LightType.Point, new Vector3(RecordsDesk.x - 0.5f, 1.2f, RecordsDesk.z), new Color(0.2f, 0.6f, 0.75f), 0.4f, 2.5f, LightmapBakeType.Baked);
        }

        private static void BuildProbes(Transform t)
        {
            Vector3 centre = new Vector3(9.25f, 1.5f, 32f), size = new Vector3(4.5f, 3f, 8f);
            GameObject probeGO = new GameObject("ReflectionProbe_ExecutiveArchive");
            probeGO.transform.SetParent(t, false);
            probeGO.transform.position = centre;
            ReflectionProbe probe = probeGO.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = size;
            probe.boxProjection = true;

            var positions = new List<Vector3>();
            for (float x = 7.8f; x < 11.5f; x += 1.6f)
                for (float z = 29f; z < 36f; z += 2f)
                {
                    positions.Add(new Vector3(x, 0.4f, z));
                    positions.Add(new Vector3(x, 1.8f, z));
                }
            LightProbeGroup group = new GameObject("LightProbes_Chapter4").AddComponent<LightProbeGroup>();
            group.transform.SetParent(t, false);
            group.probePositions = positions.ToArray();
        }

        // ================================================================== Gameplay

        private static void BuildGameplay(Transform root)
        {
            EvidenceData e09 = StoryDataCreator.LoadEvidence("E09");
            EvidenceData e10 = StoryDataCreator.LoadEvidence("E10");

            ScriptedInteractable victoria = Npc(root, "NPC_Victoria", VictoriaSpot, VictoriaYaw);
            ScriptedInteractable marcus = Npc(root, "NPC_Marcus", MarcusSpot, MarcusYaw);
            ScriptedInteractable olivia = Npc(root, "NPC_Olivia", OliviaSpot, OliviaYaw);

            // ---- E09: a new entry on the Chapter 2 research computer
            ComputerTerminal research = FindComponent<ComputerTerminal>("ResearchTerminal");
            if (research != null)
                AddEntry(research, new TerminalEntry
                {
                    title = "Recycle store: deleted project files",
                    requiresFlag = ChapterFourDirector.FlagEthanDone,
                    lockedText = "Recycle store encrypted.\nAsk Ethan how to get in.",
                    grantsEvidence = e09,
                    content = e09 != null ? e09.readableText : "",
                });
            else Debug.LogWarning("CYBERTRACE: ResearchTerminal not found (add the Chapter 2 rooms first). E09 has no computer.");

            // ---- E10: records terminal in the archive (faces west, into the room)
            Vector3 screen = RecordsDesk + new Vector3(0.1f, 1.0f, 0f);
            ComputerTerminal records = Terminal(root, "ArchiveRecordsTerminal (E10)", screen, new Vector3(0.25f, 0.45f, 0.65f),
                "records terminal", "NEXUS EXECUTIVE ARCHIVE", "archive.finance",
                new TerminalEntry
                {
                    title = "Board minutes (index)",
                    content = "BOARD MINUTES \u2014 INDEX\n\nQ1 \u2026 Q3   filed\nQ4        <color=#DB3845>removed from archive</color>\n\nThe last quarter's minutes were taken out.",
                },
                new TerminalEntry
                {
                    title = "Restricted ledger: external payments",
                    grantsEvidence = e10,
                    content = e10 != null ? e10.readableText : "",
                });
            Box(records.transform, "MonitorBezel", screen, new Vector3(0.03f, 0.38f, 0.62f), mMetal, false);
            Box(records.transform, "MonitorScreen", screen + new Vector3(-0.017f, 0f, 0f), new Vector3(0.005f, 0.34f, 0.58f), mScreen, false);
            Box(records.transform, "MonitorStand", new Vector3(screen.x + 0.03f, 0.83f, screen.z), new Vector3(0.06f, 0.16f, 0.06f), mMetal, false);

            // ---- Start point (corridor, facing north toward the meeting rooms)
            GameObject start = new GameObject("Ch4_StartPoint");
            start.transform.SetParent(root, false);
            start.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 19.6f), Quaternion.identity);

            // ---- Director
            GameObject go = new GameObject("ChapterFourDirector");
            go.transform.SetParent(root, false);
            ChapterFourDirector director = go.AddComponent<ChapterFourDirector>();

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("chapterNumber").intValue = 4;
            SetStrings(so.FindProperty("earlierEvidence"), "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08");
            SetStrings(so.FindProperty("earlierFlags"), "ch1_usb_email_read", "ch1_complete", "ch2_research_unlocked", "ch2_complete", "ch3_complete");
            so.FindProperty("sceneAfter").stringValue = "AILab"; // Chapter 5 (loads once that scene exists)
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject ethanGO = GameObject.Find("NPC_Ethan");
            EditorUtil.SetRef(director, "startPoint", start.transform);
            EditorUtil.SetRef(director, "ethan", ethanGO != null ? ethanGO.GetComponent<ScriptedInteractable>() : null);
            EditorUtil.SetRef(director, "victoria", victoria);
            EditorUtil.SetRef(director, "olivia", olivia);
            EditorUtil.SetRef(director, "marcus", marcus);
            EditorUtil.SetRef(director, "intro", StoryDataCreator.LoadDialogue("DLG_Ch4_Intro"));
            EditorUtil.SetRef(director, "ethanInterview", StoryDataCreator.LoadDialogue("DLG_Ch4_Ethan"));
            EditorUtil.SetRef(director, "victoriaDenies", StoryDataCreator.LoadDialogue("DLG_Ch4_VictoriaDenies"));
            EditorUtil.SetRef(director, "victoriaWrongEvidence", StoryDataCreator.LoadDialogue("DLG_Ch4_VictoriaWrongEvidence"));
            EditorUtil.SetRef(director, "victoriaAdmits", StoryDataCreator.LoadDialogue("DLG_Ch4_VictoriaAdmits"));
            EditorUtil.SetRef(director, "oliviaInterview", StoryDataCreator.LoadDialogue("DLG_Ch4_Olivia"));
            EditorUtil.SetRef(director, "marcusCalm", StoryDataCreator.LoadDialogue("DLG_Ch4_MarcusCalm"));
            EditorUtil.SetRef(director, "marcusWrongEvidence", StoryDataCreator.LoadDialogue("DLG_Ch4_MarcusWrongEvidence"));
            EditorUtil.SetRef(director, "marcusPressed", StoryDataCreator.LoadDialogue("DLG_Ch4_MarcusPressed"));
            EditorUtil.SetRef(director, "archiveDialogue", StoryDataCreator.LoadDialogue("DLG_Ch4_Archive"));
            EditorUtil.SetRef(director, "endingDialogue", StoryDataCreator.LoadDialogue("DLG_Ch4_Ending"));
        }

        /// <summary>A person the chapter script can talk to (model added by Apply HQ Dressing).</summary>
        private static ScriptedInteractable Npc(Transform parent, string name, Vector3 position, float yaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.35f;
            return go.AddComponent<ScriptedInteractable>();
        }

        /// <summary>Adds one entry to an existing computer (replaces an entry with the same title).</summary>
        private static void AddEntry(ComputerTerminal terminal, TerminalEntry entry)
        {
            SerializedObject so = new SerializedObject(terminal);
            SerializedProperty list = so.FindProperty("entries");
            int index = list.arraySize;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue == entry.title) index = i;
            if (index == list.arraySize) list.arraySize++;
            SerializedProperty e = list.GetArrayElementAtIndex(index);
            e.FindPropertyRelative("title").stringValue = entry.title;
            e.FindPropertyRelative("content").stringValue = entry.content ?? "";
            e.FindPropertyRelative("requiresEvidenceId").stringValue = entry.requiresEvidenceId ?? "";
            e.FindPropertyRelative("lockedText").stringValue = entry.lockedText ?? "ACCESS DENIED";
            e.FindPropertyRelative("grantsEvidence").objectReferenceValue = entry.grantsEvidence;
            e.FindPropertyRelative("setsFlag").stringValue = entry.setsFlag ?? "";
            e.FindPropertyRelative("requiresFlag").stringValue = entry.requiresFlag ?? "";
            e.FindPropertyRelative("puzzleId").stringValue = entry.puzzleId ?? "";
            e.FindPropertyRelative("intrusionText").stringValue = entry.intrusionText ?? "";
            e.FindPropertyRelative("intrusionSetsFlag").stringValue = entry.intrusionSetsFlag ?? "";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================== Chapter order

        /// <summary>
        /// One ChapterSequencer runs every chapter in this scene in number order (1, 2, 4...).
        /// Each chapter's "Scene After" moves the story to another scene (Chapter 2 -> ServerRoom).
        /// </summary>
        public static void RebuildSequencer(Transform gameplayRoot)
        {
            // Exactly one sequencer: keep the "ChapterSequencer" object, remove any extra copy (two would run the story twice).
            ChapterSequencer sequencer = null;
            ChapterSequencer[] all = Object.FindObjectsByType<ChapterSequencer>(FindObjectsInactive.Include);
            foreach (ChapterSequencer s in all) if (s.gameObject.name == "ChapterSequencer") { sequencer = s; break; }
            if (sequencer == null && all.Length > 0) sequencer = all[0];
            foreach (ChapterSequencer s in all)
            {
                if (s == sequencer) continue;
                if (s.gameObject.name == "ChapterSequencer" && s.GetComponents<Component>().Length <= 2) Object.DestroyImmediate(s.gameObject);
                else Object.DestroyImmediate(s);
            }
            if (sequencer == null)
            {
                GameObject go = new GameObject("ChapterSequencer");
                go.transform.SetParent(gameplayRoot, false);
                sequencer = go.AddComponent<ChapterSequencer>();
            }
            var directors = new List<ChapterDirector>(Object.FindObjectsByType<ChapterDirector>(FindObjectsInactive.Include));
            directors.Sort((a, b) => a.ChapterNumber.CompareTo(b.ChapterNumber));
            EditorUtil.SetRefArray(sequencer, "chapters", directors.ConvertAll(d => (Object)d).ToArray());
            PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
            if (player != null) EditorUtil.SetRef(sequencer, "player", player.transform);
            EditorUtil.SetString(sequencer, "nextSceneName", ""); // each chapter names its own next scene
        }

        /// <summary>ServerRoom: after Chapter 3, load Headquarters (Chapter 4). Opens and saves the ServerRoom scene.</summary>
        public static bool LinkServerRoomToHeadquarters(string returnToScene)
        {
            if (!System.IO.File.Exists(ServerRoomBuilder.ScenePath)) return false;
            EditorSceneManager.OpenScene(ServerRoomBuilder.ScenePath, OpenSceneMode.Single);
            ChapterThreeDirector ch3 = Object.FindAnyObjectByType<ChapterThreeDirector>();
            if (ch3 != null)
            {
                EditorUtil.SetString(ch3, "sceneAfter", "Headquarters");
                EditorSceneManager.MarkSceneDirty(ch3.gameObject.scene);
                EditorSceneManager.SaveScene(ch3.gameObject.scene);
            }
            if (!string.IsNullOrEmpty(returnToScene)) EditorSceneManager.OpenScene(returnToScene, OpenSceneMode.Single);
            return ch3 != null;
        }

        // ================================================================== Dressing (called by Apply HQ Dressing)

        public static void ApplyChapter4Dressing(Transform root, HQDressingProfile p)
        {
            if (GameObject.Find(WingName) == null) return;

            SetActiveIfFound("ArchiveShelves (built-in)", p.bookshelf == null);
            SetActiveIfFound("ArchiveDesk (built-in)", p.officeDesk == null);
            foreach (Vector3 s in ShelfSpots()) Place(root, p.bookshelf, s, s.z > 32f ? 180f : 0f); // fronts face the room
            Place(root, p.officeDesk, RecordsDesk, -90f);
            Place(root, p.officeChair, RecordsDesk + new Vector3(-0.75f, 0f, 0f), 90f);
            Place(root, p.cabinet, new Vector3(11.1f, 0f, 34.2f), -90f);
            Place(root, p.plant, new Vector3(2.1f, 0f, 20.6f), 0f);
            Place(root, p.plant, new Vector3(2.1f, 0f, 35.4f), 0f);

            PlaceCharacter("NPC_Victoria", p.victoria);
            PlaceCharacter("NPC_Marcus", p.marcus);
            PlaceCharacter("NPC_Olivia", p.olivia);
        }

        // ================================================================== Helpers

        private static T FindComponent<T>(string objectName) where T : Component
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<T>() : null;
        }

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
