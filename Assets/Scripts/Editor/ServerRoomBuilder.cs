using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.Story;
using static Cybertrace.EditorTools.HeadquartersBuilder;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Builds the ServerRoom scene for Chapter 3 (The Network Ghost):
    /// entry vestibule -> server hall (rack walls, open fight area, three terminals)
    /// + maintenance room (where the attacker waits) + emergency exit corridor.
    /// Reuses the Headquarters materials, helpers, post-processing and the HQ_Dressing profile.
    /// Layout (metres, +Z north): vestibule x[-2,2] z[0,6], hall x[-9,9] z[6,24],
    /// maintenance x[9,12] z[14,18], exit corridor x[-8,-5] z[24,29].
    /// </summary>
    public static class ServerRoomBuilder
    {
        public const string ScenePath = "Assets/Scenes/Levels/ServerRoom.unity";
        private const float H = 3.6f;      // hall height
        private const float DoorH = 2.3f;

        private static Material mFloor, mExit;

        [MenuItem("CYBERTRACE/Build Server Room (Chapter 3)", priority = 23)]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("CYBERTRACE", "Rebuild ServerRoom? Manual changes to that scene will be lost.", "Rebuild", "Cancel"))
                return;

            TestSceneBuilder.CreateFolderStructure();
            StoryDataCreator.CreateChapterOne();
            StoryDataCreator.CreateChapterTwo();
            StoryDataCreator.CreateChapterThree();
            HQDressingProfile profile = GetOrCreateProfile();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadMaterials(profile);
            mFloor = EditorUtil.Lit("SR_RaisedFloor", new Color(0.3f, 0.32f, 0.35f), 0.5f, 0.3f);
            mExit = EditorUtil.Emissive("SR_ExitGreen", new Color(0.1f, 0.85f, 0.35f), 2.5f);
            SetupSkyAndAmbient(profile);

            Transform architecture = new GameObject("Architecture").transform;
            BuildVestibule(Group(architecture, "Vestibule"));
            BuildHall(Group(architecture, "ServerHall"));
            BuildMaintenance(Group(architecture, "MaintenanceRoom"));
            BuildExitCorridor(Group(architecture, "EmergencyExitCorridor"));
            BoxUVMapper.Apply(architecture, TexturedMaterials(architecture));

            FacilityAlarm alarm = BuildLighting();
            BuildProbes();
            BuildPostProcessing();

            PlayerRig rig = PlayerRigBuilder.Create(new Vector3(0f, 0.05f, 1.5f), 0f);
            UniversalAdditionalCameraData camData = rig.MainCamera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            GameplaySystemsInstaller.Install();
            Transform gameplay = new GameObject("Gameplay").transform;
            BuildGameplay(gameplay, rig, alarm, profile);
            WireAudio(profile);
            GameObject ambience = GameObject.Find("Audio_OfficeAmbience");
            if (ambience != null) ambience.GetComponent<AudioSource>().volume = 0.1f; // quiet room tone under the server hum

            new GameObject("Dressing");
            ApplyCharacters(profile);

            PolishTool.TuneOpenScene(); // darker mood lighting, dark zone, smooth movement
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorUtil.AddSceneToBuild(ScenePath);
            Debug.Log("CYBERTRACE: ServerRoom built. Set up the attacker (Characters > 7), save, then Generate Lighting.");
        }

        // ================================================================== Architecture

        private static void BuildVestibule(Transform t)
        {
            const float h = 3f;
            Box(t, "Floor", new Vector3(0f, -0.1f, 3f), new Vector3(4f, 0.2f, 6f), mFloor);
            Box(t, "Ceiling", new Vector3(0f, h + 0.05f, 3f), new Vector3(4f, 0.1f, 6f), mCeiling);
            WallAlongZ(t, "Wall_W", 0f, 6f, -2f, h, mWall);
            WallAlongZ(t, "Wall_E", 0f, 6f, 2f, h, mWall);
            WallAlongX(t, "Wall_S", -2f, 2f, 0f, h, mAccent);
            Box(t, "LightPanel", new Vector3(0f, h - 0.01f, 3f), new Vector3(1.2f, 0.02f, 2.4f), mPanel, false);
            WorldText(t, "Sign", "SRV-FACILITY-B  \u2022  RESTRICTED ACCESS", new Vector3(0f, 2.55f, 5.88f), 0f, 3.6f, 0.3f, 22, new Color(0.9f, 0.25f, 0.3f));
            Box(t, "CardReader", new Vector3(1.05f, 1.25f, 5.88f), new Vector3(0.12f, 0.18f, 0.03f), mScreen, false);
        }

        private static void BuildHall(Transform t)
        {
            Box(t, "Floor", new Vector3(0f, -0.1f, 15f), new Vector3(18f, 0.2f, 18f), mFloor);
            Box(t, "Ceiling", new Vector3(0f, H + 0.05f, 15f), new Vector3(18f, 0.1f, 18f), mCeiling);
            // South wall with the security door opening, north wall with the emergency exit opening
            WallAlongX(t, "Wall_S", -9f, 9f, 6f, H, mAccent, (-0.8f, 0.8f, DoorH));
            WallAlongX(t, "Wall_N", -9f, 9f, 24f, H, mAccent, (-7.2f, -5.8f, DoorH));
            WallAlongZ(t, "Wall_W", 6f, 24f, -9f, H, mAccent);
            WallZWithDoor(t, "Wall_E", 6f, 24f, 9f, H, mAccent, 15.3f, 16.7f);

            // Floor grid lines (raised-floor tiles) and teal cold-aisle strips
            for (int i = -7; i <= 7; i += 2)
                Box(t, "TileSeam", new Vector3(i * 0.6f * 1.0f, 0.002f, 15f), new Vector3(0.015f, 0.004f, 18f), mMetal, false);
            Box(t, "TealStrip_W", new Vector3(-7.7f, 0.03f, 15f), new Vector3(0.04f, 0.03f, 14f), mTeal, false);
            Box(t, "TealStrip_E", new Vector3(7.7f, 0.03f, 15f), new Vector3(0.04f, 0.03f, 14f), mTeal, false);

            // Rack walls (built-in architecture: they ARE the room). Fronts face the centre.
            Transform racks = Group(t, "ServerRacks");
            for (int i = 0; i < 22; i++) Rack(racks, new Vector3(-8.45f, 0f, 8.3f + i * 0.64f), true, i);
            for (int i = 0; i < 10; i++)
            {
                Rack(racks, new Vector3(8.45f, 0f, 8.3f + i * 0.64f), false, i + 30);
                Rack(racks, new Vector3(8.45f, 0f, 17.6f + i * 0.64f), false, i + 50);
            }
            // Two short island rows near the entrance (the fight happens in the open middle)
            for (int i = 0; i < 6; i++)
            {
                IslandRack(racks, new Vector3(-5.6f + i * 0.64f, 0f, 8.8f), i);
                IslandRack(racks, new Vector3(2.4f + i * 0.64f, 0f, 8.8f), i + 10);
            }

            // Overhead cable trays
            Box(t, "CableTray_W", new Vector3(-7.9f, 3.05f, 15f), new Vector3(0.5f, 0.08f, 16f), mMetal, false);
            Box(t, "CableTray_E", new Vector3(7.9f, 3.05f, 15f), new Vector3(0.5f, 0.08f, 16f), mMetal, false);
            Box(t, "CableTray_X", new Vector3(0f, 3.05f, 12f), new Vector3(15.5f, 0.08f, 0.4f), mMetal, false);

            // Ceiling light panels (match the lights in BuildLighting)
            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 3; z++)
                    Box(t, "LightPanel", new Vector3(-4.5f + x * 9f, H - 0.01f, 9f + z * 6f), new Vector3(2.4f, 0.02f, 0.6f), mPanel, false);

            // Main console wall (north)
            Box(t, "ConsoleWall_Frame", new Vector3(0f, 2.0f, 23.89f), new Vector3(5.2f, 1.6f, 0.02f), mMetal, false);
            Box(t, "ConsoleWall_Screen", new Vector3(0f, 2.0f, 23.87f), new Vector3(5f, 1.4f, 0.02f), mScreen, false);
            WorldText(t, "ConsoleTitle", "DEADLOCK  \u2022  RESTRICTED SERVICES", new Vector3(0f, 3.0f, 23.86f), 0f, 5f, 0.3f, 26, new Color(0f, 0.85f, 0.85f));

            // Emergency exit sign above the north-west door
            Box(t, "ExitSign", new Vector3(-6.5f, 2.6f, 23.87f), new Vector3(0.6f, 0.22f, 0.03f), mExit, false);
            WorldText(t, "ExitText", "EMERGENCY EXIT", new Vector3(-6.5f, 2.6f, 23.85f), 0f, 0.6f, 0.22f, 12, Color.white);
        }

        private static void BuildMaintenance(Transform t)
        {
            const float h = 3f;
            Box(t, "Floor", new Vector3(10.5f, -0.1f, 16f), new Vector3(3f, 0.2f, 4f), mFloor);
            Box(t, "Ceiling", new Vector3(10.5f, h + 0.05f, 16f), new Vector3(3f, 0.1f, 4f), mCeiling);
            WallAlongZ(t, "Wall_E", 14f, 18f, 12f, h, mWall);
            WallAlongX(t, "Wall_S", 9f, 12f, 14f, h, mWall);
            WallAlongX(t, "Wall_N", 9f, 12f, 18f, h, mWall);
            Box(t, "Pipes", new Vector3(11.8f, 2.4f, 16f), new Vector3(0.15f, 0.15f, 4f), mMetal, false);
            Box(t, "ElectricalPanel", new Vector3(11.85f, 1.4f, 15f), new Vector3(0.12f, 1.0f, 0.7f), mMetal);
            WorldText(t, "Sign", "MAINTENANCE", new Vector3(9.12f, 2.55f, 16f), -90f, 1.4f, 0.25f, 16, new Color(0.8f, 0.85f, 0.9f));
        }

        private static void BuildExitCorridor(Transform t)
        {
            const float h = 3f;
            Box(t, "Floor", new Vector3(-6.5f, -0.1f, 26.5f), new Vector3(3f, 0.2f, 5f), mFloor);
            Box(t, "Ceiling", new Vector3(-6.5f, h + 0.05f, 26.5f), new Vector3(3f, 0.1f, 5f), mCeiling);
            WallAlongZ(t, "Wall_W", 24f, 29f, -8f, h, mWall);
            WallAlongZ(t, "Wall_E", 24f, 29f, -5f, h, mWall);
            WallAlongX(t, "Wall_N", -8f, -5f, 29f, h, mWall);
            Box(t, "ExitLight", new Vector3(-6.5f, h - 0.01f, 26.5f), new Vector3(0.6f, 0.02f, 1.2f), mExit, false);
            Box(t, "StairsSign", new Vector3(-6.5f, 2.2f, 28.88f), new Vector3(1f, 0.35f, 0.03f), mExit, false);
            WorldText(t, "StairsText", "STAIRS  \u2192  GROUND FLOOR", new Vector3(-6.5f, 2.2f, 28.86f), 0f, 1f, 0.35f, 12, Color.white);
        }

        /// <summary>Wall along Z with one doorway (from z0 to z1) and a header above it.</summary>
        private static void WallZWithDoor(Transform t, string name, float z0, float z1, float x, float height, Material m, float door0, float door1)
        {
            WallAlongZ(t, name, z0, door0, x, height, m);
            WallAlongZ(t, name, door1, z1, x, height, m);
            Box(t, name + "_Header", new Vector3(x, DoorH + (height - DoorH) * 0.5f, (door0 + door1) * 0.5f), new Vector3(Wall, height - DoorH, door1 - door0), m);
        }

        /// <summary>Rack against a side wall. westWall = front faces +X.</summary>
        internal static void Rack(Transform parent, Vector3 c, bool westWall, int index)
        {
            float front = westWall ? 1f : -1f;
            Box(parent, "Rack", new Vector3(c.x, 1.05f, c.z), new Vector3(0.9f, 2.1f, 0.6f), mMetal);
            Box(parent, "RackDoor", new Vector3(c.x + front * 0.46f, 1.05f, c.z), new Vector3(0.02f, 1.95f, 0.52f), mGlass, false);
            for (int row = 0; row < 8; row++)
            {
                bool red = (index * 8 + row) % 13 == 5;
                Box(parent, "LED", new Vector3(c.x + front * 0.455f, 0.3f + row * 0.23f, c.z - 0.12f), new Vector3(0.01f, 0.02f, 0.18f), red ? mRed : mTeal, false);
            }
        }

        /// <summary>Free-standing rack, front facing north (+Z) toward the hall.</summary>
        private static void IslandRack(Transform parent, Vector3 c, int index)
        {
            Box(parent, "Rack", new Vector3(c.x, 1.05f, c.z), new Vector3(0.6f, 2.1f, 0.9f), mMetal);
            Box(parent, "RackDoor", new Vector3(c.x, 1.05f, c.z + 0.46f), new Vector3(0.52f, 1.95f, 0.02f), mGlass, false);
            for (int row = 0; row < 8; row++)
            {
                bool red = (index * 8 + row) % 11 == 3;
                Box(parent, "LED", new Vector3(c.x - 0.12f, 0.3f + row * 0.23f, c.z + 0.455f), new Vector3(0.18f, 0.02f, 0.01f), red ? mRed : mTeal, false);
            }
        }

        // ================================================================== Lighting

        /// <summary>
        /// Hall lights are Mixed (not Baked) so the lockdown can flicker and dim them.
        /// Red beacons are realtime spot lights that spin during the alarm.
        /// </summary>
        private static FacilityAlarm BuildLighting()
        {
            Transform t = new GameObject("Lighting").transform;
            var room = new List<Light>();
            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 3; z++)
                    room.Add(NewLight(t, "Hall_Light", LightType.Point, new Vector3(-4.5f + x * 9f, 3.3f, 9f + z * 6f),
                                      new Color(0.92f, 0.96f, 1f), 2.2f, 9f, LightmapBakeType.Mixed));
            room.Add(NewLight(t, "Vestibule_Light", LightType.Point, new Vector3(0f, 2.7f, 3f), new Color(1f, 0.97f, 0.92f), 1.2f, 5f, LightmapBakeType.Mixed));
            room.Add(NewLight(t, "Console_Glow", LightType.Point, new Vector3(0f, 2f, 23.2f), new Color(0.2f, 0.7f, 0.85f), 1f, 5f, LightmapBakeType.Mixed));

            // Teal glow from the rack fronts (baked: it doesn't change)
            NewLight(t, "RackGlow_W", LightType.Point, new Vector3(-7.6f, 1.3f, 15f), new Color(0.1f, 0.75f, 0.8f), 1.2f, 6f, LightmapBakeType.Baked);
            NewLight(t, "RackGlow_E", LightType.Point, new Vector3(7.6f, 1.3f, 15f), new Color(0.1f, 0.75f, 0.8f), 1.2f, 6f, LightmapBakeType.Baked);
            NewLight(t, "Maintenance_Light", LightType.Point, new Vector3(10.5f, 2.7f, 16f), new Color(1f, 0.9f, 0.75f), 0.8f, 4f, LightmapBakeType.Baked);
            NewLight(t, "Exit_Light", LightType.Point, new Vector3(-6.5f, 2.7f, 26.5f), new Color(0.4f, 1f, 0.55f), 0.9f, 5f, LightmapBakeType.Baked);

            var beacons = new List<Light>();
            Vector3[] beaconSpots = { new Vector3(-3f, 3.45f, 15f), new Vector3(3f, 3.45f, 15f), new Vector3(0f, 2.9f, 4.5f) };
            foreach (Vector3 spot in beaconSpots)
            {
                Light beacon = NewLight(t, "AlarmBeacon", LightType.Spot, spot, new Color(1f, 0.1f, 0.12f), 6f, 14f, LightmapBakeType.Realtime);
                beacon.spotAngle = 70f;
                beacon.transform.rotation = Quaternion.Euler(35f, 0f, 0f); // tilted down; spun around Y by FacilityAlarm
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
                ("Vestibule", new Vector3(0f, 1.5f, 3f), new Vector3(4f, 3f, 6f)),
                ("ServerHall", new Vector3(0f, 1.8f, 15f), new Vector3(18f, 3.6f, 18f)),
                ("ExitCorridor", new Vector3(-6.5f, 1.5f, 26.5f), new Vector3(3f, 3f, 5f)),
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
            EvidenceData e07 = StoryDataCreator.LoadEvidence("E07");
            EvidenceData e08 = StoryDataCreator.LoadEvidence("E08");

            // ---- Doors
            StoryDoor entrance = Door(root, "Door_Security", "Security door", new Vector3(0f, 0f, 6f), true, 1.6f, true);
            StoryDoor maintenance = Door(root, "Door_Maintenance", "Maintenance door", new Vector3(9f, 0f, 16f), false, 1.4f, false);
            StoryDoor exit = Door(root, "Door_EmergencyExit", "Emergency exit", new Vector3(-6.5f, 0f, 24f), true, 1.4f, false);

            GameObject zone = new GameObject("ExitZone");
            zone.transform.SetParent(root, false);
            zone.transform.position = new Vector3(-6.5f, 1f, 27.5f);
            BoxCollider zoneCol = zone.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(3f, 2f, 2f);
            TriggerZone trigger = zone.AddComponent<TriggerZone>();
            EditorUtil.SetString(trigger, "setsFlag", ChapterThreeDirector.FlagExitReached);

            // ---- Terminals (standing consoles)
            ComputerTerminal network = Terminal(root, "NetworkMonitor (E07)", Console(root, new Vector3(-6.9f, 0f, 12f), 90f), new Vector3(0.25f, 0.45f, 0.65f),
                "network monitor", "SRV-FACILITY-B \u2014 NETWORK MONITOR", "netops",
                new TerminalEntry { title = "Network connection logs", content = e07 != null ? e07.readableText : "", grantsEvidence = e07 },
                new TerminalEntry
                {
                    title = "External IP addresses",
                    content = "OUTBOUND DESTINATIONS (not on the NEXUS allow-list)\n\n" +
                              "185.220.101.7      14 sessions    <color=#DB3845>flagged</color>\n" +
                              "91.203.5.144        9 sessions    <color=#DB3845>flagged</color>\n" +
                              "45.83.64.12         3 sessions\n\n" +
                              "185.220.101.7 is the same address as the admin-ecole login.",
                });

            ComputerTerminal records = Terminal(root, "AccessTerminal", Console(root, new Vector3(6.9f, 0f, 12f), -90f), new Vector3(0.25f, 0.45f, 0.65f),
                "access terminal", "SRV-FACILITY-B \u2014 ACCESS CONTROL", "facility.sec",
                new TerminalEntry
                {
                    title = "Server access records",
                    setsFlag = ChapterThreeDirector.FlagRecordsRead,
                    content = "FACILITY ACCESS \u2014 LAST 7 DAYS\n\n" +
                              "Mon 23:10   CONTRACTOR BADGE     ENTRY\n" +
                              "Wed 01:02   CONTRACTOR BADGE     ENTRY\n" +
                              "Last night  CONTRACTOR BADGE     ENTRY  (02:01)\n\n" +
                              "Only 6 employees are cleared for this room. None of them were here.",
                },
                new TerminalEntry
                {
                    title = "Unknown connected devices",
                    setsFlag = ChapterThreeDirector.FlagDevicesSeen,
                    content = "DEVICE SCAN\n\n" +
                              "SRV-B-01 \u2026 SRV-B-40      registered\n" +
                              "<color=#DB3845>DEV-7F3A          UNREGISTERED   port 12, rack B-14</color>\n\n" +
                              "DEV-7F3A has accessed DEADLOCK's restricted services 214 times.",
                },
                new TerminalEntry
                {
                    title = "Deleted log entries",
                    content = "LOG INTEGRITY CHECK\n\n" +
                              "02:01 \u2013 02:40   <color=#DB3845>[38 entries deleted]</color>\n" +
                              "Deleted by: admin-ecole\n\n" +
                              "A copy of one deleted file may still be on the main server.",
                });

            ComputerTerminal console = Terminal(root, "MainConsole", Console(root, new Vector3(0f, 0f, 22.9f), 0f), new Vector3(0.65f, 0.45f, 0.25f),
                "main server console", "DEADLOCK \u2014 MAIN SERVER CONSOLE", "root",
                new TerminalEntry
                {
                    title = "Recover deleted file",
                    requiresEvidenceId = "E07",
                    requiresFlag = ChapterThreeDirector.FlagDevicesSeen,
                    lockedText = "Nothing to recover yet.\nCheck the network logs and connected devices first.",
                    setsFlag = ChapterThreeDirector.FlagRecoveryStarted,
                    content = "RECOVERING  deleted_0x7F3A.tmp\nSource: DEADLOCK/config-store\n\n" +
                              "[\u2588\u2588\u2588\u2588\u2591\u2591\u2591\u2591\u2591\u2591]  38%\n\nDo not disconnect...",
                });

            // ---- Attacker (model added by Apply Characters)
            GameObject enemyGO = new GameObject("Enemy_Attacker");
            enemyGO.transform.SetParent(root, false);
            enemyGO.transform.SetPositionAndRotation(new Vector3(10.6f, 0.05f, 16f), Quaternion.Euler(0f, -90f, 0f));
            CharacterController cc = enemyGO.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            enemyGO.AddComponent<Health>();
            EnemyAI enemy = enemyGO.AddComponent<EnemyAI>();
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            temp.name = "TempBody (replaced by the attacker model)";
            Object.DestroyImmediate(temp.GetComponent<Collider>());
            temp.transform.SetParent(enemyGO.transform, false);
            temp.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            temp.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            temp.GetComponent<Renderer>().sharedMaterial = EditorUtil.Lit("Temp_Attacker", new Color(0.08f, 0.08f, 0.1f));

            Transform ambushPoint = Point(root, "AmbushPoint", new Vector3(2.6f, 0f, 19f), -120f);
            Transform playerFight = Point(root, "PlayerFightStart", new Vector3(-0.5f, 0.05f, 16f), 90f);
            Transform enemyFight = Point(root, "AttackerFightStart", new Vector3(2.5f, 0.05f, 16f), -90f);

            // ---- After the fight: E08 card + damaged device (hidden until then)
            EvidenceItem card = EvidenceSpot(root, "Evidence_E08_AccessCard", new Vector3(0f, 0.03f, 0f), new Vector3(0.35f, 0.1f, 0.35f),
                e08, "Pick up", "access card", true);
            Box(card.transform, "Card", card.transform.position + Vector3.up * 0.005f, new Vector3(0.085f, 0.004f, 0.054f), mWhiteSolid, false);
            Box(card.transform, "Stripe", card.transform.position + new Vector3(0f, 0.008f, -0.012f), new Vector3(0.085f, 0.002f, 0.012f), mRed, false);

            GameObject deviceGO = new GameObject("CommDevice");
            deviceGO.transform.SetParent(root, false);
            BoxCollider deviceCol = deviceGO.AddComponent<BoxCollider>();
            deviceCol.isTrigger = true;
            deviceCol.size = new Vector3(0.35f, 0.15f, 0.35f);
            ScriptedInteractable device = deviceGO.AddComponent<ScriptedInteractable>();
            Box(deviceGO.transform, "Body", new Vector3(0f, 0.02f, 0f), new Vector3(0.07f, 0.03f, 0.13f), mMetal, false);
            Box(deviceGO.transform, "CrackedScreen", new Vector3(0f, 0.036f, 0.02f), new Vector3(0.055f, 0.002f, 0.06f), mScreen, false);
            Box(deviceGO.transform, "LED", new Vector3(0.025f, 0.037f, -0.045f), new Vector3(0.008f, 0.004f, 0.008f), mRed, false);
            foreach (Transform child in deviceGO.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
            foreach (Transform child in card.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);

            // ---- Director + sequencer
            Transform start = Point(root, "Ch3_StartPoint", new Vector3(0f, 0.05f, 1.5f), 0f);
            GameObject go = new GameObject("ChapterThreeDirector");
            go.transform.SetParent(root, false);
            ChapterThreeDirector director = go.AddComponent<ChapterThreeDirector>();

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("chapterNumber").intValue = 3;
            SetStrings(so.FindProperty("earlierEvidence"), "E01", "E02", "E03", "E04", "E05", "E06");
            SetStrings(so.FindProperty("earlierFlags"), "ch1_usb_email_read", "ch1_complete", "ch2_complete");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtil.SetRef(director, "startPoint", start);
            EditorUtil.SetRef(director, "playerMovement", rig.Movement);
            EditorUtil.SetRef(director, "playerLook", rig.Look);
            EditorUtil.SetRef(director, "playerCombat", rig.Root.GetComponent<PlayerCombat>());
            EditorUtil.SetRef(director, "cameraManager", rig.CameraManager);
            EditorUtil.SetRef(director, "attacker", enemy);
            EditorUtil.SetRef(director, "ambushPoint", ambushPoint);
            EditorUtil.SetRef(director, "playerFightStart", playerFight);
            EditorUtil.SetRef(director, "attackerFightStart", enemyFight);
            EditorUtil.SetRef(director, "alarm", alarm);
            EditorUtil.SetRef(director, "entranceDoor", entrance);
            EditorUtil.SetRef(director, "maintenanceDoor", maintenance);
            EditorUtil.SetRef(director, "emergencyExit", exit);
            EditorUtil.SetRef(director, "accessCard", card);
            EditorUtil.SetRef(director, "commDevice", device);
            EditorUtil.SetRef(director, "introDialogue", StoryDataCreator.LoadDialogue("DLG_Ch3_Intro"));
            EditorUtil.SetRef(director, "ambushDialogue", StoryDataCreator.LoadDialogue("DLG_Ch3_Ambush"));
            EditorUtil.SetRef(director, "recordingDialogue", StoryDataCreator.LoadDialogue("DLG_Ch3_Recording"));
            EditorUtil.SetRef(director, "endingDialogue", StoryDataCreator.LoadDialogue("DLG_Ch3_Ending"));
            EditorUtil.SetString(director, "sceneAfter", "Headquarters"); // Chapter 4 continues at HQ
            if (profile.alarmSound != null) EditorUtil.SetRef(alarm, "alarmClip", profile.alarmSound);

            ChapterSequencer sequencer = new GameObject("ChapterSequencer").AddComponent<ChapterSequencer>();
            sequencer.transform.SetParent(root, false);
            EditorUtil.SetRefArray(sequencer, "chapters", new Object[] { director });
            EditorUtil.SetRef(sequencer, "player", rig.Root.transform);

            var fader = Object.FindAnyObjectByType<Cybertrace.UI.ScreenFader>();
            if (fader != null) EditorUtil.SetBool(fader, "startBlack", true);
        }

        /// <summary>Standing terminal console facing `yaw`. Returns the screen centre (for the terminal collider).</summary>
        internal static Vector3 Console(Transform parent, Vector3 floor, float yaw)
        {
            Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            Transform t = Group(parent, "Console");
            GameObject stand = Box(t, "Stand", floor + Vector3.up * 0.5f, new Vector3(0.5f, 1.0f, 0.4f), mMetal);
            GameObject head = Box(t, "Head", floor + Vector3.up * 1.25f + r * new Vector3(0f, 0f, 0.05f), new Vector3(0.7f, 0.48f, 0.08f), mMetal, false);
            GameObject screen = Box(t, "Screen", floor + Vector3.up * 1.25f + r * new Vector3(0f, 0f, 0.005f), new Vector3(0.64f, 0.42f, 0.01f), mScreen, false);
            foreach (GameObject g in new[] { stand, head, screen }) g.transform.rotation = r * Quaternion.Euler(0f, 180f, 0f);
            return floor + Vector3.up * 1.25f;
        }

        /// <summary>Sliding security door (frosted glass with a teal strip) using StoryDoor.</summary>
        internal static StoryDoor Door(Transform parent, string name, string displayName, Vector3 centre, bool alongX, float width, bool startOpen)
        {
            Vector3 panelSize = alongX ? new Vector3(width - 0.04f, DoorH - 0.02f, 0.06f) : new Vector3(0.06f, DoorH - 0.02f, width - 0.04f);
            Vector3 slide = alongX ? new Vector3(width, 0f, 0f) : new Vector3(0f, 0f, width);
            Vector3 jambOffset = alongX ? new Vector3(width * 0.5f, 0f, 0f) : new Vector3(0f, 0f, width * 0.5f);
            Vector3 jambSize = alongX ? new Vector3(0.06f, DoorH, 0.26f) : new Vector3(0.26f, DoorH, 0.06f);

            Box(parent, "Jamb", centre - jambOffset + Vector3.up * DoorH * 0.5f, jambSize, mMetal);
            Box(parent, "Jamb", centre + jambOffset + Vector3.up * DoorH * 0.5f, jambSize, mMetal);

            GameObject doorGO = new GameObject(name);
            doorGO.transform.SetParent(parent, false);
            doorGO.transform.position = centre;
            GameObject panel = Box(doorGO.transform, "Panel", centre + Vector3.up * DoorH * 0.5f, panelSize, mMetal);
            Vector3 stripSize = alongX ? new Vector3(width - 0.1f, 0.03f, 0.065f) : new Vector3(0.065f, 0.03f, width - 0.1f);
            GameObject strip = Box(panel.transform, "TealStrip", centre + Vector3.up * 1.2f, stripSize, mTeal, false);
            Vector3 windowSize = alongX ? new Vector3(width * 0.5f, 0.5f, 0.07f) : new Vector3(0.07f, 0.5f, width * 0.5f);
            GameObject window = Box(panel.transform, "Window", centre + Vector3.up * 1.65f, windowSize,
                                    EditorUtil.Glass("HQ_FrostedGlass", new Color(0.9f, 0.95f, 0.97f, 0.55f), 0.4f), false);
            foreach (GameObject g in new[] { panel, strip, window }) GameObjectUtility.SetStaticEditorFlags(g, 0); // moving parts

            StoryDoor door = doorGO.AddComponent<StoryDoor>();
            EditorUtil.SetString(door, "actionLabel", "Open");
            EditorUtil.SetString(door, "displayName", displayName);
            EditorUtil.SetString(door, "unlockFlag", "");
            EditorUtil.SetRef(door, "panel", panel.transform);
            EditorUtil.SetBool(door, "startOpen", startOpen);
            SerializedObject so = new SerializedObject(door);
            so.FindProperty("openOffset").vector3Value = slide;
            so.ApplyModifiedPropertiesWithoutUndo();
            return door;
        }

        // ================================================================== Characters

        [MenuItem("CYBERTRACE/Apply Server Room Characters", priority = 24)]
        public static void ApplyCharactersMenu()
        {
            if (GameObject.Find("Enemy_Attacker") == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Open the ServerRoom scene first.", "OK");
                return;
            }
            ApplyCharacters(GetOrCreateProfile());
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        /// <summary>Alex (from the profile's alexModel) and the attacker model.</summary>
        public static void ApplyCharacters(HQDressingProfile p)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && p.alexModel != null) CharacterSetupTool.AttachAlex(player, p.alexModel);

            // The attacker: his own calm/guard controller (normal stance on the walk-in and while talking, fists up only in
            // the fight). The boxing idle everywhere made his feet shuffle while he stood still.
            CharacterSetupTool.PrepareMixamo();
            GameObject attackerPrefab = p.attacker; // read before saving assets (that can unload the profile object)
            bool hasAttacker = attackerPrefab != null;
            GameObject fighter = AILabBuilder.FighterVariant(attackerPrefab, "Attacker_Fighter", "AC_AttackerCalm");
            PlaceCharacter("Enemy_Attacker", fighter != null ? fighter : attackerPrefab);
            GameObject enemy = GameObject.Find("Enemy_Attacker");
            if (enemy != null && fighter != null)
                EditorUtil.SetRef(enemy.GetComponent<EnemyAI>(), "fallbackController",
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Controllers/AC_AttackerCalm.controller"));
            if (enemy != null)
            {
                Transform temp = enemy.transform.Find("TempBody (replaced by the attacker model)");
                if (temp != null) temp.gameObject.SetActive(!hasAttacker);
            }
        }

        // ================================================================== Helpers

        internal static Transform Point(Transform parent, string name, Vector3 position, float yaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }

        private static void SetStrings(SerializedProperty array, params string[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }
}
