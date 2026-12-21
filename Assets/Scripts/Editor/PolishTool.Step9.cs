using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Cybertrace.Gameplay;
using Cybertrace.Story;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Step 9 (user's refinement list): screens that face the right way in every scene (HQ, server room, AI lab),
    /// running logs, a live CCTV video wall, laptops for the seated interviews, IT equipment instead of the coffee
    /// trolley, coffee tables centred on their sofas, the company sign above the checkpoint opening, Alex's farewell.
    /// </summary>
    public static partial class PolishTool
    {
        private const string SeatedWorkController = "AC_NPC_SeatedWork";

        // ================================================================== Seated controllers (updated in place)

        /// <summary>
        /// Seated controller: "Seated" (default loop) and, if given, "SitIdle". Cleared and refilled every run, so a
        /// newly downloaded or corrected clip is always picked up (before, the first clip found stayed forever).
        /// </summary>
        private static AnimatorController SeatedController(string name, AnimationClip seated, AnimationClip sitIdle)
        {
            if (seated == null) return null;
            string path = $"{CharacterSetupTool.ControllerFolder}/{name}.controller";
            EditorUtil.EnsureFolder(CharacterSetupTool.ControllerFolder);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState c in sm.states) sm.RemoveState(c.state);
            AnimatorState main = sm.AddState("Seated");
            main.motion = seated;
            sm.defaultState = main;
            if (sitIdle != null && sitIdle != seated) sm.AddState("SitIdle").motion = sitIdle;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // ================================================================== Screens (all scenes)

        /// <summary>
        /// Every screen in the open scene gets a picture on a separate quad laid exactly on its front face (the old way
        /// put the picture on the screen box itself, whose texture coordinates showed it upside down / mirrored).
        /// HQ: work screens, green research terminals, the live CCTV wall. Server room: running logs.
        /// AI lab: the DEADLOCK Adaptive Defence System wall and AI screens.
        /// </summary>
        internal static void AddScreenContent(Transform root, HQDressingProfile p)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t != null && t.name == "ScreenContent") Object.DestroyImmediate(t.gameObject);

            string scene = SceneManager.GetActiveScene().path;
            bool hq = scene == HeadquartersBuilder.ScenePath, server = scene == ServerRoomBuilder.ScenePath, lab = scene == AILabBuilder.ScenePath;
            Material off = EditorUtil.Lit("Screen_Off", new Color(0.02f, 0.025f, 0.03f), 0.92f);
            int n = 0, lit = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                string name = r.gameObject.name;
                if (!IsScreen(r)) continue;
                if (hq && name == "CCTV_Screen") { r.gameObject.SetActive(false); continue; } // replaced by the video wall
                string image = hq ? HqScreenFor(name, r.bounds.center, n++) : server ? (name == "ConsoleWall_Screen" ? "Log_System" : "Log_Server")
                             : lab ? LabScreenFor(name, n++) : null;
                if (image == null) continue;
                r.sharedMaterial = off;
                BoxOverlay(r, ScreenMaterial(image), image.StartsWith("Log_"));
                lit++;
            }
            if (hq && p != null && p.monitor != null && root != null)
                foreach (Transform child in root.Children())
                {
                    if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) != p.monitor) continue;
                    MonitorOverlay(child.gameObject, ScreenMaterial(HqScreenFor("", child.position, n++)));
                    lit++;
                }
            if (hq && root != null) BuildCctvWall(root);
            Debug.Log($"CYBERTRACE: {lit} screens switched on in {scene}.");
        }

        private static bool IsScreen(Renderer r)
        {
            string name = r.gameObject.name;
            if (name == "ScreenContent" || name.Contains("Cracked") || !(r is MeshRenderer)) return false;
            for (Transform t = r.transform.parent; t != null; t = t.parent)
                if (t.name.StartsWith("Desk_") || t.name.StartsWith("PH_") || t.name.StartsWith("IT_")) return false; // our props
            return name == "MonitorScreen" || name == "Screen" || name == "WallScreen" || name.EndsWith("_Screen");
        }

        private static string HqScreenFor(string name, Vector3 at, int index)
        {
            if (name == "NetworkWall_Screen") return "Screen_Dashboard";
            if (at.x > -1.5f && at.x < 1.5f && at.z > 18f && at.z < 38f) return "Screen_Dashboard"; // corridor wall screens
            if (name == "WallScreen" && at.x > 6.5f && at.z > 20f && at.z < 36f) return index % 2 == 0 ? "Screen_Dashboard" : "Screen_Spreadsheet"; // meeting rooms
            if (at.z > 30f && at.z < 38f && at.x < -1.5f) return index % 2 == 0 ? "Screen_Terminal" : "Screen_Terminal2"; // research lab
            if (at.z < 12f) return "Screen_VisitorLog";                         // reception
            if (at.z < 18f) return "Screen_SecurityLog";                        // guard desk
            if (at.z > 38f && at.x > -5f && at.x < 5f) return "Screen_Locked";  // CEO office (Adrian's PC is locked)
            if (at.x > 7f) return "Screen_Spreadsheet";                         // executive archive
            string[] it = { "Screen_Code", "Log_System", "Screen_Dashboard", "Screen_SecurityLog", "Screen_Inbox" };
            return it[index % it.Length];
        }

        private static string LabScreenFor(string name, int index)
        {
            if (name == "WallScreen") return "Screen_ADS";
            string[] ai = { "Screen_AITraining", "Screen_AIModel", "Log_AI", "Screen_AIModel", "Log_AI", "Screen_AITraining" };
            return ai[index % ai.Length];
        }

        private static Material ScreenMaterial(string image)
        {
            string path = $"{ScreensFolder}/M_{image}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScreensFolder}/{image}.png");
            if (tex != null)
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
                if (ti != null && (ti.wrapMode != TextureWrapMode.Repeat || ti.anisoLevel < 4))
                {
                    ti.wrapMode = TextureWrapMode.Repeat; // logs scroll round
                    ti.anisoLevel = 4;                     // text stays readable at an angle
                    ti.SaveAndReimport();
                }
            }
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

        /// <summary>Picture quad on the front face of a box-shaped screen (works for any rotation).</summary>
        private static void BoxOverlay(Renderer screen, Material material, bool scroll)
        {
            Transform t = screen.transform;
            Vector3 s = t.lossyScale;
            Vector3[] axes = { t.right, t.up, t.forward };
            float[] size = { Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z) };
            int thin = size[0] <= size[1] && size[0] <= size[2] ? 0 : size[1] <= size[2] ? 1 : 2;
            int a = (thin + 1) % 3, b = (thin + 2) % 3;
            int up = Mathf.Abs(Vector3.Dot(axes[a], Vector3.up)) >= Mathf.Abs(Vector3.Dot(axes[b], Vector3.up)) ? a : b;
            int wide = up == a ? b : a;
            Vector3 upDir = Vector3.Dot(axes[up], Vector3.up) >= 0f ? axes[up] : -axes[up];
            Vector3 front = FrontOf(screen, axes[thin]);

            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "ScreenContent";
            q.transform.SetParent(t.parent, true);
            q.transform.position = screen.bounds.center + front * (size[thin] * 0.5f + 0.0015f);
            q.transform.rotation = Quaternion.LookRotation(-front, upDir); // a quad is seen from its -Z side: +X = viewer's right
            Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            q.transform.localScale = new Vector3(size[wide] * 0.985f / ps.x, size[up] * 0.985f / ps.y, 1f / Mathf.Max(0.0001f, ps.z));
            MeshRenderer mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            if (scroll)
            {
                ScreenScroll sc = q.AddComponent<ScreenScroll>();
                sc.visible = Mathf.Clamp(size[up] / size[wide] * 0.5f, 0.05f, 1f); // log strip is 1024 x 2048
            }
        }

        /// <summary>Front of a screen box: the side away from its bezel / frame / housing; else toward the room.</summary>
        private static Vector3 FrontOf(Renderer screen, Vector3 normal)
        {
            Vector3 c = screen.bounds.center;
            // The guard's own computer at the checkpoint faces the guard (west), not the corridor.
            for (Transform t = screen.transform.parent; t != null; t = t.parent)
                if (t.name.Contains("SecurityTerminal")) return Vector3.Dot(normal, Vector3.left) >= 0f ? normal : -normal;
            Renderer best = null;
            float bestD = 0.6f;
            if (screen.transform.parent != null)
                foreach (Renderer r in screen.transform.parent.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == screen) continue;
                    string n = r.gameObject.name;
                    if (!n.Contains("Bezel") && !n.Contains("Frame") && n != "Head") continue;
                    float d = Vector3.Distance(r.bounds.center, c);
                    if (d < bestD) { bestD = d; best = r; }
                }
            if (best != null)
            {
                float side = Vector3.Dot(c - best.bounds.center, normal);
                if (Mathf.Abs(side) > 0.001f) return normal * Mathf.Sign(side);
            }
            // No housing found: the side with more open space in front (a wall is close behind a wall screen).
            bool hitPlus = Physics.Raycast(c + normal * 0.05f, normal, 0.5f);
            bool hitMinus = Physics.Raycast(c - normal * 0.05f, -normal, 0.5f);
            return hitPlus && !hitMinus ? -normal : normal;
        }

        /// <summary>
        /// Picture on a monitor MODEL (the profile's monitor). Works in the monitor's own axes: the panel is found from the
        /// mesh (the stand/neck in the middle is ignored), its front is the flat side (the back bulges out where the stand
        /// joins), else the side a keyboard or chair is on.
        /// </summary>
        private static void MonitorOverlay(GameObject monitor, Material material)
        {
            Transform m = monitor.transform;
            Quaternion inv = Quaternion.Inverse(m.rotation);
            var pts = new List<Vector3>();
            foreach (KeyValuePair<Mesh, Transform> part in Meshes(monitor))
                foreach (Vector3 v in part.Key.vertices) pts.Add(inv * (part.Value.TransformPoint(v) - m.position));
            if (pts.Count == 0) return;
            Bounds lb = new Bounds(pts[0], Vector3.zero);
            foreach (Vector3 v in pts) lb.Encapsulate(v);
            bool depthX = lb.size.x < lb.size.z;
            int dA = depthX ? 0 : 2, lA = depthX ? 2 : 0;
            float halfLat = lb.extents[lA];
            var panel = new List<Vector3>();
            foreach (Vector3 v in pts)
                if (Mathf.Abs(v[lA] - lb.center[lA]) > 0.3f * halfLat && v.y > lb.min.y + 0.25f * lb.size.y) panel.Add(v);
            if (panel.Count < 8) panel = pts;
            Bounds pb = new Bounds(panel[0], Vector3.zero);
            float mean = 0f;
            foreach (Vector3 v in panel) { pb.Encapsulate(v); mean += v[dA]; }
            mean /= panel.Count;

            float sign;
            float off = mean - pb.center[dA];
            if (Mathf.Abs(off) > 0.08f * Mathf.Max(0.005f, pb.size[dA])) sign = -Mathf.Sign(off); // back is the heavy side
            else
            {
                sign = 1f;
                float bestD = 1.2f;
                Vector3 axisWorld = m.rotation * (depthX ? Vector3.right : Vector3.forward);
                foreach (Renderer r in Object.FindObjectsByType<Renderer>())
                {
                    string n = r.gameObject.name.ToLowerInvariant();
                    if (!n.Contains("keyboard") && !n.Contains("chair")) continue;
                    Vector3 d = r.bounds.center - m.position; d.y = 0f;
                    if (d.magnitude < bestD) { bestD = d.magnitude; sign = Mathf.Sign(Vector3.Dot(d, axisWorld)); }
                }
            }
            Vector3 frontLocal = (depthX ? Vector3.right : Vector3.forward) * sign;
            Vector3 face = pb.center;
            face[dA] = (sign > 0f ? pb.max[dA] : pb.min[dA]) + 0.003f * sign;

            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "ScreenContent";
            q.transform.SetParent(m.parent, true);
            q.transform.position = m.position + m.rotation * face;
            q.transform.rotation = m.rotation * Quaternion.LookRotation(-frontLocal, Vector3.up);
            Vector3 ps = m.parent != null ? m.parent.lossyScale : Vector3.one;
            q.transform.localScale = new Vector3(pb.size[lA] * 0.92f / ps.x, pb.size.y * 0.88f / ps.y, 1f / Mathf.Max(0.0001f, ps.z));
            MeshRenderer mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================== Live CCTV video wall (security checkpoint)

        private static readonly (string label, Vector3 pos, Vector3 look, int wing)[] CctvCams =
        {
            ("CAM 01  LOBBY", new Vector3(6.4f, 4.6f, 1.0f), new Vector3(-3f, 0.8f, 8f), 0),
            ("CAM 02  ENTRANCE", new Vector3(-6.4f, 4.6f, 11.0f), new Vector3(1f, 0.8f, 0f), 0),
            ("CAM 03  PLAZA", new Vector3(5.5f, 3.2f, -0.6f), new Vector3(-3f, 0.3f, -10f), 0),
            ("CAM 04  CHECKPOINT", new Vector3(3.7f, 2.95f, 17.6f), new Vector3(-2.5f, 0.9f, 13f), 0),
            ("CAM 05  EXEC CORRIDOR", new Vector3(1.2f, 2.75f, 18.6f), new Vector3(-0.2f, 1f, 34f), 0),
            ("CAM 06  CONFERENCE ROOM", new Vector3(6.7f, 2.75f, 20.3f), new Vector3(3.8f, 0.8f, 24.5f), 0),
            ("CAM 07  BOARDROOM", new Vector3(6.7f, 2.75f, 35.7f), new Vector3(3.8f, 0.8f, 31.5f), 0),
            ("CAM 08  IT SECURITY", new Vector3(-2.0f, 2.75f, 18.5f), new Vector3(-8f, 0.9f, 26f), 2),
            ("CAM 09  SERVER RACKS", new Vector3(-4.2f, 2.75f, 19.0f), new Vector3(-11f, 1f, 23f), 2),
            ("CAM 10  RESEARCH LAB", new Vector3(-1.9f, 2.75f, 30.4f), new Vector3(-7f, 0.8f, 36f), 2),
            ("CAM 11  FINANCE ARCHIVE", new Vector3(11.2f, 2.75f, 28.3f), new Vector3(8.5f, 0.8f, 33f), 4),
            ("CAM 12  CEO OFFICE  [SEALED]", new Vector3(4.7f, 2.75f, 38.3f), new Vector3(-1f, 0.6f, 43.5f), 0),
        };

        /// <summary>
        /// The wall behind the guard becomes a 4 x 3 video wall with live pictures from cameras in every room
        /// (CctvWall renders them in turn). The old six small screens are hidden.
        /// </summary>
        private static void BuildCctvWall(Transform root)
        {
            bool itWing = GameObject.Find(HeadquartersChapter2Builder.WingName) != null;
            bool ch4Wing = GameObject.Find(HeadquartersChapter4Builder.WingName) != null;
            Transform wall = HeadquartersBuilder.Group(root, "CCTV_VideoWall");
            wall.position = new Vector3(-3.87f, 1.95f, 15f);
            Material frame = EditorUtil.Lit("CCTV_WallFrame", new Color(0.04f, 0.045f, 0.05f), 0.6f, 0.4f);
            Material dome = EditorUtil.Lit("CCTV_Dome", new Color(0.08f, 0.08f, 0.09f), 0.85f, 0.2f);
            Material still = ScreenMaterial("Screen_CCTV");
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube), quad = PrimitiveMesh(PrimitiveType.Quad), sphere = PrimitiveMesh(PrimitiveType.Sphere);

            GameObject backing = new GameObject("Backing");
            backing.transform.SetParent(wall, false);
            Child(backing, "Frame", cube, frame, new Vector3(-3.885f, 1.95f, 15f) - wall.position, new Vector3(0.02f, 2.08f, 4.92f), Vector3.zero);

            Transform camGroup = HeadquartersBuilder.Group(root, "CCTV_Cameras");
            var cams = new List<Camera>();
            var screens = new List<Renderer>();
            int slot = 0;
            for (int i = 0; i < CctvCams.Length && slot < 12; i++)
            {
                var c = CctvCams[i];
                if ((c.wing == 2 && !itWing) || (c.wing == 4 && !ch4Wing)) continue;
                int col = slot % 4, row = 2 - slot / 4;
                Vector3 centre = new Vector3(-3.872f, 1.29f + row * 0.66f, 12.95f + col * 1.2f + 0.05f);
                GameObject screenGO = new GameObject("CCTV_Feed_" + (slot + 1));
                screenGO.transform.SetParent(wall, false);
                screenGO.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(Vector3.left, Vector3.up)); // seen from the room (+X)
                screenGO.transform.localScale = new Vector3(1.14f, 0.62f, 1f);
                screenGO.AddComponent<MeshFilter>().sharedMesh = quad;
                MeshRenderer mr = screenGO.AddComponent<MeshRenderer>();
                mr.sharedMaterial = still;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                HeadquartersBuilder.WorldText(wall, "CamLabel", c.label, centre + new Vector3(0.004f, 0.25f, 0f), -90f, 1.1f, 0.09f, 11,
                                              new Color(0.92f, 0.95f, 0.95f));

                GameObject camGO = new GameObject("CCTV_" + c.label.Substring(0, 6).Replace(" ", ""));
                camGO.transform.SetParent(camGroup, false);
                camGO.transform.SetPositionAndRotation(c.pos, Quaternion.LookRotation(c.look - c.pos));
                Camera cam = camGO.AddComponent<Camera>();
                cam.fieldOfView = 72f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 40f;
                cam.cullingMask = ~(1 << 5); // no UI layer
                cam.enabled = false;
                GameObject domeGO = new GameObject("Dome");
                domeGO.transform.SetParent(camGO.transform, false);
                domeGO.transform.localPosition = new Vector3(0f, 0.02f, -0.12f); // just behind the lens: never in its picture
                domeGO.transform.localScale = Vector3.one * 0.13f;
                domeGO.AddComponent<MeshFilter>().sharedMesh = sphere;
                MeshRenderer dr = domeGO.AddComponent<MeshRenderer>();
                dr.sharedMaterial = dome;
                dr.shadowCastingMode = ShadowCastingMode.Off;
                cams.Add(cam);
                screens.Add(mr);
                slot++;
            }
            CctvWall live = wall.gameObject.AddComponent<CctvWall>();
            live.cameras = cams.ToArray();
            live.screens = screens.ToArray();
            EditorUtility.SetDirty(live);
        }

        // ================================================================== Furniture and props

        /// <summary>Coffee table straight in front of its sofa, centred on it, 45 cm of leg room. Returns the table.</summary>
        private static GameObject AlignCoffeeTable(Transform root, Vector3 sofaNear, Vector3 tableNear)
        {
            GameObject sofa = FindPlaced(root, sofaNear, 1.3f, "Sofa", "Couch");
            GameObject table = FindPlaced(root, tableNear, 1.3f, "CoffeeTable", "Coffee_Table", "Table");
            if (sofa == null || table == null || table == sofa) return table;
            Bounds sb = BoundsOf(sofa), tb = BoundsOf(table);
            Vector3 d = tb.center - sb.center; d.y = 0f;
            bool alongX = Mathf.Abs(d.x) >= Mathf.Abs(d.z);                 // sofa faces along X (east/west wall) or Z
            float dir = Mathf.Sign(alongX ? d.x : d.z);
            Vector3 target = sb.center;
            if (alongX) { target.x = (dir > 0 ? sb.max.x : sb.min.x) + dir * (0.45f + tb.extents.x); target.z = sb.center.z; }
            else { target.z = (dir > 0 ? sb.max.z : sb.min.z) + dir * (0.45f + tb.extents.z); target.x = sb.center.x; }
            table.transform.position += new Vector3(target.x - tb.center.x, 0f, target.z - tb.center.z);
            return table;
        }

        /// <summary>The company name centred above the checkpoint opening (it ran into the opening and the wall end).</summary>
        private static void RepositionLogo()
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t.parent == null || t.parent.name != "Reception") continue;
                if (t.name == "Logo") t.position = new Vector3(0f, 4.55f, 11.88f);
                else if (t.name == "Tagline") t.position = new Vector3(0f, 3.95f, 11.88f);
                else if (t.name == "LogoStrip") t.position = new Vector3(0f, 3.58f, 11.88f);
            }
        }

        /// <summary>IT department corner (was a coffee trolley that looked like lab equipment): network cabinet + printer.</summary>
        private static void PlaceItEquipment(Transform root)
        {
            GameObject cabinet = HeadquartersBuilder.Place(root, ItProp("IT_NetworkCabinet"), new Vector3(-11.6f, 0f, 28.75f), 90f);
            GameObject printer = HeadquartersBuilder.Place(root, ItProp("IT_Printer"), new Vector3(-11.55f, 0f, 27.55f), 90f);
            foreach (GameObject g in new[] { cabinet, printer })
                if (g != null && g.GetComponentInChildren<Collider>() == null) g.AddComponent<BoxCollider>().size = new Vector3(0.6f, 1.2f, 0.6f);
        }

        private static GameObject ItProp(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/{name}.prefab");
            if (prefab != null) return prefab;
            return name == "IT_Printer" ? MakePrinter(new StringBuilder()) : MakeNetworkCabinet(new StringBuilder());
        }

        /// <summary>Floor network cabinet: glass door, patch panels and switches with status lights. Front = +Z.</summary>
        private static GameObject MakeNetworkCabinet(StringBuilder report)
        {
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube);
            Material body = EditorUtil.Lit("ITCab_Body", new Color(0.06f, 0.065f, 0.075f), 0.5f, 0.6f);
            Material glass = EditorUtil.Glass("ITCab_Glass", new Color(0.3f, 0.4f, 0.45f, 0.25f), 0.95f);
            Material unit = EditorUtil.Lit("ITCab_Switch", new Color(0.13f, 0.14f, 0.16f), 0.45f, 0.5f);
            Material ledG = EditorUtil.Emissive("ITCab_LedGreen", new Color(0.2f, 1f, 0.45f), 2f);
            Material ledT = EditorUtil.Emissive("ITCab_LedTeal", new Color(0f, 0.85f, 0.85f), 2f);
            GameObject root = new GameObject("IT_NetworkCabinet");
            Child(root, "Body", cube, body, new Vector3(0f, 0.65f, 0f), new Vector3(0.6f, 1.3f, 0.6f), Vector3.zero);
            for (int u = 0; u < 9; u++)
            {
                float y = 0.25f + u * 0.11f;
                Child(root, "Unit", cube, unit, new Vector3(0f, y, 0.27f), new Vector3(0.48f, 0.07f, 0.04f), Vector3.zero);
                for (int k = 0; k < 8; k++)
                    Child(root, "Led", cube, (u + k) % 3 == 0 ? ledT : ledG, new Vector3(-0.2f + k * 0.035f, y + 0.02f, 0.292f),
                          new Vector3(0.008f, 0.008f, 0.004f), Vector3.zero);
            }
            Child(root, "Door", cube, glass, new Vector3(0f, 0.66f, 0.305f), new Vector3(0.56f, 1.22f, 0.01f), Vector3.zero);
            Child(root, "Handle", cube, unit, new Vector3(0.24f, 0.7f, 0.315f), new Vector3(0.015f, 0.16f, 0.02f), Vector3.zero);
            return SaveSmallProp(root, report);
        }

        /// <summary>Office multifunction printer (floor standing). Front (panel, trays) = +Z.</summary>
        private static GameObject MakePrinter(StringBuilder report)
        {
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube);
            Material light = EditorUtil.Lit("Printer_Body", new Color(0.82f, 0.83f, 0.84f), 0.35f);
            Material dark = EditorUtil.Lit("Printer_Dark", new Color(0.12f, 0.13f, 0.14f), 0.4f);
            Material panel = EditorUtil.Emissive("Printer_Panel", new Color(0.15f, 0.55f, 0.75f), 1.2f);
            Material paper = EditorUtil.Lit("Printer_Paper", new Color(0.95f, 0.95f, 0.93f), 0.2f);
            GameObject root = new GameObject("IT_Printer");
            Child(root, "Cabinet", cube, light, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.55f), Vector3.zero);
            for (int d = 0; d < 2; d++)
                Child(root, "TrayLine", cube, dark, new Vector3(0f, 0.18f + d * 0.22f, 0.277f), new Vector3(0.5f, 0.01f, 0.005f), Vector3.zero);
            Child(root, "Printer", cube, light, new Vector3(0f, 0.78f, 0f), new Vector3(0.58f, 0.36f, 0.53f), Vector3.zero);
            Child(root, "OutputGap", cube, dark, new Vector3(0f, 0.78f, 0.1f), new Vector3(0.46f, 0.08f, 0.34f), Vector3.zero);
            Child(root, "Paper", cube, paper, new Vector3(0f, 0.75f, 0.12f), new Vector3(0.21f, 0.01f, 0.29f), Vector3.zero);
            Child(root, "Scanner", cube, dark, new Vector3(0f, 0.985f, -0.01f), new Vector3(0.58f, 0.05f, 0.5f), Vector3.zero);
            Child(root, "Panel", cube, dark, new Vector3(0.16f, 1.0f, 0.25f), new Vector3(0.22f, 0.03f, 0.1f), new Vector3(-20f, 0f, 0f));
            Child(root, "PanelScreen", cube, panel, new Vector3(0.16f, 1.017f, 0.252f), new Vector3(0.12f, 0.004f, 0.06f), new Vector3(-20f, 0f, 0f));
            return SaveSmallProp(root, report);
        }

        /// <summary>Laptop (user on the +Z side), its screen a separate quad named LaptopScreen.</summary>
        private static GameObject MakeLaptop(StringBuilder report)
        {
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube), quad = PrimitiveMesh(PrimitiveType.Quad);
            Material shell = EditorUtil.Lit("Laptop_Shell", new Color(0.42f, 0.44f, 0.47f), 0.6f, 0.7f);
            Material keys = EditorUtil.Lit("Laptop_Keys", new Color(0.06f, 0.06f, 0.07f), 0.35f);
            GameObject root = new GameObject("Desk_Laptop");
            Child(root, "Base", cube, shell, new Vector3(0f, 0.009f, 0f), new Vector3(0.34f, 0.018f, 0.24f), Vector3.zero);
            Child(root, "Keys", cube, keys, new Vector3(0f, 0.0185f, -0.015f), new Vector3(0.3f, 0.002f, 0.11f), Vector3.zero);
            Child(root, "Touchpad", cube, keys, new Vector3(0f, 0.0185f, 0.075f), new Vector3(0.1f, 0.002f, 0.06f), Vector3.zero);
            Quaternion lid = Quaternion.Euler(-14f, 0f, 0f);                // leaning back, away from the user
            Vector3 hinge = new Vector3(0f, 0.018f, -0.116f);
            Child(root, "Lid", cube, shell, hinge + lid * new Vector3(0f, 0.11f, -0.004f), new Vector3(0.34f, 0.22f, 0.008f), lid.eulerAngles);
            Child(root, "Bezel", cube, keys, hinge + lid * new Vector3(0f, 0.11f, 0.0005f), new Vector3(0.33f, 0.21f, 0.001f), lid.eulerAngles);
            Child(root, "LaptopScreen", quad, ScreenMaterial("Screen_Inbox"), hinge + lid * new Vector3(0f, 0.112f, 0.0016f),
                  new Vector3(0.305f, 0.19f, 1f), (lid * Quaternion.Euler(0f, 180f, 0f)).eulerAngles);
            return SaveSmallProp(root, report);
        }

        /// <summary>A laptop on the table in front of a seated person, its screen showing their work.</summary>
        private static void PlaceLaptop(Transform root, Vector3 seat, float yaw, string image)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropPrefabs}/Desk_Laptop.prefab");
            if (prefab == null) prefab = MakeLaptop(new StringBuilder());
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 at = seat + forward * 0.6f;
            float y;
            if (!SurfaceY(at, out y)) return; // no table there: no floating laptop
            GameObject laptop = HeadquartersBuilder.Place(root, prefab, new Vector3(at.x, y, at.z), yaw + 180f); // user (+Z) toward the seat
            if (laptop == null) return;
            Transform screen = laptop.transform.Find("LaptopScreen");
            if (screen != null) screen.GetComponent<Renderer>().sharedMaterial = ScreenMaterial(image);
        }

        /// <summary>The meeting table near a point (largest object with a top at table height).</summary>
        private static GameObject FindTableNear(Transform root, Vector3 near)
        {
            GameObject best = null;
            float bestArea = 0.6f;
            foreach (Transform child in root.Children())
            {
                Bounds b = BoundsOf(child.gameObject);
                if (b.max.y < 0.6f || b.max.y > 0.95f) continue;
                if (new Vector2(b.center.x - near.x, b.center.z - near.z).magnitude > 1f) continue;
                float area = b.size.x * b.size.z;
                if (area > bestArea) { bestArea = area; best = child.gameObject; }
            }
            return best;
        }

        // ================================================================== Photo frame facing

        /// <summary>
        /// Standing photo frame: the picture is in front of the stand, so the picture lies forward of the frame's overall
        /// centre. Turn the frame so the picture faces +Z. (The normals method looked at the back of this model.)
        /// </summary>
        private static void PhotoToFront(GameObject root, GameObject inst)
        {
            Bounds all = BoundsOf(root);
            Vector3 art = Vector3.zero;
            int count = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh mesh = mf.sharedMesh;
                Material[] mats = r.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                {
                    string n = (r.name + " " + (mats[sub] != null ? mats[sub].name : "")).ToLowerInvariant();
                    if (!n.Contains("artwork") && !n.Contains("picture") && !n.Contains("photo") && !n.Contains("canvas")) continue;
                    Vector3[] v = mesh.vertices;
                    foreach (int idx in mesh.GetTriangles(sub)) { art += mf.transform.TransformPoint(v[idx]); count++; }
                }
            }
            if (count == 0) { ArtworkToFront(root, inst, false); return; }
            Vector3 front = art / count - all.center;
            front.y = 0f;
            if (front.magnitude < 0.003f) { ArtworkToFront(root, inst, false); return; }
            Quaternion turn = Quaternion.FromToRotation(front.normalized, Vector3.forward);
            inst.transform.SetPositionAndRotation(turn * inst.transform.position, turn * inst.transform.rotation);
        }

        // ================================================================== Alex's farewell (epilogue)

        /// <summary>Alex's words for Adrian outside HQ at the end (user asked for them). Linked to the EpilogueDirector.</summary>
        private static void SetUpFarewell()
        {
            DialogueData farewell = StoryDataCreator.CreateEpilogueFarewell();
            EpilogueDirector director = Object.FindAnyObjectByType<EpilogueDirector>(FindObjectsInactive.Include);
            if (director == null || farewell == null) return;
            EditorUtil.SetRef(director, "farewell", farewell);
        }
    }
}
