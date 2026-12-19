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
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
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

        /// <summary>
        /// Select a folder of Poly Haven textures (…_diff_2k, …_nor_gl_2k, …_rough_2k)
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

            Texture2D baseMap = null, normalMap = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLower();
                if (file.Contains("diff") || file.Contains("albedo") || file.Contains("color") || file.Contains("basecolor"))
                    baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                else if (file.Contains("nor_gl") || file.Contains("normal"))
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                    }
                    normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }

            if (baseMap == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "No colour texture found (file name should contain 'diff').", "OK");
                return;
            }

            Material material = new Material(LitShader);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseMap);
            material.mainTexture = baseMap;
            if (normalMap != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normalMap);
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.35f);

            string materialPath = $"{folder}/M_{Path.GetFileName(folder)}.mat";
            AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath(materialPath));
            AssetDatabase.SaveAssets();
            Selection.activeObject = material;
            Debug.Log("CYBERTRACE: created " + materialPath + ". Adjust Smoothness to taste (polished marble ~0.8, carpet ~0.1).");
        }
    }
}
