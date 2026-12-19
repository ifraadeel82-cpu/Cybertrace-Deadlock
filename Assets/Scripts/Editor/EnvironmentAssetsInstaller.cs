using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Install Environment Assets (Textures, Sky, Audio)
    ///
    /// One click that:
    ///  1. checks the Poly Haven textures, HDRI and sounds are in the project (downloads any missing
    ///     Poly Haven file straight from dl.polyhaven.org if you say yes),
    ///  2. makes the materials with the existing "Make Material From Texture Folder" code and tunes them,
    ///  3. puts them, the HDRI and the sounds into the HQ_Dressing profile,
    ///  4. updates the Headquarters scene in place (no rebuild): floors, walls, ceilings, sky,
    ///     ambient light, ambience loop, notification sound, UI clicks,
    ///  5. prints a check list of everything it verified, and offers to bake the lighting.
    /// Safe to run again.
    /// </summary>
    public static class EnvironmentAssetsInstaller
    {
        public const string TexturesFolder = "Assets/Art/Textures";
        public const string HdriFolder = TexturesFolder + "/HDRI";
        public const string AudioFolder = "Assets/Audio";

        private const string PolyHavenFiles = "https://dl.polyhaven.org/file/ph-assets";

        // ------------------------------------------------------------------ What we install

        /// <summary>A Poly Haven texture set (CC0) and the material(s) made from it.</summary>
        private class TextureSet
        {
            public string folder;          // Assets/Art/Textures/<folder>
            public string slug;            // Poly Haven asset id (polyhaven.com/a/<slug>)
            public string title;
            public string[] maps;          // file suffixes to download
        }

        /// <summary>One material made from a texture set, and where it goes.</summary>
        private class SurfaceMaterial
        {
            public string folder;          // texture set folder
            public string materialName;    // M_... saved in that folder
            public string profileSlot;     // HQDressingProfile field
            public string replaces;        // the plain colour material the HQ builder used before
            public EditorUtil.SurfaceSettings settings;
        }

        private static readonly string[] Maps = { "diff", "nor_gl", "rough", "ao" };

        private static readonly TextureSet[] Textures =
        {
            new TextureSet { folder = "Marble",    slug = "marble_01",         title = "Marble 01 by Rob Tuytel",                maps = Maps },
            new TextureSet { folder = "Carpet",    slug = "dirty_carpet",      title = "Dirty Carpet by Rohit Seervi",           maps = Maps },
            new TextureSet { folder = "WoodFloor", slug = "wood_floor",        title = "Wood Floor by Dimitrios Savva",          maps = Maps },
            new TextureSet { folder = "Concrete",  slug = "concrete_pavement", title = "Concrete Pavement by Charlotte Baglioni", maps = Maps },
            new TextureSet { folder = "Plaster",   slug = "white_stucco",      title = "White Stucco by Amal Kumar",             maps = Maps },
        };

        private const string HdriSlug = "canary_wharf";
        private const string HdriTitle = "Canary Wharf by Andreas Mischok";

        // metresPerTile = the real size Poly Haven scanned (so tiles and planks are life-size).
        // These roughness maps are almost flat, so a hand-tuned smoothness looks better (useRoughnessMap = false).
        private static readonly SurfaceMaterial[] Surfaces =
        {
            // Reception + checkpoint: polished marble, high gloss, crisp reflections.
            new SurfaceMaterial { folder = "Marble", materialName = "M_Marble", profileSlot = "receptionFloor", replaces = "M_HQ_MarbleFloor",
                settings = new EditorUtil.SurfaceSettings { tint = new Color(0.96f, 0.96f, 0.98f), metresPerTile = 1.5f, smoothness = 0.88f,
                                                            normalStrength = 0.5f, occlusionStrength = 0.6f, useRoughnessMap = false } },
            // Corridor + meeting rooms: dark office carpet, pushed toward the game's navy.
            new SurfaceMaterial { folder = "Carpet", materialName = "M_Carpet", profileSlot = "corridorFloor", replaces = "M_HQ_NavyCarpet",
                settings = new EditorUtil.SurfaceSettings { tint = new Color(0.8f, 0.86f, 1f), metresPerTile = 0.6f, smoothness = 0.1f,
                                                            normalStrength = 1f, occlusionStrength = 1f, useRoughnessMap = false } },
            // CEO office: wood planks, satin varnish.
            new SurfaceMaterial { folder = "WoodFloor", materialName = "M_WoodFloor", profileSlot = "officeFloor", replaces = "M_HQ_DarkWoodFloor",
                settings = new EditorUtil.SurfaceSettings { tint = new Color(0.85f, 0.82f, 0.8f), metresPerTile = 1.7f, smoothness = 0.6f,
                                                            normalStrength = 0.8f, occlusionStrength = 0.8f, useRoughnessMap = false } },
            // Outside plaza: concrete pavers.
            new SurfaceMaterial { folder = "Concrete", materialName = "M_Concrete", profileSlot = "plazaFloor", replaces = "M_HQ_PlazaConcrete",
                settings = new EditorUtil.SurfaceSettings { metresPerTile = 1.8f, smoothness = 0.2f,
                                                            normalStrength = 1f, occlusionStrength = 1f, useRoughnessMap = false } },
            // Walls: smooth white plaster. Same textures with a navy tint for accent walls, and for ceilings.
            new SurfaceMaterial { folder = "Plaster", materialName = "M_Plaster", profileSlot = "walls", replaces = "M_HQ_Wall",
                settings = new EditorUtil.SurfaceSettings { tint = new Color(0.97f, 0.97f, 0.98f), metresPerTile = 2f, smoothness = 0.25f,
                                                            normalStrength = 0.3f, occlusionStrength = 0.5f, useRoughnessMap = false } },
            new SurfaceMaterial { folder = "Plaster", materialName = "M_Plaster_NavyAccent", profileSlot = "accentWall", replaces = "M_HQ_NavyAccent",
                settings = new EditorUtil.SurfaceSettings { tint = new Color(0.13f, 0.18f, 0.3f), metresPerTile = 2f, smoothness = 0.35f,
                                                            normalStrength = 0.3f, occlusionStrength = 0.5f, useRoughnessMap = false } },
            new SurfaceMaterial { folder = "Plaster", materialName = "M_Plaster_Ceiling", profileSlot = "ceiling", replaces = "M_HQ_Ceiling",
                settings = new EditorUtil.SurfaceSettings { tint = Color.white, metresPerTile = 2f, smoothness = 0.1f,
                                                            normalStrength = 0.2f, occlusionStrength = 0.3f, useRoughnessMap = false } },
        };

        private const string AmbiencePath = AudioFolder + "/Ambience/office_ambience_loop.ogg";
        private const string NotificationPath = AudioFolder + "/SFX/computer_notification.wav";
        private const string ClickPath = AudioFolder + "/UI/ui_click_soft.wav";

        private static string HdriPath => $"{HdriFolder}/{HdriSlug}_2k.hdr";
        private static string TexturePath(TextureSet t, string map) => $"{TexturesFolder}/{t.folder}/{t.slug}_{map}_2k.jpg";

        // ------------------------------------------------------------------ Menu

        [MenuItem("CYBERTRACE/Install Environment Assets (Textures, Sky, Audio)", priority = 22)]
        public static void Install()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var report = new Report();

            // 1. Files ------------------------------------------------------------
            List<(string url, string path)> missing = FindMissingPolyHavenFiles();
            if (missing.Count > 0)
            {
                bool download = EditorUtility.DisplayDialog("CYBERTRACE",
                    $"{missing.Count} Poly Haven file(s) are not in the project yet.\n\n" +
                    "Download them now from polyhaven.com (free, CC0)? About 60 MB.", "Download", "Skip");
                if (download) Download(missing, report);
            }
            AssetDatabase.Refresh();
            WriteLicenceFiles();

            foreach (TextureSet t in Textures)
                foreach (string map in t.maps)
                    report.FileCheck(TexturePath(t, map), AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(t, map)) != null);
            Texture hdri = ImportHdri();
            report.FileCheck(HdriPath, hdri != null);

            AudioClip ambience = ImportAudio(AmbiencePath);
            AudioClip notification = ImportAudio(NotificationPath);
            AudioClip click = ImportAudio(ClickPath);
            report.FileCheck(AmbiencePath, ambience != null);
            report.FileCheck(NotificationPath, notification != null);
            report.FileCheck(ClickPath, click != null);

            // 2. Materials --------------------------------------------------------
            bool updateExisting = true;
            var existing = new List<string>();
            foreach (SurfaceMaterial s in Surfaces)
                if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(s)) != null) existing.Add(s.materialName);
            if (existing.Count > 0)
                updateExisting = EditorUtility.DisplayDialog("CYBERTRACE",
                    "These materials already exist:\n" + string.Join(", ", existing) +
                    "\n\nUpdate them with the tuned settings (tiling, smoothness, tint)? Scene links are kept either way.",
                    "Update", "Keep mine");

            var made = new Dictionary<string, Material>();
            foreach (SurfaceMaterial s in Surfaces)
            {
                string folder = $"{TexturesFolder}/{s.folder}";
                Material m = AssetDatabase.IsValidFolder(folder)
                    ? EditorUtil.CreateMaterialFromTextureFolder(folder, s.materialName, s.settings, updateExisting)
                    : null;
                made[s.profileSlot] = m;
                report.Check($"Material {s.materialName}", m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null,
                             m == null ? "texture folder missing" : "");
            }

            // 3. Profile ----------------------------------------------------------
            HQDressingProfile profile = HeadquartersBuilder.GetOrCreateProfile();
            var previous = new Dictionary<string, Material>();
            var assignments = new List<(string field, Object value)>();
            foreach (SurfaceMaterial s in Surfaces)
                if (made[s.profileSlot] != null) assignments.Add((s.profileSlot, made[s.profileSlot]));
            if (hdri != null) assignments.Add(("skyHdri", hdri));
            if (ambience != null) assignments.Add(("officeAmbience", ambience));
            if (notification != null) assignments.Add(("notificationSound", notification));
            if (click != null) assignments.Add(("computerClick", click));
            FillProfile(profile, assignments, previous);

            // 4. Scene ------------------------------------------------------------
            if (File.Exists(HeadquartersBuilder.ScenePath))
            {
                EditorSceneManager.OpenScene(HeadquartersBuilder.ScenePath, OpenSceneMode.Single);
                UpdateScene(profile, previous, report);
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            else
            {
                report.Note("Headquarters scene not built yet. Run CYBERTRACE > Build Headquarters (Chapters 1, 2, 4): it uses everything above.");
            }

            AssetDatabase.SaveAssets();
            report.Print();

            if (File.Exists(HeadquartersBuilder.ScenePath) && report.Failures == 0 &&
                EditorUtility.DisplayDialog("CYBERTRACE",
                    "Environment assets installed and checked (details in the Console).\n\n" +
                    "Bake the lighting now? This takes a few minutes and makes the new sky and materials light the rooms properly.",
                    "Bake now", "Later"))
            {
                Lightmapping.BakeAsync();
            }
            else if (report.Failures > 0)
            {
                EditorUtility.DisplayDialog("CYBERTRACE",
                    $"{report.Failures} item(s) need attention. See the Console for the list.", "OK");
            }
        }

        // ------------------------------------------------------------------ Files

        private static List<(string, string)> FindMissingPolyHavenFiles()
        {
            var list = new List<(string, string)>();
            foreach (TextureSet t in Textures)
                foreach (string map in t.maps)
                {
                    string path = TexturePath(t, map);
                    if (!File.Exists(path))
                        list.Add(($"{PolyHavenFiles}/Textures/jpg/2k/{t.slug}/{t.slug}_{map}_2k.jpg", path));
                }
            if (!File.Exists(HdriPath))
                list.Add(($"{PolyHavenFiles}/HDRIs/hdr/2k/{HdriSlug}_2k.hdr", HdriPath));
            return list;
        }

        private static void Download(List<(string url, string path)> files, Report report)
        {
            try
            {
                for (int i = 0; i < files.Count; i++)
                {
                    (string url, string path) = files[i];
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (UnityWebRequest request = UnityWebRequest.Get(url))
                    {
                        request.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
                        UnityWebRequestAsyncOperation op = request.SendWebRequest();
                        while (!op.isDone)
                        {
                            if (EditorUtility.DisplayCancelableProgressBar("CYBERTRACE: downloading from Poly Haven",
                                    $"{Path.GetFileName(path)}  ({i + 1}/{files.Count})", (i + request.downloadProgress) / files.Count))
                            {
                                request.Abort();
                                report.Note("Download cancelled.");
                                return;
                            }
                            System.Threading.Thread.Sleep(30);
                        }
                        if (request.result != UnityWebRequest.Result.Success)
                        {
                            if (File.Exists(path)) File.Delete(path);
                            report.Check("Download " + Path.GetFileName(path), false, request.error + "  " + url);
                        }
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Keeps the CC0 licence and source next to each Poly Haven asset.</summary>
        private static void WriteLicenceFiles()
        {
            foreach (TextureSet t in Textures)
                WriteLicence($"{TexturesFolder}/{t.folder}", t.title, $"https://polyhaven.com/a/{t.slug}");
            WriteLicence(HdriFolder, HdriTitle + " (HDRI)", $"https://polyhaven.com/a/{HdriSlug}");
        }

        private static void WriteLicence(string folder, string title, string url)
        {
            string path = folder + "/LICENSE.txt";
            if (!Directory.Exists(folder) || File.Exists(path)) return;
            File.WriteAllText(path,
                $"{title}\nSource: {url}\nAuthor: Poly Haven (polyhaven.com)\n" +
                "Licence: CC0 1.0 Universal (public domain). Free for any use, no credit required.\n" +
                "https://polyhaven.com/license\n");
            AssetDatabase.ImportAsset(path);
        }

        private static Texture ImportHdri()
        {
            if (!File.Exists(HdriPath)) return null;
            var importer = AssetImporter.GetAtPath(HdriPath) as TextureImporter;
            if (importer != null && (importer.mipmapEnabled || importer.wrapModeV != TextureWrapMode.Clamp))
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.mipmapEnabled = false;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture>(HdriPath);
        }

        private static AudioClip ImportAudio(string path)
        {
            if (!File.Exists(path)) return null;
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                bool ambience = path.Contains("/Ambience/");
                AudioClipLoadType wanted = ambience ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (importer.defaultSampleSettings.loadType != wanted)
                {
                    AssetImportRules.ApplyAudioSettings(importer, path);
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static string MaterialPath(SurfaceMaterial s) => $"{TexturesFolder}/{s.folder}/{s.materialName}.mat";

        // ------------------------------------------------------------------ Profile

        /// <summary>
        /// Puts the new assets into the HQ_Dressing profile. Empty slots and slots holding the
        /// builder's plain materials are filled. Slots where you chose something else are only
        /// replaced if you say so.
        /// </summary>
        private static void FillProfile(HQDressingProfile profile, List<(string field, Object value)> assignments,
                                        Dictionary<string, Material> previous)
        {
            var so = new SerializedObject(profile);
            var conflicts = new List<string>();
            foreach (var a in assignments)
            {
                Object current = so.FindProperty(a.field).objectReferenceValue;
                if (current != null && current != a.value && !IsOurs(current)) conflicts.Add($"{a.field} ({current.name})");
            }

            bool replaceConflicts = conflicts.Count == 0 || EditorUtility.DisplayDialog("CYBERTRACE",
                "The HQ_Dressing profile already has your own choice in:\n" + string.Join("\n", conflicts) +
                "\n\nReplace them with the new Poly Haven assets / sounds?", "Replace", "Keep mine");

            foreach (var a in assignments)
            {
                SerializedProperty property = so.FindProperty(a.field);
                Object current = property.objectReferenceValue;
                if (current is Material oldMaterial) previous[a.field] = oldMaterial;
                if (current != null && current != a.value && !IsOurs(current) && !replaceConflicts) continue;
                property.objectReferenceValue = a.value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        /// <summary>True for assets this tool or the HQ builder made (safe to replace).</summary>
        private static bool IsOurs(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            return path.StartsWith(EditorUtil.GeneratedMaterials) || path.StartsWith(TexturesFolder) || path.StartsWith(AudioFolder);
        }

        // ------------------------------------------------------------------ Scene

        private static void UpdateScene(HQDressingProfile profile, Dictionary<string, Material> previous, Report report)
        {
            GameObject architecture = GameObject.Find("Architecture");
            if (architecture == null)
            {
                report.Check("Headquarters scene has an 'Architecture' object", false, "rebuild with Build Headquarters");
                return;
            }

            // Old material -> new material
            var swap = new Dictionary<Material, Material>();
            var so = new SerializedObject(profile);
            foreach (SurfaceMaterial s in Surfaces)
            {
                Material target = so.FindProperty(s.profileSlot).objectReferenceValue as Material;
                if (target == null) continue;
                Material fallback = AssetDatabase.LoadAssetAtPath<Material>($"{EditorUtil.GeneratedMaterials}/{s.replaces}.mat");
                if (fallback != null && fallback != target) swap[fallback] = target;
                if (previous.TryGetValue(s.profileSlot, out Material old) && old != null && old != target) swap[old] = target;
            }

            int swapped = 0;
            foreach (MeshRenderer renderer in architecture.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && swap.TryGetValue(materials[i], out Material replacement))
                    {
                        materials[i] = replacement;
                        changed = true;
                    }
                if (!changed) continue;
                renderer.sharedMaterials = materials;
                swapped++;
            }

            int remeshed = BoxUVMapper.Apply(architecture.transform, HeadquartersBuilder.TexturedMaterials(architecture.transform));
            report.Note($"{swapped} surfaces switched to the new materials (0 is normal on a second run).");
            report.Note($"{remeshed} surfaces given real-world texture scale (metre-based UVs).");

            // Each slot actually in use in the scene?
            foreach (SurfaceMaterial s in Surfaces)
            {
                Material target = so.FindProperty(s.profileSlot).objectReferenceValue as Material;
                if (target == null) continue;
                report.Check($"{s.materialName} assigned in scene", IsUsed(architecture, target), "no surface uses it");
            }

            HeadquartersBuilder.SetupSkyAndAmbient(profile);
            report.Check("Skybox uses the city HDRI", RenderSettings.skybox != null &&
                         profile.skyHdri != null && RenderSettings.skybox.GetTexture("_MainTex") == profile.skyHdri);

            HeadquartersBuilder.WireAudio(profile);
            VerifyAudio(profile, report);

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        private static bool IsUsed(GameObject root, Material material)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m == material) return true;
            return false;
        }

        private static void VerifyAudio(HQDressingProfile p, Report report)
        {
            GameObject amb = GameObject.Find("Audio_OfficeAmbience");
            AudioSource source = amb != null ? amb.GetComponent<AudioSource>() : null;
            report.Check("Office ambience loops in the scene",
                         source != null && source.clip == p.officeAmbience && source.loop && p.officeAmbience != null);

            var notification = Object.FindAnyObjectByType<Cybertrace.UI.NotificationUI>();
            report.Check("Notification pop-ups play the notification sound",
                         notification != null && RefIs(notification, "sound", p.notificationSound) && p.notificationSound != null);

            var director = Object.FindAnyObjectByType<Cybertrace.Story.ChapterOneDirector>();
            report.Check("Chapter 1 messages play the notification sound",
                         director != null && RefIs(director, "notificationSound", p.notificationSound) && p.notificationSound != null);

            var ui = Object.FindAnyObjectByType<Cybertrace.UI.UIAudio>();
            report.Check("UI buttons play the click sound", ui != null && RefIs(ui, "clickSound", p.computerClick) && p.computerClick != null);
        }

        private static bool RefIs(Object target, string field, Object value)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(field);
            return property != null && property.objectReferenceValue == value;
        }

        // ------------------------------------------------------------------ Report

        private class Report
        {
            private readonly StringBuilder text = new StringBuilder("CYBERTRACE: Environment assets check\n");
            public int Failures { get; private set; }

            public void FileCheck(string path, bool ok) => Check("File " + path, ok, "missing: see Docs/ENVIRONMENT_ASSETS.md");

            public void Check(string what, bool ok, string detail = "")
            {
                if (!ok) Failures++;
                text.Append(ok ? "  [OK]   " : "  [FAIL] ").Append(what);
                if (!string.IsNullOrEmpty(detail)) text.Append("  (").Append(detail).Append(')');
                text.Append('\n');
            }

            public void Note(string note) => text.Append("  [i]    ").Append(note).Append('\n');

            public void Print()
            {
                text.Append(Failures == 0 ? "All checks passed." : $"{Failures} problem(s).");
                if (Failures == 0) Debug.Log(text.ToString());
                else Debug.LogWarning(text.ToString());
            }
        }
    }
}
