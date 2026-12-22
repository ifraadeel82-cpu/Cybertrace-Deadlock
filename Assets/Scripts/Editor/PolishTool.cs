using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Player;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Apply Polish (All Scenes)
    ///
    /// One click for the "make it feel real" pass, in Headquarters and ServerRoom:
    ///  1. Props: Poly Haven tea set, cups, notepads, stationery, binders, coffee carts, wall clock
    ///     become prefabs (Assets/Prefabs/Props/PH_*.prefab) and are placed on desks and tables.
    ///  2. People: office workers typing at the IT/research desks (Characters > 11), Olivia seated at
    ///     her desk, Victoria and Marcus seated at the meeting tables (if the Mixamo clips are there).
    ///  3. Mood: darker corridor, CEO office, research office, archive and server hall ("dark zones"
    ///     with local post-processing + dimmer lights). Reception stays bright.
    ///  4. Smooth play: faster walk/run, lighter camera lag, PerformanceGuard (no shadow overload).
    ///  5. Voices: links the AI voice clips to every dialogue line.
    /// Safe to run again. Afterwards: Generate Lighting (and wait for it to finish before pressing Play).
    /// </summary>
    public static partial class PolishTool
    {
        public const string PropRoot = "Assets/Art/Props/PolyHaven";
        public const string PropPrefabs = "Assets/Prefabs/Props";
        private const string TypingController = "AC_NPC_Typing";
        private const string SittingController = "AC_NPC_Sitting";
        private const string DrinkingController = "AC_NPC_Drinking";
        private const string WorkersFolder = "Assets/Art/Characters/Rocketbox/Workers"; // extra people for the office
        private const int DeskSeats = 5;                 // 4 IT desks + 1 research desk
        private const float SeatHeightInClips = 0.47f;   // seat height the Mixamo sitting/typing clips are made for (m)
        private const string DarkProfilePath = "Assets/Settings/PP_DarkZone.asset";

        // Seats (chair positions from the room builders). Characters sit facing the desk/table.
        private static Vector3 Seat(Vector3 desk) => desk + new Vector3(0f, 0f, -0.72f);

        // ================================================================== Menus

        [MenuItem("CYBERTRACE/Apply Polish (All Scenes)", priority = 25)]
        public static void ApplyMenu()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Stop Play mode first (press the Play button again). Changes made while playing are thrown away.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string returnTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var report = new StringBuilder("CYBERTRACE polish\n");

            HQDressingProfile p = HeadquartersBuilder.GetOrCreateProfile();
            ImportProps(p, report);
            MakeSeatedCharacters(p, report);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();

            int linked, missing;
            VoiceLinker.LinkAll(out linked, out missing);
            report.AppendLine($"[OK]   voice lines linked: {linked} (lines without a clip: {missing})");

            foreach (string path in new[] { HeadquartersBuilder.ScenePath, ServerRoomBuilder.ScenePath, AILabBuilder.ScenePath })
            {
                if (!File.Exists(path)) { report.AppendLine($"[SKIP] {path} (not built yet)"); continue; }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (path == HeadquartersBuilder.ScenePath && GameObject.Find("Dressing") != null)
                    HeadquartersBuilder.ApplyDressing(p); // places props + people, then tunes the scene
                else
                {
                    TuneOpenScene();
                    AddScreenContent(null, p); // server room: running logs; AI lab: DEADLOCK defence wall + AI screens
                }
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                report.AppendLine($"[OK]   {path}: props, people, mood lighting, movement");
            }
            if (!string.IsNullOrEmpty(returnTo) && File.Exists(returnTo)) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);

            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("CYBERTRACE",
                "Polish applied to the built scenes.\n\nNext: open each scene, Generate Lighting, and wait for it to finish " +
                "before pressing Play.\n\nDetails (and anything missing) are in the Console.", "OK");
        }

        [MenuItem("CYBERTRACE/Characters/11. Add Selected Models As Office Workers", priority = 51)]
        public static void AddOfficeWorkers()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Stop Play mode first (press the Play button again). Changes made while playing are thrown away.", "OK");
                return;
            }
            HQDressingProfile profile = HeadquartersBuilder.GetOrCreateProfile();
            var notes = new StringBuilder();
            List<GameObject> models = SelectedPeople(profile, notes);
            int picked = models.Count;
            // Adds to the people set up before (so running it one model at a time also works), max 7, no repeats.
            AddEarlierPeople(profile, models);
            if (picked == 0) models.Clear();
            if (models.Count == 0)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Select the people first: either the Workers FOLDER in the Project window, " +
                    "or several Rocketbox .fbx models (Ctrl+click). Main characters are skipped automatically.\n\n" + notes, "OK");
                return;
            }
            foreach (GameObject m in models)
            {
                ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m));
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.SaveAndReimport();
                }
            }
            for (int i = 0; i < models.Count; i++) models[i] = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(models[i]));

            CharacterSetupTool.PrepareMixamo();
            AnimatorController typing = SeatedController(TypingController, CharacterSetupTool.FindClip("typing"), null);
            if (typing == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Typing.fbx is missing. Download the Mixamo animation \"Typing\" " +
                    "(FBX for Unity, Without Skin) into Assets/Animations/Mixamo, then try again.", "OK");
                return;
            }

            // First 5 people type at the desks. People 6 and 7 (or, with fewer models, the last two) sip coffee.
            var prefabs = new List<GameObject>();
            int seated = Mathf.Min(models.Count, DeskSeats);
            for (int i = 0; i < seated; i++)
                prefabs.Add(CharacterSetupTool.SaveCharacterPrefab(models[i], "OfficeWorker_" + (i + 1), typing, SeatedExtras));

            var drinkers = new List<GameObject>();
            AnimatorController drinking = null; // (coffee drinkers removed at the user's request)
            if (drinking != null)
            {
                for (int k = 0; k < 2; k++)
                {
                    int m = models.Count > DeskSeats ? DeskSeats + k : models.Count - 1 - k;
                    if (m < 0 || m >= models.Count) continue;
                    drinkers.Add(CharacterSetupTool.SaveCharacterPrefab(models[m], "CoffeeDrinker_" + (k + 1), drinking, SeatedExtras));
                }
            }
            else Debug.LogWarning("CYBERTRACE: Drinking.fbx (Mixamo) not found, so nobody sips coffee yet. Add it and run Characters > 11 again.");

            HQDressingProfile p = profile;
            if (p.visitorChair == null || p.officeChair == null || p.handCup == null || p.keyboard == null || p.meetingTable == null)
                ImportProps(p, new StringBuilder()); // chairs + cups, so nobody sits on air or holds nothing
            p.officeWorkers = prefabs.ToArray();
            p.coffeeDrinkers = drinkers.ToArray();
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();

            if (HeadquartersBuilder.HeadquartersIsOpen())
            {
                HeadquartersBuilder.ApplyDressing(p);
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            var used = new StringBuilder();
            for (int i = 0; i < models.Count; i++) used.AppendLine($"  {i + 1}. {models[i].name}{(i < DeskSeats ? "  (typing)" : "  (coffee)")}");
            Debug.Log("CYBERTRACE: people used for Characters > 11:\n" + used + notes);
            EditorUtility.DisplayDialog("CYBERTRACE", $"{models.Count} different people found.\n\n{used}\n{notes}" +
                (models.Count < DeskSeats + 2 ? $"\nTip: {DeskSeats + 2} different people (5 typists + 2 coffee drinkers) means nobody repeats." : ""), "OK");
            Debug.Log($"CYBERTRACE: {prefabs.Count} office worker(s) and {drinkers.Count} coffee drinker(s) saved to the HQ_Dressing profile" +
                      (HeadquartersBuilder.HeadquartersIsOpen() ? " and seated at the desks. Save the scene." : ". Run Apply Polish or Apply HQ Dressing."));
        }

        private static string PersonKey(string path)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            return name.EndsWith("_facial") ? name.Substring(0, name.Length - "_facial".Length) : name;
        }

        /// <summary>Puts the source models of the workers already in the profile in front of the new picks (no duplicates).</summary>
        private static void AddEarlierPeople(HQDressingProfile p, List<GameObject> models)
        {
            var earlier = new List<GameObject>();
            var all = new List<GameObject>();
            if (p.officeWorkers != null) all.AddRange(p.officeWorkers);
            if (p.coffeeDrinkers != null) all.AddRange(p.coffeeDrinkers);
            foreach (GameObject prefab in all)
            {
                if (prefab == null) continue;
                GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(prefab);
                if (source == null || source == prefab) continue;
                string path = AssetDatabase.GetAssetPath(source);
                if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is ModelImporter)) continue;
                earlier.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
            var names = new HashSet<string>();
            var merged = new List<GameObject>();
            foreach (GameObject m in models)
                if (m != null && names.Add(PersonKey(AssetDatabase.GetAssetPath(m)))) merged.Add(m);  // new picks first...
            var mains = new HashSet<string>();
            foreach (GameObject main in new[] { p.alexModel, p.receptionist, p.securityGuard, p.adrianBody, p.ethan, p.attacker,
                                                p.victoria, p.olivia, p.marcus })
            {
                if (main == null) continue;
                GameObject src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(main);
                mains.Add(PersonKey(AssetDatabase.GetAssetPath(src != null ? src : main)));
            }
            foreach (GameObject m in earlier)
            {
                if (m == null) continue;
                string key = PersonKey(AssetDatabase.GetAssetPath(m));
                if (!mains.Contains(key) && names.Add(key)) merged.Add(m);  // ...then earlier ones (never a main character)
            }
            if (merged.Count > DeskSeats + 2) merged.RemoveRange(DeskSeats + 2, merged.Count - (DeskSeats + 2));
            models.Clear();
            models.AddRange(merged);
        }

        /// <summary>Start the office workers again from nothing (then select people and run Characters > 11).</summary>
        [MenuItem("CYBERTRACE/Characters/12. Clear Office Workers", priority = 52)]
        public static void ClearOfficeWorkers()
        {
            HQDressingProfile p = HeadquartersBuilder.GetOrCreateProfile();
            p.officeWorkers = new GameObject[0];
            p.coffeeDrinkers = new GameObject[0];
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            if (HeadquartersBuilder.HeadquartersIsOpen())
            {
                HeadquartersBuilder.ApplyDressing(p);
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            Debug.Log("CYBERTRACE: office workers cleared. Select people (or the Workers folder) and run Characters > 11.");
        }

        /// <summary>
        /// The character models picked in the Project window: selected .fbx files, or every character model inside a
        /// selected folder. Skips animation-only files, main characters and copies of the same Rocketbox person.
        /// </summary>
        private static List<GameObject> SelectedPeople(HQDressingProfile p, StringBuilder notes)
        {
            var paths = new List<string>();
            foreach (Object o in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(o);
                if (string.IsNullOrEmpty(path)) continue;
                if (AssetDatabase.IsValidFolder(path))
                {
                    foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { path }))
                        paths.Add(AssetDatabase.GUIDToAssetPath(guid));
                }
                else paths.Add(path);
            }
            // Selecting folders in the Project window's left tree doesn't always change the selection, so the
            // usual Workers folder is always searched as well.
            if (AssetDatabase.IsValidFolder(WorkersFolder))
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { WorkersFolder }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths = new List<string>(new HashSet<string>(paths));
            paths.Sort();

            var mainPaths = new HashSet<string>();
            var mainPeople = new HashSet<string>(); // same Rocketbox person copied into another folder counts too
            foreach (GameObject main in new[] { p.alexModel, p.receptionist, p.securityGuard, p.adrianBody, p.ethan, p.attacker,
                                                p.victoria, p.olivia, p.marcus })
            {
                if (main == null) continue;
                GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(main);
                string sp = AssetDatabase.GetAssetPath(source != null ? source : main);
                if (!string.IsNullOrEmpty(sp)) { mainPaths.Add(sp); mainPeople.Add(PersonKey(sp)); }
            }

            var people = new List<GameObject>();
            var seen = new Dictionary<string, string>(); // file name -> first path (same Rocketbox person = same file name)
            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter)) continue;
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null || model.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue; // animation-only FBX
                if (mainPaths.Contains(path) || mainPeople.Contains(PersonKey(path)))
                {
                    notes.AppendLine($"Skipped {model.name}: looks exactly like a main character (Alex, Ethan, Olivia, Victoria, Marcus...).");
                    continue;
                }
                // Rocketbox ships each person twice: Name.fbx and Name_facial.fbx (same body + face shapes). One person.
                string file = PersonKey(path);
                if (seen.ContainsKey(file))
                {
                    if (!System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant().EndsWith("_facial"))
                        notes.AppendLine($"Skipped {path}: the same person as {seen[file]} (download a different Rocketbox model for variety).");
                    continue;
                }
                seen[file] = path;
                people.Add(model);
                if (System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant().EndsWith("_facial"))
                {
                    // Prefer the plain file if it exists next to the facial one.
                    string plain = path.Substring(0, path.Length - "_facial.fbx".Length) + ".fbx";
                    GameObject plainModel = AssetDatabase.LoadAssetAtPath<GameObject>(plain);
                    if (plainModel != null) { people[people.Count - 1] = plainModel; seen[file] = plain; }
                }
            }
            return people;
        }

        // ================================================================== Dressing (called by HeadquartersBuilder.ApplyDressing)

        public static void ApplyPolishDressing(Transform root, HQDressingProfile p)
        {
            hipsCache.Clear();        // prefabs may have been re-made since the last run
            CharacterSetupTool.PrepareMixamo();
            CharacterSetupTool.RefreshNpcIdleController(); // story NPCs: Talking + extra idles if downloaded
            Physics.SyncTransforms(); // furniture just placed: let the raycasts below see it
            List<Transform> mice = PlaceMice(root, p); // beside every keyboard; typists get theirs under the hand
            bool itWing = GameObject.Find(HeadquartersChapter2Builder.WingName) != null;
            bool ch4Wing = GameObject.Find(HeadquartersChapter4Builder.WingName) != null;

            // ---- Props: reception and checkpoint
            // (Reception waiting-area chairs and tea set removed at the user's request.)
            OnTable(root, p.coffeeCup, new Vector3(-3.55f, 0f, 7.85f), 30f, 0f, true);   // reception desk
            OnTable(root, p.coffeeCup, new Vector3(-2.75f, 0f, 15.95f), -40f, 0f, true); // guard desk
            // (Coffee trolley removed from reception at the user's request: it had no purpose there.)
            Transform drinkers = HeadquartersBuilder.Group(root, "CoffeeDrinkers");
            // (Coffee-drinking people removed at the user's request: the drinking animation didn't look right.)
            HeadquartersBuilder.Place(root, p.wallClock, new Vector3(6.89f, 2.35f, 5.4f), -90f);

            // ---- Meeting rooms and CEO office
            for (int i = 0; i < 2; i++)
            {
                float zc = 24f + i * 8f;
                // (No full tea set: its cups, pot and saucers stand in a row like a shop display.)
                // Kept well inside the table edge, and only placed where the table really is (no cups floating in the air).
                OnTable(root, p.coffeeCup, new Vector3(3.95f, 0f, zc - 1.1f), 10f, 0.75f, true);
                OnTable(root, p.coffeeCup, new Vector3(4.55f, 0f, zc + 0.6f), 200f, 0.75f, true);
                OnTable(root, p.notepads, new Vector3(3.95f, 0f, zc + 1.0f), 90f, 0.75f, true);
            }
            // CEO coffee table: two cups, as if a meeting was interrupted (the full tea set looked like a shop display).
            // The table is first centred in front of the sofa, then the cups go on it (not at fixed spots).
            GameObject ceoTable = AlignCoffeeTable(root, new Vector3(4.5f, 0f, 40.6f), new Vector3(3.3f, 0f, 40.6f));
            Physics.SyncTransforms();
            Vector3 tc = ceoTable != null ? BoundsOf(ceoTable).center : new Vector3(3.3f, 0f, 40.6f);
            OnTable(root, p.coffeeCup, new Vector3(tc.x - 0.1f, 0f, tc.z - 0.32f), 25f, 0.45f, true);
            OnTable(root, p.coffeeCup, new Vector3(tc.x + 0.1f, 0f, tc.z + 0.32f), 200f, 0.45f, true);

            // ---- IT department and research office: every desk looks used
            if (itWing)
            {
                var desks = new List<Vector3>(HeadquartersChapter2Builder.ItDesks) { HeadquartersChapter2Builder.EthanDesk };
                desks.AddRange(HeadquartersChapter2Builder.ResearchDesks);
                for (int i = 0; i < desks.Count; i++)
                {
                    Vector3 d = desks[i];
                    OnTable(root, p.coffeeCup, d + new Vector3(0.58f, 0f, -0.12f), i * 47f, 0.75f, false);
                    if (d == HeadquartersChapter2Builder.ResearchDesks[1]) continue; // paper stack already on that side
                    OnTable(root, i % 2 == 0 ? p.notepads : p.stationery, d + new Vector3(-0.52f, 0f, -0.12f), 180f + i * 13f, 0.75f, false);
                }
                foreach (Vector3 d in HeadquartersChapter2Builder.ResearchDesks)
                    OnTable(root, p.binder, d + new Vector3(0.62f, 0f, 0.22f), 175f, 0.75f, false);
                // (The coffee trolley here looked like hospital/lab equipment: an IT network cabinet and a printer instead.)
                PlaceItEquipment(root);
                // Visitor chairs: beside Olivia's desk and Ethan's desk, turned toward the person sitting there
                HeadquartersBuilder.Place(root, p.visitorChair, new Vector3(-5.15f, 0f, 25.55f), -75f);
                HeadquartersBuilder.Place(root, p.visitorChair, new Vector3(-2.95f, 0f, 28.2f), -90f);
                Physics.SyncTransforms();
                // Ethan stands at the network operations wall, watching it (turns to Alex when he walks up).
                StandNpc("NPC_Ethan", p.ethan, HeadquartersChapter2Builder.EthanSpot, HeadquartersChapter2Builder.EthanYaw);

                // Staff typing at the free IT desks and one research desk
                Transform staff = HeadquartersBuilder.Group(root, "OfficeWorkers");
                var seats = new List<Vector3>();
                for (int i = 0; i < 4; i++) seats.Add(HeadquartersChapter2Builder.ItDesks[i]);
                seats.Add(HeadquartersChapter2Builder.ResearchDesks[1]);
                int placed = 0;
                if (p.officeWorkers != null && p.officeWorkers.Length > 0)
                    for (int i = 0; i < seats.Count; i++)
                    {
                        GameObject prefab = p.officeWorkers[i % p.officeWorkers.Length];
                        GameObject worker = prefab != null ? PlaceSeated(staff, prefab, OnChair(root, p, Seat(seats[i]), 0f), 0f) : null;
                        if (worker == null) continue;
                        HookUpDeskHands(worker, root, mice);
                        placed++;
                    }
                if (placed == 0) Object.DestroyImmediate(staff.gameObject);
            }
            if (drinkers.childCount == 0) Object.DestroyImmediate(drinkers.gameObject);

            // ---- Chapter 4: archive desk, seated suspects
            if (ch4Wing)
            {
                Vector3 records = HeadquartersChapter4Builder.RecordsDesk;
                // The terminal faces west (-X): everything goes in front of / beside the screen, never behind it.
                OnTable(root, p.binder, records + new Vector3(0.05f, 0f, 0.55f), 80f, 0.75f, true);
                OnTable(root, p.coffeeCup, records + new Vector3(-0.28f, 0f, -0.45f), 15f, 0.75f, true);
                OnTable(root, p.stationery, records + new Vector3(-0.28f, 0f, 0.4f), 90f, 0.75f, true);

                // Olivia checks the server racks. Victoria and Marcus wait seated at their meeting tables: when Alex
                // questions them he sits down opposite (user asked for an interrogation-style seated meeting with Marcus).
                if (itWing) StandNpc("NPC_Olivia", p.olivia, HeadquartersChapter4Builder.OliviaSpot, HeadquartersChapter4Builder.OliviaYaw);
                if (p.victoriaSeated == null || p.marcusSeated == null) MakeSeatedCharacters(p, new StringBuilder());
                SeatForMeeting(root, p, "NPC_Victoria", p.victoriaSeated, p.victoria,
                               new Vector3(5.2f, 0f, 24f), -90f, new Vector3(3.3f, 0f, 24f), 90f, false);
                SeatForMeeting(root, p, "NPC_Marcus", p.marcusSeated, p.marcus,
                               new Vector3(5.2f, 0f, 32f), -90f, new Vector3(3.3f, 0f, 32f), 90f, true);
            }

            // ---- Furnished CEO office and reception, screens that show work
            DressCeoOffice(root, p);
            DressReception(root, p);
            AlignCoffeeTable(root, new Vector3(6.2f, 0f, 5.4f), new Vector3(5.0f, 0f, 5.4f));
            RepositionLogo();
            AddScreenContent(root, p);
            SetUpFarewell();
        }

        /// <summary>Places a prop on whatever surface is under it (desk, table). Skips if requireHit and nothing is there.</summary>
        private static void OnTable(Transform root, GameObject prefab, Vector3 xz, float yaw, float fallbackY, bool requireHit)
        {
            if (prefab == null) return;
            float y;
            if (!SurfaceY(xz, out y))
            {
                if (requireHit) return;
                y = fallbackY;
            }
            HeadquartersBuilder.Place(root, prefab, new Vector3(xz.x, y, xz.z), yaw);
        }

        /// <summary>Height of the top surface (0.35-1.3 m) under a point, from colliders in the scene.</summary>
        private static bool SurfaceY(Vector3 xz, out float y)
        {
            y = 0f;
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(xz.x, 1.35f, xz.z), Vector3.down, 1.1f, ~0, QueryTriggerInteraction.Ignore);
            float best = -1f;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (h.collider.GetComponentInParent<Animator>() != null) continue; // people
                if (h.point.y > best) best = h.point.y;
            }
            if (best < 0.35f) return false;
            y = best;
            return true;
        }

        // ---- Sitting exactly on the cushion: measure where the clip puts the hips, then move the body so they land on the seat.
        private static readonly Dictionary<GameObject, Vector3> hipsCache = new Dictionary<GameObject, Vector3>();

        /// <summary>Where the character's root must go so its hips (in its seated clip) sit on this seat point.</summary>
        private static Vector3 RootForSeat(GameObject prefab, Vector3 seatPoint, float yaw)
        {
            Vector3 hips;
            if (!SeatedHipsOffset(prefab, out hips))
                return new Vector3(seatPoint.x, seatPoint.y - SeatHeightInClips, seatPoint.z); // fallback: clip's own seat height
            Vector3 wantedHips = seatPoint + Vector3.up * 0.09f; // hip joint sits about 9 cm above the cushion
            return wantedHips - Quaternion.Euler(0f, yaw, 0f) * hips;
        }

        /// <summary>Hips position (relative to the root) half a second into the character's seated clip.</summary>
        private static bool SeatedHipsOffset(GameObject prefab, out Vector3 offset)
        {
            offset = Vector3.zero;
            if (prefab == null) return false;
            if (hipsCache.TryGetValue(prefab, out offset)) return true;

            GameObject temp = Object.Instantiate(prefab);
            temp.hideFlags = HideFlags.HideAndDontSave;
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            bool ok = false;
            try
            {
                Animator animator = temp.GetComponentInChildren<Animator>();
                AnimationClip clip = animator != null && animator.runtimeAnimatorController != null &&
                                     animator.runtimeAnimatorController.animationClips.Length > 0
                    ? animator.runtimeAnimatorController.animationClips[0] : null;
                Transform hipsBone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (clip != null && hipsBone != null)
                {
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(animator.gameObject, clip, Mathf.Min(0.5f, clip.length * 0.5f));
                    AnimationMode.EndSampling();
                    Vector3 local = hipsBone.position - temp.transform.position;
                    AnimationMode.StopAnimationMode();
                    // Sanity check: a seated pose has the hips 0.3-0.75 m up. Anything else (T-pose, failed sample) is ignored.
                    if (local.y > 0.3f && local.y < 0.75f && new Vector2(local.x, local.z).magnitude < 0.6f)
                    {
                        offset = local;
                        ok = true;
                    }
                }
            }
            finally
            {
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(temp);
            }
            if (ok) hipsCache[prefab] = offset;
            else Debug.Log($"CYBERTRACE: couldn't measure the seated pose of {prefab.name}; using the default seat height.");
            return ok;
        }

        /// <summary>A seated character (no static flags: it animates) with a collider so the player can't walk through.</summary>
        private static GameObject PlaceSeated(Transform parent, GameObject prefab, Vector3 position, float yaw)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(RootForSeat(prefab, position, yaw), Quaternion.Euler(0f, yaw, 0f));
            CapsuleCollider col = go.GetComponent<CapsuleCollider>();
            if (col == null) col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.7f, 0.1f);
            col.height = 1.4f;
            col.radius = 0.3f;
            // At runtime the real hips position is measured and the body is moved onto the seat (no floating in front of the chair).
            SeatSnap snap = go.GetComponent<SeatSnap>();
            if (snap == null) snap = go.AddComponent<SeatSnap>();
            snap.hipsTarget = position + Vector3.up * 0.09f;
            return go;
        }

        /// <summary>
        /// Snaps a seat to the real chair placed there (nearest chair within 45 cm) and lifts/lowers the person
        /// to that chair's seat height, so seated people always sit ON a chair. No chair there: one is placed.
        /// </summary>
        private static Vector3 OnChair(Transform root, HQDressingProfile p, Vector3 seat, float yaw, float pullBack = 0f)
        {
            GameObject chair = p.officeChair != null ? p.officeChair : p.visitorChair;
            if (chair == null)
            {
                Debug.LogWarning("CYBERTRACE: no chair prefab in the HQ_Dressing profile. Run CYBERTRACE > Apply Polish (All Scenes).");
                return new Vector3(seat.x, SeatHeightInClips, seat.z);
            }
            Transform best = null;
            float bestDistance = 0.45f;
            foreach (Transform c in root.GetComponentsInChildren<Transform>())
            {
                if (c.parent == null || c == root) continue;
                if (c.name != chair.name && (p.visitorChair == null || c.name != p.visitorChair.name)) continue;
                Vector3 d = c.position - seat;
                d.y = 0f;
                if (d.magnitude < bestDistance) { bestDistance = d.magnitude; best = c; }
            }
            if (best == null)
            {
                GameObject placed = HeadquartersBuilder.Place(root, chair, new Vector3(seat.x, 0f, seat.z), yaw);
                if (placed == null) return new Vector3(seat.x, SeatHeightInClips, seat.z);
                best = placed.transform;
            }

            if (pullBack > 0f) best.position -= Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * pullBack;

            // Seat centre = middle of the chair's visible mesh (pivots differ between chair models),
            // nudged a little to the front, away from the backrest.
            Bounds b = new Bounds(best.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in best.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Vector3 centre = any ? new Vector3(b.center.x, 0f, b.center.z) : new Vector3(best.position.x, 0f, best.position.z);
            centre += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.04f;

            Physics.SyncTransforms();
            float top = -1f;
            foreach (RaycastHit h in Physics.RaycastAll(centre + Vector3.up * 1.3f, Vector3.down, 1.3f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.transform.IsChildOf(best) && h.point.y > 0.3f && h.point.y < 0.7f && h.point.y > top) top = h.point.y;
            return new Vector3(centre.x, top > 0f ? top : SeatHeightInClips, centre.z); // y = seat cushion height
        }

        /// <summary>The standing idle controller the NPCs use (made by Characters > Set Up NPC, or here if missing).</summary>
        private static RuntimeAnimatorController IdleController()
        {
            if (CharacterSetupTool.FindClip("idle") == null) return null;
            return CharacterSetupTool.RefreshNpcIdleController();
        }

        /// <summary>A standing person sipping coffee (Mixamo "Drinking"), with a cup that follows the right hand.</summary>
        private static void PlaceDrinker(Transform parent, HQDressingProfile p, int index, Vector3 position, float yaw)
        {
            if (p.coffeeDrinkers == null || p.coffeeDrinkers.Length == 0) return;
            GameObject prefab = p.coffeeDrinkers[index % p.coffeeDrinkers.Length];
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // Standing idle with the cup in hand (the Mixamo "Drinking" clip is a seated, non-stop sip: looked wrong).
            Animator animator = go.GetComponentInChildren<Animator>();
            RuntimeAnimatorController idle = IdleController();
            if (animator != null && idle != null) animator.runtimeAnimatorController = idle;
            CapsuleCollider col = go.GetComponent<CapsuleCollider>();
            if (col == null) col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.3f;
            HeldProp held = go.GetComponent<HeldProp>();
            if (held == null) held = go.AddComponent<HeldProp>();
            var so = new SerializedObject(held);
            so.FindProperty("propPrefab").objectReferenceValue = p.handCup;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Moves a story NPC (its talk collider too) to a seat and gives it the seated model.</summary>
        /// <summary>Puts a story NPC back on its original standing spot with its standing (idle) model.</summary>
        private static void StandNpc(string spotName, GameObject standingPrefab, Vector3 spotPosition, float yaw)
        {
            GameObject spot = GameObject.Find(spotName);
            if (spot == null) return;
            // Standing now: no seat snapping or seated meeting left over from an earlier layout.
            foreach (SeatSnap old in spot.GetComponents<SeatSnap>()) Object.DestroyImmediate(old);
            foreach (SeatedMeeting old in spot.GetComponents<SeatedMeeting>()) Object.DestroyImmediate(old);
            spot.transform.SetPositionAndRotation(spotPosition, Quaternion.Euler(0f, yaw, 0f));
            if (standingPrefab != null) HeadquartersBuilder.PlaceCharacter(spotName, standingPrefab);
        }

        private static void SeatNpc(string spotName, GameObject seatedPrefab, Vector3 seat, float yaw)
        {
            if (seatedPrefab == null) return; // no sitting clip: the NPC keeps standing at its spot
            GameObject spot = GameObject.Find(spotName);
            if (spot == null) return;
            spot.transform.SetPositionAndRotation(RootForSeat(seatedPrefab, seat, yaw), Quaternion.Euler(0f, yaw, 0f));
            HeadquartersBuilder.PlaceCharacter(spotName, seatedPrefab);
        }

        // ================================================================== Seated characters (prefabs)

        private static void SeatedExtras(GameObject go)
        {
            if (go.GetComponent<AnimatorRandomStart>() == null) go.AddComponent<AnimatorRandomStart>();
        }

        /// <summary>Seated versions of Olivia (typing), Victoria and Marcus (sitting idle), from their standing prefabs.</summary>
        private static void MakeSeatedCharacters(HQDressingProfile p, StringBuilder report)
        {
            CharacterSetupTool.PrepareMixamo();
            AnimationClip typingClip = CharacterSetupTool.FindClip("typing");
            AnimationClip sitIdle = CharacterSetupTool.FindSittingIdle(); // strict: never a stand-up / drinking clip
            AnimatorController typing = SeatedController(TypingController, typingClip, null);
            AnimatorController sitting = SeatedController(SittingController, sitIdle, null);
            // Victoria and Marcus: working on a laptop (typing), and they stop typing when Alex sits down with them.
            AnimatorController work = SeatedController(SeatedWorkController, typingClip != null ? typingClip : sitIdle, sitIdle);

            report.AppendLine("[INFO] Mixamo files: " + CharacterSetupTool.MixamoFileList());
            report.AppendLine($"[INFO] typing clip: {(typingClip != null ? typingClip.name : "NONE")}, sitting clip: {(sitIdle != null ? sitIdle.name : "NONE (optional: Mixamo \"Sitting Idle\")")}");
            if (typing == null) report.AppendLine("[MISS] Typing.fbx (Mixamo) not in Assets/Animations/Mixamo: no typing staff, no laptop work");

            p.oliviaSeated = SeatedVariant(p.olivia, "OliviaPark_Seated", typing, report);
            p.victoriaSeated = SeatedVariant(p.victoria, "VictoriaHayes_Seated", work, report);
            p.marcusSeated = SeatedVariant(p.marcus, "MarcusReed_Seated", work, report);
            p.ethanSeated = SeatedVariant(p.ethan, "EthanCole_Seated", sitting, report);
            if (p.officeWorkers == null || p.officeWorkers.Length == 0)
                report.AppendLine("[MISS] office workers: select 2-5 Rocketbox people, then Characters > 11");
            else
                report.AppendLine($"[OK]   {p.officeWorkers.Length} office worker prefab(s)");
        }

        private static GameObject SeatedVariant(GameObject standing, string name, AnimatorController controller, StringBuilder report)
        {
            if (standing == null || controller == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(standing);
            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator != null) animator.runtimeAnimatorController = controller;
            SeatedExtras(instance);
            EditorUtil.EnsureFolder("Assets/Prefabs/Characters");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"Assets/Prefabs/Characters/{name}.prefab");
            Object.DestroyImmediate(instance);
            report.AppendLine($"[OK]   {name}");
            return prefab;
        }

        // ================================================================== Props (Poly Haven FBX -> prefabs)

        private enum Fit { Floor, Wall }

        /// <summary>
        /// A desk keyboard (104-key layout: main block, space bar, number pad) and a mouse, modelled in code as one mesh,
        /// because there is no CC0 keyboard on Poly Haven. Saved as Assets/Prefabs/Props/Desk_Keyboard.prefab.
        /// </summary>
        private static GameObject MakeKeyboard(StringBuilder report)
        {
            EditorUtil.EnsureFolder(PropPrefabs);
            string meshPath = $"{PropPrefabs}/Desk_Keyboard_Mesh.asset";
            string prefabPath = $"{PropPrefabs}/Desk_Keyboard.prefab";

            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphere = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);

            var body = new List<CombineInstance>();
            var keys = new List<CombineInstance>();
            const float pitch = 0.019f, key = 0.0162f, baseTop = 0.017f;
            body.Add(Part(cube, new Vector3(-0.02f, baseTop * 0.5f, 0f), new Vector3(0.42f, baseTop, 0.145f)));
            // Main block: 5 rows x 15 keys; the bottom row has a long space bar.
            float x0 = -0.215f, z0 = -0.05f;
            for (int row = 0; row < 5; row++)
            {
                float z = z0 + row * pitch;
                if (row == 0)
                {
                    for (int c = 0; c < 3; c++) keys.Add(Key(cube, x0 + c * pitch, z, key, key));
                    keys.Add(Key(cube, x0 + 3 * pitch + pitch * 3.5f - pitch * 0.5f, z, pitch * 7f - 0.0028f, key)); // space bar
                    for (int c = 10; c < 15; c++) keys.Add(Key(cube, x0 + c * pitch, z, key, key));
                    continue;
                }
                for (int c = 0; c < 15; c++) keys.Add(Key(cube, x0 + c * pitch, z, key, key));
            }
            // Function row, a little apart
            for (int c = 0; c < 15; c++) keys.Add(Key(cube, x0 + c * pitch, z0 + 5 * pitch + 0.004f, key, key * 0.8f));
            // Number pad
            for (int row = 0; row < 5; row++)
                for (int c = 0; c < 4; c++)
                    keys.Add(Key(cube, 0.1f + c * pitch, z0 + row * pitch, key, key));
            // (The mouse is a separate prop now, Desk_Mouse, so a typist's hand can rest on it.)

            Mesh bodyMesh = new Mesh(); bodyMesh.CombineMeshes(body.ToArray(), true, true);
            Mesh keyMesh = new Mesh(); keyMesh.CombineMeshes(keys.ToArray(), true, true);
            Mesh mesh = new Mesh { name = "Desk_Keyboard" };
            // Turned so the space bar faces +Z, like the Office Pack keyboard the desk builders expect (they rotate it 180).
            Matrix4x4 turn = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = bodyMesh, transform = turn },
                                       new CombineInstance { mesh = keyMesh, transform = turn } }, false, true);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(bodyMesh);
            Object.DestroyImmediate(keyMesh);

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, meshPath);

            GameObject go = new GameObject("Desk_Keyboard");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                EditorUtil.Lit("Keyboard_Body", new Color(0.07f, 0.075f, 0.085f), 0.35f, 0f),
                EditorUtil.Lit("Keyboard_Keys", new Color(0.13f, 0.135f, 0.15f), 0.25f, 0f)
            };
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            report.AppendLine("[OK]   Desk_Keyboard (keyboard + mouse, modelled in code)");
            return prefab;
        }

        private static CombineInstance Part(Mesh mesh, Vector3 centre, Vector3 size) =>
            new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(centre, Quaternion.identity, size) };

        private static CombineInstance Key(Mesh cube, float x, float z, float width, float depth) =>
            Part(cube, new Vector3(x + width * 0.5f, 0.017f + 0.0045f, z + depth * 0.5f), new Vector3(width, 0.009f, depth));

        /// <summary>
        /// Modern boardroom table for the two meeting rooms when the profile has none (no CC0 conference table on
        /// Poly Haven): 3 m x 1.1 m wood top on two dark metal panel legs with a cable tray. Top at 0.75 m.
        /// </summary>
        private static GameObject MakeMeetingTable(HQDressingProfile p, StringBuilder report)
        {
            EditorUtil.EnsureFolder(PropPrefabs);
            Material wood = EditorUtil.Lit("MeetingTable_Walnut", new Color(0.2f, 0.135f, 0.09f), 0.6f, 0f); // satin dark walnut
            Material metal = EditorUtil.Lit("MeetingTable_Metal", new Color(0.1f, 0.11f, 0.13f), 0.6f, 0.8f);
            Material accent = EditorUtil.Lit("MeetingTable_Edge", new Color(0.05f, 0.06f, 0.08f), 0.4f, 0.2f);

            GameObject go = new GameObject("Meeting_Table");
            TablePart(go.transform, "Top", new Vector3(0f, 0.725f, 0f), new Vector3(3f, 0.05f, 0.95f), wood);
            TablePart(go.transform, "TopEdge", new Vector3(0f, 0.695f, 0f), new Vector3(2.96f, 0.012f, 0.91f), accent);
            // Legs sit BETWEEN the chairs (chairs are at 0 and +-1.1 m), so nobody's knees go through them.
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                TablePart(go.transform, "Leg", new Vector3(x, 0.35f, 0f), new Vector3(0.07f, 0.69f, 0.45f), metal);
                TablePart(go.transform, "Foot", new Vector3(x, 0.01f, 0f), new Vector3(0.12f, 0.02f, 0.6f), metal);
            }
            TablePart(go.transform, "CableTray", new Vector3(0f, 0.6f, 0f), new Vector3(1.0f, 0.06f, 0.2f), metal);
            TablePart(go.transform, "PowerHatch", new Vector3(0f, 0.7515f, 0f), new Vector3(0.36f, 0.004f, 0.12f), accent);

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.375f, 0f);
            box.size = new Vector3(3f, 0.75f, 0.95f);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PropPrefabs}/Meeting_Table.prefab");
            Object.DestroyImmediate(go);
            report.AppendLine("[OK]   Meeting_Table (both meeting rooms)");
            return prefab;
        }

        private static void TablePart(Transform parent, string name, Vector3 centre, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = centre;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>
        /// CEO office furniture for slots left empty in the HQ_Dressing profile: free Poly Haven (CC0) models, so the crime
        /// scene is never a bare room with the monitor floating over Adrian. Used only in the CEO office (other rooms keep
        /// their own look). A prefab you assign in the profile always wins. kind = Desk, Sofa, CoffeeTable, Bookshelf, Cabinet.
        /// </summary>
        internal static GameObject CeoFallback(string kind, StringBuilder report)
        {
            string name = "PH_" + (kind == "Desk" ? "ExecutiveDesk" : kind);
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/{name}.prefab");
            if (existing != null) return existing;
            GameObject made = null;
            switch (kind)
            {
                case "Desk":        made = MakeProp("metal_office_desk", name, null, Fit.Floor, 2f, true, report); SetMetallic(made, 0.55f); break;
                case "Sofa":        made = MakeProp("sofa_02", name, null, Fit.Floor, 1.8f, true, report); break;
                case "CoffeeTable": made = MakeProp("modern_coffee_table_01", name, null, Fit.Floor, 1.2f, true, report); break;
                case "Bookshelf":   made = MakeProp("wooden_display_shelves_01", name, null, Fit.Floor, 1.6f, true, report); break;
                case "Cabinet":     made = MakeProp("drawer_cabinet", name, null, Fit.Floor, 1.9f, true, report); SetMetallic(made, 0.5f); break;
            }
            return made;
        }

        private static void SetMetallic(GameObject prefab, float metallic)
        {
            if (prefab == null) return;
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.HasProperty("_Metallic")) { m.SetFloat("_Metallic", metallic); EditorUtility.SetDirty(m); }
        }

        /// <summary>
        /// Desks, shelves, cabinets: the side with more detail (handles, drawer fronts) is the front. Turn it to +Z.
        /// (For a desk that is the side the person sits on.)
        /// </summary>
        private static void DetailToFront(GameObject root, GameObject inst)
        {
            Bounds b = BoundsOf(root);
            float cut = b.extents.z * 0.5f;
            int front = 0, back = 0;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    float z = mf.transform.TransformPoint(v).z - b.center.z;
                    if (z > cut) front++;
                    else if (z < -cut) back++;
                }
            }
            if (back > front * 1.15f) inst.transform.RotateAround(new Vector3(b.center.x, 0f, b.center.z), Vector3.up, 180f);
        }

        private static void ImportProps(HQDressingProfile p, StringBuilder report)
        {
            EditorUtil.EnsureFolder(PropPrefabs);
            p.coffeeCup  = MakeProp("tea_set_01", "PH_CoffeeCup", new[] { "cup_small_01", "saucer_circular_03" }, Fit.Floor, 0.3f, false, report);
            p.teaSet     = MakeProp("tea_set_01", "PH_TeaSet", null, Fit.Floor, 0.8f, false, report);
            p.notepads   = MakeProp("office_notepads", "PH_Notepads", new[] { "a4_stack", "yellow_pad", "sticky_stack" }, Fit.Floor, 0.6f, false, report);
            p.stationery = MakeProp("stationery_supplies", "PH_Stationery", null, Fit.Floor, 0.5f, false, report);
            p.binder     = MakeProp("binder_notebook", "PH_Binder", new[] { "binder_notebook_closed" }, Fit.Floor, 0.5f, false, report);
            p.coffeeCart = MakeProp("CoffeeCart_01", "PH_CoffeeCart", null, Fit.Floor, 2f, true, report);
            p.wallClock  = MakeProp("wall_clock", "PH_WallClock", null, Fit.Wall, 0.6f, false, report);
            p.handCup    = MakeProp("tea_set_01", "PH_HandCup", new[] { "cup_small_01" }, Fit.Floor, 0.2f, false, report);
            p.visitorChair = MakeProp("modern_arm_chair_01", "PH_VisitorChair", null, Fit.Floor, 1.1f, true, report);
            if (p.keyboard == null || p.keyboard.name == "Desk_Keyboard") p.keyboard = MakeKeyboard(report); // the desks place it (typing needs a keyboard)
            ImportOfficeProps(p, report); // desk lamp, photo frame, wall art, books, plants, desk phone, mouse
            if (p.meetingTable == null || p.meetingTable.name == "Meeting_Table")
                p.meetingTable = MakeMeetingTable(p, report); // cups and tea sets need a table (ours is refreshed each run)
            if (p.officeChair == null && p.visitorChair != null)
            {
                p.officeChair = p.visitorChair; // no desk chair in the profile: seated people still get a chair
                report.AppendLine("[OK]   Office Chair slot was empty: using PH_VisitorChair at desks and tables");
            }
        }

        /// <summary>
        /// Builds a prefab from a Poly Haven model: URP materials from its texture folders, only the parts named
        /// in keep (null = all), and the pivot moved to the bottom centre (Floor) or the back centre facing +Z (Wall).
        /// </summary>
        private static GameObject MakeProp(string asset, string prefabName, string[] keep, Fit fit, float expectedSize,
                                           bool collider, StringBuilder report)
        {
            string folder = $"{PropRoot}/{asset}";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{asset}.fbx");
            if (model == null) { report.AppendLine($"[MISS] {folder}/{asset}.fbx"); return null; }

            Dictionary<string, Material> materials = PropMaterials(folder, asset);
            GameObject root = new GameObject(prefabName);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);

            if (keep != null)
            {
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.gameObject == inst) continue; // already removed with its parent / the file root
                    if (!Matches(r.transform, keep) && !AnyChildMatches(r.transform, keep))
                        Object.DestroyImmediate(r.gameObject);
                }
            }
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = PickMaterial(materials, slots[i], r.name);
                r.sharedMaterials = slots;
                r.shadowCastingMode = expectedSize < 1f ? ShadowCastingMode.Off : ShadowCastingMode.On; // tiny props: no shadow cost
            }

            Bounds b = BoundsOf(root);
            if (b.size.magnitude < 0.0001f) { Object.DestroyImmediate(root); report.AppendLine($"[FAIL] {prefabName}: no mesh"); return null; }
            float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (largest > expectedSize * 20f) inst.transform.localScale *= 0.01f;          // exported in centimetres
            else if (largest < expectedSize * 0.05f) inst.transform.localScale *= 100f;   // exported in kilometres (unlikely)

            if (prefabName == "PH_CoffeeCup") StackCupOnSaucer(inst); // the tea set has them side by side: cup goes in the saucer
            if (fit == Fit.Wall) { if (prefabName == "PH_WallArt") ArtworkToFront(root, inst, true); else FaceForward(root, inst); }
            else if (prefabName == "PH_PhotoFrame") PhotoToFront(root, inst);
            else if (prefabName == "PH_Books") LongSideAlongX(root, inst);
            else if (prefabName == "PH_CoffeeCart") LongSideAlongX(root, inst);
            else if (prefabName.Contains("Chair") || prefabName.Contains("Sofa")) FrontFromBackrest(root, inst);
            else if (prefabName == "PH_CoffeeTable") LongSideAlongX(root, inst);
            else if (prefabName == "PH_ExecutiveDesk" || prefabName == "PH_Bookshelf" || prefabName == "PH_Cabinet")
            {
                LongSideAlongX(root, inst);
                DetailToFront(root, inst);
            }

            b = BoundsOf(root);
            Vector3 pivot = fit == Fit.Wall ? new Vector3(b.center.x, b.center.y, b.min.z) : new Vector3(b.center.x, b.min.y, b.center.z);
            inst.transform.position -= pivot;

            if (collider)
            {
                b = BoundsOf(root);
                BoxCollider box = root.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
                if (prefabName.Contains("Chair"))
                {
                    // Chairs: collider up to seat height only (blocks walking, and its top is the seat for OnChair)
                    box.size = new Vector3(b.size.x, SeatHeightInClips, b.size.z);
                    box.center = new Vector3(b.center.x, SeatHeightInClips * 0.5f, b.center.z);
                }
            }

            string path = $"{PropPrefabs}/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            report.AppendLine($"[OK]   {path}");
            return prefab;
        }

        private static bool Matches(Transform t, string[] keep)
        {
            foreach (string k in keep) if (t.name.Contains(k)) return true;
            return false;
        }

        private static bool AnyChildMatches(Transform t, string[] keep)
        {
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
                if (c != t && Matches(c, keep)) return true;
            return false;
        }

        /// <summary>One URP material per texture folder: "main", or "cart"/"mugs"/"props" for the coffee cart.</summary>
        private static Dictionary<string, Material> PropMaterials(string folder, string asset)
        {
            var map = new Dictionary<string, Material>();
            var settings = new EditorUtil.SurfaceSettings { metresPerTile = 1f, smoothness = 1f };
            foreach (string sub in AssetDatabase.GetSubFolders(folder))
            {
                string key = Path.GetFileName(sub).ToLowerInvariant();
                Material m = EditorUtil.CreateMaterialFromTextureFolder(sub, $"M_PH_{asset}_{key}", settings, false);
                if (m != null && key == "leaves") CutoutLeaves(m, sub); // plant leaves: alpha-cut (PNG with alpha)
                if (m != null) map[key] = m;
            }
            map["glass"] = EditorUtil.Glass("PH_ClockGlass", new Color(0.9f, 0.95f, 1f, 0.18f));
            return map;
        }

        private static Material PickMaterial(Dictionary<string, Material> map, Material original, string rendererName)
        {
            string key = ((original != null ? original.name : "") + " " + rendererName).ToLowerInvariant();
            if (key.Contains("glass")) return map["glass"];
            foreach (KeyValuePair<string, Material> kv in map)
                if (kv.Key != "main" && kv.Key != "glass" && key.Contains(kv.Key)) return kv.Value;
            Material main;
            if (map.TryGetValue("main", out main)) return main;
            foreach (KeyValuePair<string, Material> kv in map) if (kv.Key != "glass") return kv.Value;
            return original;
        }

        private static Bounds BoundsOf(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Wall clock: turn it so the face (the side the hands are on) points +Z.</summary>
        private static void FaceForward(GameObject root, GameObject inst)
        {
            Bounds b = BoundsOf(root);
            Vector3 normal = b.size.x <= b.size.y && b.size.x <= b.size.z ? Vector3.right
                           : b.size.z <= b.size.y ? Vector3.forward : Vector3.up;
            float side = 1f;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.name.ToLowerInvariant().Contains("hand"))
                {
                    float d = Vector3.Dot(r.bounds.center - b.center, normal);
                    if (Mathf.Abs(d) > 0.0001f) side = Mathf.Sign(d);
                    break;
                }
            Quaternion turn = Quaternion.FromToRotation(normal * side, Vector3.forward);
            inst.transform.SetPositionAndRotation(turn * inst.transform.position, turn * inst.transform.rotation);
        }

        /// <summary>
        /// Checks a placed seat (sofa, chair) in the scene and turns it round if its backrest is not on the side of
        /// backDir. Only the middle of the seat is measured (armrests, which can be as tall as the back, are left out):
        /// there the back side is tall (backrest) and the front side is low (cushion).
        /// </summary>
        internal static void TurnBackTo(GameObject placed, Vector3 backDir)
        {
            if (placed == null) return;
            Bounds b = BoundsOf(placed);
            if (b.size.y < 0.1f) return;
            backDir.y = 0f;
            backDir.Normalize();
            Vector3 lateral = Vector3.Cross(Vector3.up, backDir);
            float halfLat = Mathf.Abs(b.extents.x * lateral.x) + Mathf.Abs(b.extents.z * lateral.z);
            float halfDepth = Mathf.Abs(b.extents.x * backDir.x) + Mathf.Abs(b.extents.z * backDir.z);
            float maxBack = float.MinValue, maxFront = float.MinValue;
            foreach (KeyValuePair<Mesh, Transform> part in Meshes(placed))
                foreach (Vector3 v in part.Key.vertices)
                {
                    Vector3 w = part.Value.TransformPoint(v);
                    Vector3 rel = w - b.center;
                    if (Mathf.Abs(Vector3.Dot(rel, lateral)) > halfLat * 0.35f) continue; // armrests
                    float d = Vector3.Dot(rel, backDir);
                    if (d > halfDepth * 0.2f) maxBack = Mathf.Max(maxBack, w.y);
                    else if (d < -halfDepth * 0.2f) maxFront = Mathf.Max(maxFront, w.y);
                }
            if (maxFront > maxBack + 0.05f)
            {
                placed.transform.RotateAround(new Vector3(b.center.x, 0f, b.center.z), Vector3.up, 180f);
                Debug.Log($"CYBERTRACE: turned {placed.name} round so its seat faces into the room.");
            }
        }

        /// <summary>Every mesh of an object (static and skinned) with the transform it is drawn with.</summary>
        internal static List<KeyValuePair<Mesh, Transform>> Meshes(GameObject go)
        {
            var list = new List<KeyValuePair<Mesh, Transform>>();
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) list.Add(new KeyValuePair<Mesh, Transform>(mf.sharedMesh, mf.transform));
            foreach (SkinnedMeshRenderer sr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sr.sharedMesh != null) list.Add(new KeyValuePair<Mesh, Transform>(sr.sharedMesh, sr.transform));
            return list;
        }

        /// <summary>Chair: the backrest is the tallest part. Turn the chair so its back points -Z (a sitter faces +Z).</summary>
        private static void FrontFromBackrest(GameObject root, GameObject inst)
        {
            Bounds b = BoundsOf(root);
            float cut = b.min.y + b.size.y * 0.75f;
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    if (w.y > cut) { sum += w; count++; }
                }
            }
            if (count == 0) return;
            Vector3 back = sum / count - b.center;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0004f) return; // symmetric (stool): nothing to turn
            Quaternion turn = Quaternion.FromToRotation(back.normalized, Vector3.back);
            inst.transform.SetPositionAndRotation(turn * inst.transform.position, turn * inst.transform.rotation);
        }

        /// <summary>
        /// Alex's pistol for the Chapter 5 ending: Poly Haven "Service Pistol" (CC0), only the assembled "a" parts.
        /// Saved as Assets/Prefabs/Props/PH_PistolHeld.prefab with the pivot in the middle of the grip (where the palm
        /// goes), the barrel along +Z, the top along +Y and a child "Muzzle" at the front (muzzle flash point).
        /// The orientation is worked out from the mesh (hammer = back, slide = top), so it does not depend on the export.
        /// </summary>
        internal static GameObject MakePistol(StringBuilder report)
        {
            const string asset = "service_pistol";
            string folder = $"{PropRoot}/{asset}";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{asset}.fbx");
            if (model == null) { report.AppendLine($"[MISS] {folder}/{asset}.fbx (Alex's pistol)"); return null; }

            Dictionary<string, Material> materials = PropMaterials(folder, asset);
            Material metal;
            if (materials.TryGetValue("main", out metal) && metal != null)
            {
                if (metal.HasProperty("_Metallic")) metal.SetFloat("_Metallic", 0.75f);
                if (metal.HasProperty("_Smoothness")) metal.SetFloat("_Smoothness", 0.55f);
                EditorUtility.SetDirty(metal);
            }

            GameObject root = new GameObject("PH_PistolHeld");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "Model";
            inst.transform.SetParent(root.transform, false);

            string[] keep = { "pistol_a", "slide_a", "hammer_a", "trigger_a" };
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.gameObject == inst) continue;
                if (!Matches(r.transform, keep) && !AnyChildMatches(r.transform, keep)) Object.DestroyImmediate(r.gameObject);
            }
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = PickMaterial(materials, slots[i], r.name);
                r.sharedMaterials = slots;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            Bounds b = BoundsOf(root);
            float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (largest < 0.0001f) { Object.DestroyImmediate(root); report.AppendLine("[FAIL] PH_PistolHeld: no mesh"); return null; }
            if (largest > 4f) inst.transform.localScale *= 0.01f;          // centimetres
            else if (largest < 0.02f) inst.transform.localScale *= 100f;

            // 1) Turn it: barrel (longest axis) to +Z, slide side up, hammer at the back.
            b = BoundsOf(root);
            Renderer frame = PartRenderer(root, "pistol_a");
            Renderer slide = PartRenderer(root, "slide_a");
            Renderer hammer = PartRenderer(root, "hammer_a");
            Vector3 along = LargestAxis(b.size);
            Vector3 upAxis = SecondAxis(b.size, along);
            Vector3 frameCentre = frame != null ? frame.bounds.center : b.center;
            float upSign = slide != null ? Mathf.Sign(Vector3.Dot(slide.bounds.center - frameCentre, upAxis)) : 1f;
            Vector3 backPoint = hammer != null ? hammer.bounds.center : GripCentroid(frame, upAxis * upSign, b.center);
            float backSign = Mathf.Sign(Vector3.Dot(backPoint - b.center, along));
            if (backSign == 0f) backSign = -1f;
            if (upSign == 0f) upSign = 1f;
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(-along * backSign, upAxis * upSign));
            inst.transform.SetPositionAndRotation(turn * inst.transform.position, turn * inst.transform.rotation);

            // 2) Pivot = middle of the grip: frame vertices below the trigger's middle and behind the trigger.
            Renderer trigger = PartRenderer(root, "trigger_a");
            b = BoundsOf(root);
            Vector3 grip = GripPoint(frame, trigger, b);
            inst.transform.position -= grip;

            // 3) Muzzle at the front, at the height of the barrel (a little under the top of the slide).
            b = BoundsOf(root);
            float boreY = slide != null ? slide.bounds.center.y - slide.bounds.extents.y * 0.3f : b.center.y + b.extents.y * 0.5f;
            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(b.center.x, boreY, b.max.z + 0.01f);

            string path = $"{PropPrefabs}/PH_PistolHeld.prefab";
            EditorUtil.EnsureFolder(PropPrefabs);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            report.AppendLine($"[OK]   {path} (Poly Haven Service Pistol, CC0)");
            return prefab;
        }

        private static Renderer PartRenderer(GameObject root, string part)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains(part)) return r;
            return null;
        }

        private static Vector3 LargestAxis(Vector3 size)
        {
            if (size.x >= size.y && size.x >= size.z) return Vector3.right;
            return size.y >= size.z ? Vector3.up : Vector3.forward;
        }

        private static Vector3 SecondAxis(Vector3 size, Vector3 largest)
        {
            Vector3 best = Vector3.zero;
            float bestSize = -1f;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            foreach (Vector3 a in axes)
            {
                if (a == largest) continue;
                float s = Vector3.Dot(size, a);
                if (s > bestSize) { bestSize = s; best = a; }
            }
            return best;
        }

        /// <summary>Centroid of the frame's lower vertices (the grip), in world space.</summary>
        private static Vector3 GripCentroid(Renderer frame, Vector3 up, Vector3 fallback)
        {
            MeshFilter mf = frame != null ? frame.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return fallback;
            float cut = Vector3.Dot(frame.bounds.center, up);
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                if (Vector3.Dot(w, up) < cut) { sum += w; n++; }
            }
            return n > 0 ? sum / n : fallback;
        }

        /// <summary>After turning (barrel +Z, top +Y): middle of the grip, behind and below the trigger.</summary>
        private static Vector3 GripPoint(Renderer frame, Renderer trigger, Bounds all)
        {
            MeshFilter mf = frame != null ? frame.GetComponent<MeshFilter>() : null;
            Vector3 fallback = new Vector3(all.center.x, all.min.y + all.size.y * 0.4f, all.min.z + all.size.z * 0.2f);
            if (mf == null || mf.sharedMesh == null) return fallback;
            float maxY = trigger != null ? trigger.bounds.center.y : all.center.y;
            float maxZ = trigger != null ? trigger.bounds.min.z : all.center.z;
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                if (w.y < maxY && w.z < maxZ) { sum += w; n++; }
            }
            return n > 10 ? sum / n : fallback;
        }

        /// <summary>Coffee cart: long side along X, so yaw 90 puts it flat against a wall that runs along Z.</summary>
        private static void LongSideAlongX(GameObject root, GameObject inst)
        {
            Bounds b = BoundsOf(root);
            if (b.size.z > b.size.x) inst.transform.RotateAround(Vector3.zero, Vector3.up, 90f);
        }

        // ================================================================== Scene tuning (lights, dark zones, movement)

        /// <summary>Mood lighting, dark zones, smooth movement and PerformanceGuard for the open scene. Safe to repeat.</summary>
        public static void TuneOpenScene()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool serverRoom = scene == "ServerRoom";
            bool lab = scene == "AILab";

            if (!lab) MoodLighting(serverRoom); // the lab is built dark already
            DarkZones(serverRoom, lab);
            UpdateGlobalProfiles();

            foreach (PlayerMovement move in Object.FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(move);
                so.FindProperty("walkSpeed").floatValue = 3.2f;
                so.FindProperty("runSpeed").floatValue = 6f;
                so.FindProperty("acceleration").floatValue = 20f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (CinemachineThirdPersonFollow follow in Object.FindObjectsByType<CinemachineThirdPersonFollow>(FindObjectsInactive.Include))
            {
                follow.Damping = new Vector3(0.05f, 0.15f, 0.15f);
                EditorUtility.SetDirty(follow);
            }
            GameObject systems = GameObject.Find("GameSystems");
            if (systems != null && systems.GetComponent<PerformanceGuard>() == null) systems.AddComponent<PerformanceGuard>();
        }

        // Light name (start) -> intensity. Colour null = keep. Reception and the plaza stay bright on purpose.
        private static readonly (string name, float intensity, Color? colour)[] HeadquartersMood =
        {
            ("Corridor_Light",       0.7f,  new Color(0.82f, 0.88f, 1f)),
            ("Checkpoint_Light",     1.2f,  null),
            ("CEO_Light",            0.55f, new Color(0.95f, 0.88f, 0.8f)),
            ("DeskLamp_Light",       1.4f,  null),
            ("CrimeScene_RedAccent", 0.9f,  null),
            ("IT_Light",             0.9f,  null),
            ("ServerGlow",           1.2f,  null),
            ("NetworkWallGlow",      0.9f,  null),
            ("Research_Light",       0.6f,  null),
            ("Archive_Light",        0.55f, null),
            ("Archive_RedGlow",      0.6f,  null),
            ("MeetingRoom",          0.55f, null),
        };

        private static readonly (string name, float intensity, Color? colour)[] ServerRoomMood =
        {
            ("Hall_Light", 1.4f, new Color(0.8f, 0.88f, 1f)),
            ("RackGlow",   1.6f, null),
        };

        private static void MoodLighting(bool serverRoom)
        {
            var table = serverRoom ? ServerRoomMood : HeadquartersMood;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                foreach (var entry in table)
                    if (light.name.StartsWith(entry.name))
                    {
                        light.intensity = entry.intensity;
                        if (entry.colour.HasValue) light.color = entry.colour.Value;
                        EditorUtility.SetDirty(light);
                        break;
                    }
        }

        /// <summary>
        /// Local post-processing boxes: walking in, the picture gets darker, colder and more vignetted
        /// (blends over 1.5 m at the edges). This is the "dark theme" for the mystery rooms.
        /// </summary>
        private static void DarkZones(bool serverRoom, bool lab)
        {
            GameObject old = GameObject.Find("DarkZones");
            if (old != null) Object.DestroyImmediate(old);
            Transform parent = new GameObject("DarkZones").transform;
            VolumeProfile profile = DarkProfile();

            if (lab)
            {
                Zone(parent, profile, "Zone_Laboratory", new Vector3(0f, 2.1f, 9f), new Vector3(18f, 4.4f, 18f));
                Zone(parent, profile, "Zone_Corridor", new Vector3(0f, 1.5f, -2.5f), new Vector3(3f, 3.2f, 5f));
                return;
            }
            if (serverRoom)
            {
                Zone(parent, profile, "Zone_ServerHall", new Vector3(0f, 1.8f, 15f), new Vector3(18f, 3.8f, 18f));
                return;
            }
            Zone(parent, profile, "Zone_Corridor", new Vector3(0f, 1.5f, 28f), new Vector3(3f, 3.2f, 20f));
            Zone(parent, profile, "Zone_CEOOffice", new Vector3(0f, 1.5f, 42f), new Vector3(10f, 3.2f, 8f));
            if (GameObject.Find(HeadquartersChapter2Builder.WingName) != null)
                Zone(parent, profile, "Zone_ResearchOffice", new Vector3(-5.25f, 1.5f, 34f), new Vector3(7.5f, 3.2f, 8f));
            if (GameObject.Find(HeadquartersChapter4Builder.WingName) != null)
                Zone(parent, profile, "Zone_Archive", new Vector3(9.25f, 1.5f, 32f), new Vector3(4.5f, 3.2f, 8f));
        }

        private static void Zone(Transform parent, VolumeProfile profile, string name, Vector3 centre, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            Volume v = go.AddComponent<Volume>();
            v.isGlobal = false;
            v.blendDistance = 1.5f;
            v.priority = 1f;
            v.sharedProfile = profile;
        }

        private static VolumeProfile DarkProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DarkProfilePath);
            if (profile != null) return profile;

            EditorUtil.EnsureFolder("Assets/Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, DarkProfilePath);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(-0.15f);  // global is +0.25: about a third of a stop darker
            color.contrast.Override(16f);
            color.saturation.Override(-18f);

            WhiteBalance balance = profile.Add<WhiteBalance>(true);
            balance.temperature.Override(-14f);    // colder, navy/teal shadows

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>Global post-processing: a bit more vignette and contrast everywhere (existing profiles too).</summary>
        private static void UpdateGlobalProfiles()
        {
            foreach (string path in new[] { "Assets/Settings/PP_Headquarters.asset", "Assets/Settings/PP_ServerRoom.asset" })
            {
                VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
                if (profile == null) continue;
                Vignette vignette;
                if (profile.TryGet(out vignette) && vignette.intensity.value < 0.28f) vignette.intensity.Override(0.28f);
                ColorAdjustments color;
                if (profile.TryGet(out color) && color.contrast.value < 10f) color.contrast.Override(10f);
                EditorUtility.SetDirty(profile);
            }
        }
    }
}
