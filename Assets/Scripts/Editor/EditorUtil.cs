using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cybertrace.EditorTools
{
    /// <summary>Shared helpers for the CYBERTRACE editor tools.</summary>
    public static class EditorUtil
    {
        public const string GeneratedMaterials = "Assets/Art/Materials/Generated";

        // ------------------------------------------------------------------ Inspector wiring

        /// <summary>Sets a private [SerializeField] reference, the same as dragging it in the Inspector.</summary>
        public static void SetRef(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"CYBERTRACE: field '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefArray(Object target, string fieldName, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"CYBERTRACE: field '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string fieldName, string value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"CYBERTRACE: field '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }
            property.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string fieldName, bool value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"CYBERTRACE: field '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }
            property.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Folders and assets

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T FindAsset<T>(string nameContains) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(nameContains + " t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) return asset;
            }
            return null;
        }

        public static T[] FindAllAssets<T>() where T : Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null)
                .ToArray();
        }

        public static void AddSceneToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ Materials (URP Lit)

        private static Shader LitShader
        {
            get
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                return shader != null ? shader : Shader.Find("Standard");
            }
        }

        /// <summary>Creates (or reuses) an opaque PBR material.</summary>
        public static Material Lit(string name, Color color, float smoothness = 0.5f, float metallic = 0f)
        {
            string path = $"{GeneratedMaterials}/M_{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            EnsureFolder(GeneratedMaterials);
            material = new Material(LitShader);
            SetColor(material, color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Creates (or reuses) a glowing material (screens, light panels, logo).</summary>
        public static Material Emissive(string name, Color color, float intensity)
        {
            string path = $"{GeneratedMaterials}/M_{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            EnsureFolder(GeneratedMaterials);
            material = new Material(LitShader);
            SetColor(material, Color.black);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Creates (or reuses) a see-through material (glass walls, windows, shards).</summary>
        public static Material Glass(string name, Color tint, float smoothness = 0.95f)
        {
            string path = $"{GeneratedMaterials}/M_{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            EnsureFolder(GeneratedMaterials);
            material = new Material(LitShader);
            SetColor(material, tint);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Surface"))
            {
                // URP Lit "Surface Type: Transparent"
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        // ------------------------------------------------------------------ Poly Haven helper

        /// <summary>How a texture set should look on a surface (used by Make Material).</summary>
        public class SurfaceSettings
        {
            public Color tint = Color.white;
            /// <summary>Real-world size of one texture repeat, in metres (needs BoxUVMapper UVs).</summary>
            public float metresPerTile = 2f;
            /// <summary>Smoothness multiplier when a roughness map is used, else the flat smoothness.</summary>
            public float smoothness = 0.5f;
            public float metallic = 0f;
            public float normalStrength = 1f;
            public float occlusionStrength = 1f;
            /// <summary>Turn the Poly Haven roughness map into URP's smoothness map.</summary>
            public bool useRoughnessMap = true;

            /// <summary>Sensible defaults from the folder name (marble, carpet, wood...).</summary>
            public static SurfaceSettings GuessFromName(string name)
            {
                string n = name.ToLowerInvariant();
                var s = new SurfaceSettings();
                if (n.Contains("marble"))                          { s.smoothness = 0.9f; s.metresPerTile = 2f; }
                else if (n.Contains("carpet") || n.Contains("fabric")) { s.smoothness = 0.6f; s.metresPerTile = 1f; s.useRoughnessMap = true; }
                else if (n.Contains("wood") || n.Contains("floor")) { s.smoothness = 0.85f; s.metresPerTile = 2f; }
                else if (n.Contains("concrete"))                   { s.smoothness = 0.7f; s.metresPerTile = 3f; }
                else if (n.Contains("plaster") || n.Contains("wall")) { s.smoothness = 0.6f; s.metresPerTile = 2.5f; }
                return s;
            }
        }

        /// <summary>
        /// Select a folder of Poly Haven textures (…_diff_2k, …_nor_gl_2k, …_rough_2k, …_ao_2k)
        /// and this makes a ready URP material next to them.
        /// </summary>
        [MenuItem("CYBERTRACE/Make Material From Selected Texture Folder")]
        public static void MaterialFromTextureFolder()
        {
            string folder = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Select a folder of textures in the Project window first.", "OK");
                return;
            }

            string folderName = Path.GetFileName(folder);
            string materialName = "M_" + folderName;
            bool update = false;
            if (AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{materialName}.mat") != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("CYBERTRACE",
                    $"{materialName} already exists. Update it (keeps every scene link) or make a new copy?",
                    "Update", "Cancel", "Make copy");
                if (choice == 1) return;
                update = choice == 0;
                if (!update)
                    materialName = Path.GetFileNameWithoutExtension(AssetDatabase.GenerateUniqueAssetPath($"{folder}/{materialName}.mat"));
            }

            Material material = CreateMaterialFromTextureFolder(folder, materialName, SurfaceSettings.GuessFromName(folderName), update);
            if (material == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "No colour texture found (file name should contain 'diff').", "OK");
                return;
            }
            Selection.activeObject = material;
            Debug.Log($"CYBERTRACE: material ready: {AssetDatabase.GetAssetPath(material)}. Adjust Smoothness / Tiling to taste.");
        }

        /// <summary>
        /// Builds (or updates) a URP Lit material from a Poly Haven texture folder.
        /// Returns null if the folder has no colour texture. Saved as {folder}/{materialName}.mat.
        /// If the material exists and updateExisting is false, it is returned untouched.
        /// </summary>
        public static Material CreateMaterialFromTextureFolder(string folder, string materialName, SurfaceSettings settings, bool updateExisting)
        {
            string materialPath = $"{folder}/{materialName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material != null && !updateExisting) return material;

            string baseMapPath = null, normalPath = null, roughPath = null, aoPath = null, smoothPath = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path).Replace('\\', '/') != folder) continue; // this folder only
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (file.Contains("smoothness")) smoothPath = path;
                else if (file.Contains("diff") || file.Contains("albedo") || file.Contains("basecolor") || file.Contains("color")) baseMapPath = path;
                else if (file.Contains("nor_gl") || file.Contains("normal") || (file.Contains("_nor_") && normalPath == null)) normalPath = path;
                else if (file.Contains("rough")) roughPath = path;
                else if (file.Contains("_ao_") || file.EndsWith("_ao")) aoPath = path;
            }
            if (baseMapPath == null) return null;

            if (normalPath != null)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
            }
            if (settings.useRoughnessMap && smoothPath == null && roughPath != null)
                smoothPath = SmoothnessFromRoughness(roughPath);

            bool isNew = material == null;
            if (isNew) material = new Material(LitShader);
            else if (material.shader != LitShader) material.shader = LitShader;

            Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);
            Vector2 tiling = Vector2.one / Mathf.Max(0.05f, settings.metresPerTile);
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", baseMap);
                material.SetTextureScale("_BaseMap", tiling);
            }
            material.mainTexture = baseMap;
            material.mainTextureScale = tiling;
            SetColor(material, settings.tint);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", settings.metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", settings.smoothness);

            // Normal map
            Texture2D normalMap = normalPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normalMap);
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", settings.normalStrength);
            SetKeyword(material, "_NORMALMAP", normalMap != null);

            // Smoothness map (URP reads smoothness from the alpha of the Metallic map)
            Texture2D smoothMap = settings.useRoughnessMap && smoothPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(smoothPath) : null;
            if (material.HasProperty("_MetallicGlossMap")) material.SetTexture("_MetallicGlossMap", smoothMap);
            if (material.HasProperty("_SmoothnessTextureChannel")) material.SetFloat("_SmoothnessTextureChannel", 0f);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", smoothMap != null);

            // Ambient occlusion
            Texture2D aoMap = aoPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath) : null;
            if (material.HasProperty("_OcclusionMap")) material.SetTexture("_OcclusionMap", aoMap);
            if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", settings.occlusionStrength);
            SetKeyword(material, "_OCCLUSIONMAP", aoMap != null);

            if (isNew) AssetDatabase.CreateAsset(material, materialPath);
            else EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
        }

        /// <summary>
        /// URP wants smoothness (1 = mirror), Poly Haven gives roughness (1 = matte).
        /// Writes {name}_smoothness_2k.png next to the roughness map: alpha = 1 - roughness, RGB = 0 (non-metal).
        /// </summary>
        public static string SmoothnessFromRoughness(string roughPath)
        {
            string file = Path.GetFileNameWithoutExtension(roughPath);
            string outName = file.ToLowerInvariant().Contains("rough")
                ? System.Text.RegularExpressions.Regex.Replace(file, "rough", "smoothness", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                : file + "_smoothness";
            string outPath = Path.GetDirectoryName(roughPath).Replace('\\', '/') + "/" + outName + ".png";
            if (File.Exists(outPath)) return outPath;

            Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!source.LoadImage(File.ReadAllBytes(roughPath)))
            {
                Object.DestroyImmediate(source);
                Debug.LogWarning("CYBERTRACE: could not read " + roughPath);
                return null;
            }
            Color32[] pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, (byte)(255 - pixels[i].r));
            Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true);
            result.SetPixels32(pixels);
            result.Apply();
            File.WriteAllBytes(outPath, result.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(result);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceSynchronousImport);
            return outPath;
        }
    }
}
