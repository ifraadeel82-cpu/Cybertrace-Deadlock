using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cybertrace.Gameplay;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Step 8 office realism: cups in their saucers, a furnished CEO office and reception, a phone on the front desk,
    /// screens that show work, a mouse under each typist's hand, and the seated interviews (Victoria, Marcus).
    /// Everything is placed relative to the real furniture it stands on, and skipped rather than left floating.
    /// </summary>
    public static partial class PolishTool
    {
        private const string ScreensFolder = "Assets/Art/Screens";
        private const string InterrogationProfilePath = "Assets/Settings/PP_Interrogation.asset";

        // ================================================================== Props

        /// <summary>Makes (or re-makes) the Step 8 props. Called by Apply Polish (All Scenes).</summary>
        internal static void ImportOfficeProps(HQDressingProfile p, StringBuilder report)
        {
            MakeProp("desk_lamp_arm_01", "PH_DeskLamp", null, Fit.Floor, 0.7f, false, report);
            MakeProp("standing_picture_frame_01", "PH_PhotoFrame", null, Fit.Floor, 0.3f, false, report);
            MakeProp("hanging_picture_frame_02", "PH_WallArt", null, Fit.Wall, 1f, false, report);
            MakeProp("book_encyclopedia_set_01", "PH_Books", null, Fit.Floor, 0.5f, false, report);
            MakeProp("potted_plant_01", "PH_FloorPlant", null, Fit.Floor, 1.2f, true, report);
            MakeProp("potted_plant_04", "PH_DeskPlant", null, Fit.Floor, 0.3f, false, report);
            MakeDeskPhone(report);
            MakeMouse(report);
            if (p.plant == null) p.plant = OfficeProp("PH_FloorPlant");     // empty profile slot: Poly Haven plant
        }

        /// <summary>A prop made by ImportOfficeProps (made now if it doesn't exist yet). Null if its files are missing.</summary>
        internal static GameObject OfficeProp(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/{name}.prefab");
            if (prefab != null) return prefab;
            var report = new StringBuilder();
            switch (name)
            {
                case "PH_DeskLamp":   return MakeProp("desk_lamp_arm_01", name, null, Fit.Floor, 0.7f, false, report);
                case "PH_PhotoFrame": return MakeProp("standing_picture_frame_01", name, null, Fit.Floor, 0.3f, false, report);
                case "PH_WallArt":    return MakeProp("hanging_picture_frame_02", name, null, Fit.Wall, 1f, false, report);
                case "PH_Books":      return MakeProp("book_encyclopedia_set_01", name, null, Fit.Floor, 0.5f, false, report);
                case "PH_FloorPlant": return MakeProp("potted_plant_01", name, null, Fit.Floor, 1.2f, true, report);
                case "PH_DeskPlant":  return MakeProp("potted_plant_04", name, null, Fit.Floor, 0.3f, false, report);
                case "Desk_Phone":    return MakeDeskPhone(report);
                case "Desk_Mouse":    return MakeMouse(report);
            }
            return null;
        }

        /// <summary>The tea set has the cup beside the saucer: move the cup into the middle of the saucer.</summary>
        private static void StackCupOnSaucer(GameObject inst)
        {
            var cups = new List<Renderer>();
            Renderer saucer = null;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                if (n.Contains("saucer")) saucer = r;
                else if (n.Contains("cup")) cups.Add(r);
            }
            if (saucer == null || cups.Count == 0) return;
            Bounds cup = cups[0].bounds;
            foreach (Renderer r in cups) cup.Encapsulate(r.bounds);
            Bounds s = saucer.bounds;
            Vector3 delta = new Vector3(s.center.x - cup.center.x, s.min.y + s.size.y * 0.45f - cup.min.y, s.center.z - cup.center.z);
            foreach (Renderer r in cups)
                if (!saucer.transform.IsChildOf(r.transform)) r.transform.position += delta;
        }

        /// <summary>
        /// Picture frames: the picture's surface normals tell which way it faces. Turn the frame so the picture faces +Z
        /// (wall art: hung on a wall facing +Z; photo frame: stands up, picture toward +Z).
        /// </summary>
        private static void ArtworkToFront(GameObject root, GameObject inst, bool allowTilt)
        {
            Vector3 front = Vector3.zero;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                string n = (r.name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : "")).ToLowerInvariant();
                if (!n.Contains("artwork") && !n.Contains("canvas") && !n.Contains("picture") && !n.Contains("photo")) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                foreach (Vector3 nrm in mf.sharedMesh.normals) front += mf.transform.TransformDirection(nrm);
            }
            if (front.sqrMagnitude < 1e-6f) { if (allowTilt) FaceForward(root, inst); return; }
            if (!allowTilt) front.y = 0f;
            if (front.sqrMagnitude < 1e-6f) return;
            Quaternion turn = Quaternion.FromToRotation(front.normalized, Vector3.forward);
            inst.transform.SetPositionAndRotation(turn * inst.transform.position, turn * inst.transform.rotation);
        }

        /// <summary>Plant leaves: alpha-cut material (the colour PNG carries the leaf shape in its alpha).</summary>
        private static void CutoutLeaves(Material m, string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (ti == null || ti.textureType == TextureImporterType.NormalMap || ti.alphaIsTransparency) continue;
                if (!AssetDatabase.GUIDToAssetPath(guid).EndsWith(".png")) continue;
                ti.alphaIsTransparency = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.SaveAndReimport();
            }
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // leaves are seen from both sides
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(m);
        }

        // ---------------------------------------------------------------- Code-modelled small props

        /// <summary>Desk phone (base, handset, keypad, small screen). The person using it is on the +Z side.</summary>
        private static GameObject MakeDeskPhone(StringBuilder report)
        {
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube);
            Material body = EditorUtil.Lit("DeskPhone_Body", new Color(0.07f, 0.075f, 0.085f), 0.45f, 0.1f);
            Material keys = EditorUtil.Lit("DeskPhone_Keys", new Color(0.55f, 0.57f, 0.6f), 0.4f, 0.2f);
            Material screen = EditorUtil.Lit("DeskPhone_Screen", new Color(0.05f, 0.25f, 0.28f), 0.8f, 0f);
            if (screen.HasProperty("_EmissionColor")) { screen.EnableKeyword("_EMISSION"); screen.SetColor("_EmissionColor", new Color(0.05f, 0.35f, 0.38f)); }

            GameObject root = new GameObject("Desk_Phone");
            // Base: sloped wedge made of two boxes
            Child(root, "Base", cube, body, new Vector3(0f, 0.022f, 0f), new Vector3(0.2f, 0.044f, 0.2f), Vector3.zero);
            Child(root, "Top", cube, body, new Vector3(0f, 0.05f, -0.03f), new Vector3(0.2f, 0.02f, 0.14f), new Vector3(-12f, 0f, 0f));
            // Handset across the left side (from the user's view: user at +Z, so left is +X)
            Child(root, "Handset", cube, body, new Vector3(0.065f, 0.07f, -0.005f), new Vector3(0.055f, 0.03f, 0.2f), new Vector3(-8f, 0f, 0f));
            Child(root, "Earpiece", cube, body, new Vector3(0.065f, 0.082f, -0.09f), new Vector3(0.06f, 0.03f, 0.05f), new Vector3(-8f, 0f, 0f));
            Child(root, "Mouthpiece", cube, body, new Vector3(0.065f, 0.068f, 0.085f), new Vector3(0.06f, 0.03f, 0.05f), new Vector3(-8f, 0f, 0f));
            // Keypad 3 x 4 and a small screen
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                    Child(root, "Key", cube, keys, new Vector3(-0.065f + c * 0.022f, 0.062f + r * 0.0045f, 0.045f - r * 0.021f),
                          new Vector3(0.016f, 0.006f, 0.014f), new Vector3(-12f, 0f, 0f));
            Child(root, "Screen", cube, screen, new Vector3(-0.043f, 0.08f, -0.06f), new Vector3(0.07f, 0.004f, 0.035f), new Vector3(-12f, 0f, 0f));
            return SaveSmallProp(root, report);
        }

        /// <summary>Computer mouse (separate from the keyboard so it can sit under a typist's hand).</summary>
        private static GameObject MakeMouse(StringBuilder report)
        {
            Mesh sphere = PrimitiveMesh(PrimitiveType.Sphere);
            Material body = EditorUtil.Lit("DeskMouse_Body", new Color(0.05f, 0.05f, 0.06f), 0.55f, 0.1f);
            GameObject root = new GameObject("Desk_Mouse");
            Child(root, "Body", sphere, body, new Vector3(0f, 0.014f, 0f), new Vector3(0.062f, 0.03f, 0.105f), Vector3.zero);
            return SaveSmallProp(root, report);
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            return mesh;
        }

        private static void Child(GameObject parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 size, Vector3 euler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject SaveSmallProp(GameObject root, StringBuilder report)
        {
            EditorUtil.EnsureFolder(PropPrefabs);
            string path = $"{PropPrefabs}/{root.name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            report.AppendLine($"[OK]   {path}");
            return prefab;
        }

        // ================================================================== Careful placement helpers

        /// <summary>
        /// Puts a prop on a surface (desk, table, cabinet) at the wanted spot, keeps it fully on the surface and away from
        /// things already there. If no free spot is found nearby it is left out instead of overlapping or floating.
        /// </summary>
        private static GameObject PlaceOnSurface(Transform root, GameObject prefab, GameObject surface, Vector3 wanted, float yaw,
                                                 List<Bounds> occupied)
        {
            if (prefab == null || surface == null) return null;
            Bounds s = BoundsOf(surface);
            float top = TopOfSurface(surface, wanted);
            GameObject go = HeadquartersBuilder.Place(root, prefab, new Vector3(wanted.x, top, wanted.z), yaw);
            Vector3[] tries = { Vector3.zero, new Vector3(0.12f, 0, 0), new Vector3(-0.12f, 0, 0), new Vector3(0, 0, 0.12f),
                                new Vector3(0, 0, -0.12f), new Vector3(0.24f, 0, 0), new Vector3(-0.24f, 0, 0) };
            Vector3 basePos = go.transform.position;
            foreach (Vector3 t in tries)
            {
                go.transform.position = basePos + t;
                KeepInside(go, s, 0.03f);
                Bounds b = BoundsOf(go);
                bool clash = false;
                foreach (Bounds o in occupied)
                    if (b.min.x < o.max.x && b.max.x > o.min.x && b.min.z < o.max.z && b.max.z > o.min.z) { clash = true; break; }
                if (clash) continue;
                occupied.Add(b);
                return go;
            }
            Object.DestroyImmediate(go);
            return null;
        }

        /// <summary>Moves an object sideways so its footprint lies inside the surface's footprint (minus a margin).</summary>
        private static void KeepInside(GameObject go, Bounds surface, float margin)
        {
            Bounds b = BoundsOf(go);
            float dx = 0f, dz = 0f;
            if (b.min.x < surface.min.x + margin) dx = surface.min.x + margin - b.min.x;
            else if (b.max.x > surface.max.x - margin) dx = surface.max.x - margin - b.max.x;
            if (b.min.z < surface.min.z + margin) dz = surface.min.z + margin - b.min.z;
            else if (b.max.z > surface.max.z - margin) dz = surface.max.z - margin - b.max.z;
            go.transform.position += new Vector3(dx, 0f, dz);
        }

        /// <summary>Top of a surface object under a point (its highest up-facing mesh part there), else its bounds top.</summary>
        private static float TopOfSurface(GameObject surface, Vector3 at)
        {
            Physics.SyncTransforms();
            float best = -1f;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(at.x, 3f, at.z), Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.transform.IsChildOf(surface.transform) && h.point.y > best) best = h.point.y;
            return best > 0f ? best : BoundsOf(surface).max.y;
        }

        /// <summary>Heights of the shelf boards of a bookshelf (big up-facing mesh areas), lowest first.</summary>
        private static List<float> ShelfLevels(GameObject shelf)
        {
            var area = new Dictionary<int, float>();
            foreach (KeyValuePair<Mesh, Transform> part in Meshes(shelf))
            {
                Vector3[] v = part.Key.vertices;
                int[] tris = part.Key.triangles;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    Vector3 a = part.Value.TransformPoint(v[tris[i]]), b = part.Value.TransformPoint(v[tris[i + 1]]), c = part.Value.TransformPoint(v[tris[i + 2]]);
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    float doubleArea = n.magnitude;
                    if (doubleArea < 1e-7f || n.y / doubleArea < 0.95f) continue; // not facing up
                    int key = Mathf.RoundToInt((a.y + b.y + c.y) / 3f / 0.02f);
                    area[key] = (area.TryGetValue(key, out float x) ? x : 0f) + doubleArea * 0.5f;
                }
            }
            float biggest = 0f;
            foreach (float a in area.Values) biggest = Mathf.Max(biggest, a);
            var levels = new List<float>();
            foreach (KeyValuePair<int, float> kv in area)
                if (kv.Value > biggest * 0.3f) levels.Add(kv.Key * 0.02f);
            levels.Sort();
            return levels;
        }

        // ================================================================== Rooms

        /// <summary>CEO office: desk lamp, photo frame, notepad, books on the shelves, plants, wall art, a desk plant.</summary>
        internal static void DressCeoOffice(Transform root, HQDressingProfile p)
        {
            Physics.SyncTransforms();
            GameObject desk = FindPlaced(root, new Vector3(0f, 0.5f, 43.2f), 1.2f, "Desk");
            if (desk != null)
            {
                Bounds d = BoundsOf(desk);
                var occupied = new List<Bounds>();
                foreach (Renderer r in Object.FindObjectsByType<Renderer>())
                {
                    if (r.transform.IsChildOf(desk.transform)) continue;
                    Bounds b = r.bounds;
                    if (b.center.y > d.max.y - 0.05f && b.center.y < d.max.y + 0.8f && d.Contains(new Vector3(b.center.x, d.center.y, b.center.z)))
                        occupied.Add(b); // monitor, keyboard, the E02 note, the USB...
                }
                Vector3 chair = new Vector3(0.4f, 1f, 44.4f); // Adrian's chair
                // Lamp in the far left corner (Adrian's left, away from the door), photo facing his chair, notepad near his hand.
                if (p.deskLamp == null) // (a lamp from the profile is already placed by HeadquartersBuilder)
                    PlaceOnSurface(root, OfficeProp("PH_DeskLamp"), desk, new Vector3(d.max.x - 0.15f, 0f, d.min.z + 0.15f), 200f, occupied);
                Vector3 photoAt = new Vector3(d.max.x - 0.22f, 0f, d.center.z + 0.08f);
                Vector3 toChair = chair - photoAt; toChair.y = 0f;
                PlaceOnSurface(root, OfficeProp("PH_PhotoFrame"), desk, photoAt, Quaternion.LookRotation(toChair).eulerAngles.y, occupied);
                if (p.paperStack == null)
                    PlaceOnSurface(root, p.notepads, desk, new Vector3(d.min.x + 0.22f, 0f, d.max.z - 0.18f), 8f, occupied);
            }

            // Books on two shelf boards of each bookshelf (west wall, fronts facing the room)
            foreach (GameObject shelf in FindAllPlaced(root, new Vector3(-4.65f, 1f, 42f), 2.2f, "Bookshelf", "Shelf"))
            {
                List<float> levels = ShelfLevels(shelf);
                Bounds sb = BoundsOf(shelf);
                int used = 0;
                for (int i = 0; i < levels.Count && used < 2; i++)
                {
                    float y = levels[i];
                    float next = i + 1 < levels.Count ? levels[i + 1] : sb.max.y + 1f;
                    if (y < 0.3f || y > 1.75f || next - y < 0.32f) continue; // too low/high, or no room for books
                    GameObject books = HeadquartersBuilder.Place(root, OfficeProp("PH_Books"), new Vector3(sb.center.x, y + 0.002f, sb.center.z + (used == 0 ? -0.15f : 0.2f)), 90f);
                    if (books != null) KeepInside(books, sb, 0.04f);
                    used++;
                }
            }

            // Desk plant on the cabinet, wall art above the sofa, plants by the door
            GameObject cabinet = FindPlaced(root, new Vector3(-4.6f, 0.6f, 45.2f), 0.9f, "Cabinet", "Drawer");
            if (cabinet != null)
            {
                Bounds cb = BoundsOf(cabinet);
                HeadquartersBuilder.Place(root, OfficeProp("PH_DeskPlant"), new Vector3(cb.center.x, cb.max.y, cb.center.z), 0f);
            }
            HeadquartersBuilder.Place(root, OfficeProp("PH_WallArt"), new Vector3(4.98f, 1.75f, 40.6f), -90f);
        }

        /// <summary>Reception: a waiting sofa against the east wall with a low table, plants, wall art, and a phone on the desk.</summary>
        internal static void DressReception(Transform root, HQDressingProfile p)
        {
            Physics.SyncTransforms();
            GameObject sofaPrefab = p.sofa != null ? p.sofa : CeoFallback("Sofa", new StringBuilder());
            GameObject tablePrefab = p.coffeeTable != null ? p.coffeeTable : CeoFallback("CoffeeTable", new StringBuilder());
            GameObject sofa = HeadquartersBuilder.Place(root, sofaPrefab, new Vector3(6.2f, 0f, 5.4f), -90f);
            if (sofa != null)
            {
                TurnBackTo(sofa, Vector3.right);                // backrest against the wall, seat facing the lobby
                Bounds b = BoundsOf(sofa);
                sofa.transform.position += new Vector3(6.88f - b.max.x, 0f, 0f); // pushed back to the wall
            }
            GameObject table = HeadquartersBuilder.Place(root, tablePrefab, new Vector3(5.0f, 0f, 5.4f), p.coffeeTable != null ? 90f : 0f);
            if (table != null && sofa != null)
            {
                Bounds sb = BoundsOf(sofa), tb = BoundsOf(table);
                table.transform.position += new Vector3(sb.min.x - 0.45f - tb.max.x, 0f, 0f); // 45 cm of leg room
            }
            // (Plants: the four reception corners already have one each.)
            HeadquartersBuilder.Place(root, OfficeProp("PH_WallArt"), new Vector3(-6.98f, 1.7f, 4.6f), 90f);

            // Phone on the front desk, on the receptionist's left of the monitor
            GameObject desk = FindPlaced(root, new Vector3(-4f, 0.6f, 8f), 1.5f, "Reception", "Desk", "Counter");
            if (desk == null) desk = GameObject.Find("ReceptionCounter (built-in)");
            if (desk != null)
            {
                var occupied = new List<Bounds>();
                foreach (Renderer r in Object.FindObjectsByType<Renderer>())
                    if (!r.transform.IsChildOf(desk.transform) && BoundsOf(desk).Contains(new Vector3(r.bounds.center.x, BoundsOf(desk).center.y, r.bounds.center.z))
                        && r.bounds.min.y > 0.9f) occupied.Add(r.bounds);
                PlaceOnSurface(root, OfficeProp("Desk_Phone"), desk, new Vector3(-4.75f, 0f, 8.1f), 15f, occupied);
            }
        }

        /// <summary>The first placed object near a point whose name contains one of the words (Dressing children only).</summary>
        private static GameObject FindPlaced(Transform root, Vector3 near, float radius, params string[] words)
        {
            List<GameObject> all = FindAllPlaced(root, near, radius, words);
            return all.Count > 0 ? all[0] : null;
        }

        private static List<GameObject> FindAllPlaced(Transform root, Vector3 near, float radius, params string[] words)
        {
            var found = new List<GameObject>();
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject go = root.GetChild(i).gameObject;
                bool named = false;
                foreach (string w in words) if (go.name.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) named = true;
                if (!named) continue;
                Vector3 c = BoundsOf(go).center;
                if (new Vector2(c.x - near.x, c.z - near.z).magnitude <= radius) found.Add(go);
            }
            return found;
        }

        // ================================================================== Screens

        /// <summary>
        /// Monitors show work: code, dashboards, logs, mail, spreadsheets (IT/research), CCTV at the checkpoint, the visitor
        /// log at reception, a lock screen in the CEO office. Built-in screens get the picture; monitor models get a screen.
        /// </summary>
        internal static void AddScreenContent(Transform root, HQDressingProfile p)
        {
            int n = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                string name = r.gameObject.name;
                if (name == "MonitorScreen" || name == "NetworkWall_Screen" || name == "CCTV_Screen")
                {
                    r.sharedMaterial = ScreenMaterial(name == "NetworkWall_Screen" ? "Screen_Dashboard" : ScreenFor(r.bounds.center, n++));
                }
            }
            if (p.monitor == null) return;
            foreach (Transform child in root)
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) != p.monitor) continue;
                AddScreenQuad(child.gameObject, ScreenMaterial(ScreenFor(child.position, n++)));
            }
        }

        private static string ScreenFor(Vector3 at, int index)
        {
            if (at.z < 12f) return "Screen_VisitorLog";                         // reception
            if (at.z < 18f) return "Screen_CCTV";                               // security checkpoint
            if (at.z > 38f && at.x > -5f && at.x < 5f) return "Screen_Locked";  // CEO office (Adrian's PC is locked)
            if (at.x > 7f) return "Screen_Spreadsheet";                         // executive archive
            if (at.z > 30f) return index % 2 == 0 ? "Screen_Spreadsheet" : "Screen_Inbox"; // research office
            string[] it = { "Screen_Code", "Screen_SecurityLog", "Screen_Dashboard", "Screen_Inbox" };
            return it[index % it.Length];
        }

        private static Material ScreenMaterial(string image)
        {
            string path = $"{ScreensFolder}/M_{image}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScreensFolder}/{image}.png");
            if (m == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                m = new Material(unlit != null ? unlit : Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.85f)); // not blinding in dark rooms
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A screen picture on the front of a monitor model (front = the side the nearest keyboard/chair is on).</summary>
        private static void AddScreenQuad(GameObject monitor, Material material)
        {
            Bounds b = BoundsOf(monitor);
            bool thinX = b.size.x < b.size.z;
            Vector3 axis = thinX ? Vector3.right : Vector3.forward;
            float lateral = thinX ? b.size.z : b.size.x;
            // Front: toward the person (the keyboard in front of the monitor), else the side the prefab faces.
            float sign = Mathf.Sign(Vector3.Dot(-monitor.transform.forward, axis));
            float best = 1.2f;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (!n.Contains("keyboard") && !n.Contains("chair")) continue;
                Vector3 d = r.bounds.center - b.center; d.y = 0f;
                if (d.magnitude < best) { best = d.magnitude; sign = Mathf.Sign(Vector3.Dot(d, axis)); }
            }
            Vector3 front = axis * sign;
            float width = lateral * 0.92f;
            float height = Mathf.Min(width * 0.58f, b.size.y * 0.62f);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "ScreenContent";
            quad.transform.SetParent(monitor.transform, true);
            Vector3 faceCentre = b.center + front * (Vector3.Dot(b.extents, new Vector3(Mathf.Abs(front.x), 0f, Mathf.Abs(front.z))) + 0.004f);
            quad.transform.position = new Vector3(faceCentre.x, b.max.y - lateral * 0.035f - height * 0.5f, faceCentre.z);
            quad.transform.rotation = Quaternion.LookRotation(-front); // a quad is seen from its -Z side
            Vector3 parentScale = monitor.transform.lossyScale;
            quad.transform.localScale = new Vector3(width / parentScale.x, height / parentScale.y, 1f / Mathf.Max(0.0001f, parentScale.z));
            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================== Typists: mouse under the hand

        /// <summary>A mouse beside every code-made keyboard (the keyboard no longer has one built in). Not static: it can move.</summary>
        internal static List<Transform> PlaceMice(Transform root, HQDressingProfile p)
        {
            var mice = new List<Transform>();
            GameObject mouse = OfficeProp("Desk_Mouse");
            if (mouse == null || p.keyboard == null || p.keyboard.name != "Desk_Keyboard") return mice;
            foreach (Transform child in root.Children())
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) != p.keyboard) continue;
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(mouse, root);
                // The keyboard's user is on its +Z side, so the user's right hand side is its -X side.
                m.transform.SetPositionAndRotation(child.TransformPoint(new Vector3(-0.29f, 0f, 0f)), child.rotation);
                mice.Add(m.transform);
            }
            return mice;
        }

        /// <summary>Gives a seated typist the nearest keyboard and mouse, so SeatSnap keeps the mouse under the hand.</summary>
        private static void HookUpDeskHands(GameObject worker, Transform root, List<Transform> mice)
        {
            SeatSnap snap = worker.GetComponent<SeatSnap>();
            if (snap == null) return;
            Vector3 at = worker.transform.position;
            Transform mouse = null;
            float best = 1.3f;
            foreach (Transform m in mice)
            {
                if (m == null) continue;
                float d = Vector3.Distance(new Vector3(m.position.x, 0f, m.position.z), new Vector3(at.x, 0f, at.z));
                if (d < best) { best = d; mouse = m; }
            }
            if (mouse == null)
            {
                GameObject prefab = OfficeProp("Desk_Mouse");
                if (prefab == null) return;
                mouse = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, root)).transform;
                mouse.SetPositionAndRotation(at + worker.transform.rotation * new Vector3(0.3f, 0.75f, 0.55f), worker.transform.rotation);
            }
            mice.Remove(mouse);
            snap.mouse = mouse;
            EditorUtility.SetDirty(snap);
        }

        // ================================================================== Seated interviews (Chapter 4)

        /// <summary>
        /// Victoria / Marcus sit at their meeting table; when Alex questions them he sits down opposite (SeatedMeeting).
        /// interrogation: the room dims and a lamp lights the table (Marcus).
        /// </summary>
        private static void SeatForMeeting(Transform root, HQDressingProfile p, string spotName, GameObject seatedPrefab, GameObject standingPrefab,
                                           Vector3 npcChair, float npcYaw, Vector3 alexChair, float alexYaw, bool interrogation)
        {
            GameObject spot = GameObject.Find(spotName);
            if (spot == null) return;
            SeatedMeeting meeting = spot.GetComponent<SeatedMeeting>();
            if (seatedPrefab == null)
            {
                // No sitting animation (Mixamo "Sitting Idle.fbx"): they stand beside their chair instead.
                Debug.LogWarning($"CYBERTRACE: no seated model for {spotName} (needs Sitting Idle.fbx in Assets/Animations/Mixamo, then Apply Polish).");
                if (meeting != null) Object.DestroyImmediate(meeting);
                StandNpc(spotName, standingPrefab, npcChair + Quaternion.Euler(0f, npcYaw, 0f) * new Vector3(0.7f, 0f, 0f), npcYaw);
                return;
            }
            Vector3 seat = OnChair(root, p, npcChair, npcYaw);
            SeatNpc(spotName, seatedPrefab, seat, npcYaw);
            SeatSnap snap = spot.GetComponent<SeatSnap>();
            if (snap == null) snap = spot.AddComponent<SeatSnap>();
            snap.hipsTarget = seat + Vector3.up * 0.09f;

            Vector3 alexSeat = OnChair(root, p, alexChair, alexYaw);
            GameObject marker = new GameObject("AlexSeat_" + spotName);
            marker.transform.SetParent(root, false);
            marker.transform.SetPositionAndRotation(alexSeat, Quaternion.Euler(0f, alexYaw, 0f));

            if (meeting == null) meeting = spot.AddComponent<SeatedMeeting>();
            meeting.alexSeat = marker.transform;
            meeting.interrogation = interrogation;
            if (interrogation)
            {
                Vector3 mid = (npcChair + alexChair) * 0.5f;
                GameObject lampGO = new GameObject("InterrogationLamp");
                lampGO.transform.SetParent(root, false);
                lampGO.transform.SetPositionAndRotation(new Vector3(mid.x, 2.55f, mid.z), Quaternion.Euler(90f, 0f, 0f));
                Light lamp = lampGO.AddComponent<Light>();
                lamp.type = LightType.Spot;
                lamp.lightmapBakeType = LightmapBakeType.Realtime;
                lamp.color = new Color(1f, 0.85f, 0.65f);
                lamp.range = 4.5f;
                lamp.spotAngle = 70f;
                lamp.innerSpotAngle = 35f;
                lamp.shadows = LightShadows.Soft;
                lamp.intensity = 0f;
                lamp.enabled = false;

                GameObject moodGO = new GameObject("InterrogationMood");
                moodGO.transform.SetParent(root, false);
                Volume mood = moodGO.AddComponent<Volume>();
                mood.isGlobal = true;
                mood.priority = 60f;
                mood.weight = 0f;
                mood.sharedProfile = InterrogationProfile();
                meeting.lamp = lamp;
                meeting.mood = mood;
            }
            EditorUtility.SetDirty(meeting);
            EditorUtility.SetDirty(snap);
        }

        private static VolumeProfile InterrogationProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(InterrogationProfilePath);
            if (profile != null) return profile;
            EditorUtil.EnsureFolder("Assets/Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, InterrogationProfilePath);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(-1.1f);  // the room goes dim...
            color.contrast.Override(28f);
            color.saturation.Override(-30f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.5f);   // ...dark edges, the lit table in the middle
            vignette.smoothness.Override(0.5f);
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }

    internal static class TransformListExtensions
    {
        /// <summary>A snapshot of the direct children (safe to add children while looping).</summary>
        internal static List<Transform> Children(this Transform t)
        {
            var list = new List<Transform>();
            for (int i = 0; i < t.childCount; i++) list.Add(t.GetChild(i));
            return list;
        }
    }
}
