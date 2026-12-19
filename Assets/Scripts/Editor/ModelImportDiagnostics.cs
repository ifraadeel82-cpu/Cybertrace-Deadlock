using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Characters > 0. Make Selected Models Humanoid (with check).
    /// For each selected .fbx: clears read-only flags, sets Humanoid, reimports, and reports
    /// what it ends up as, plus every custom import script that could be changing it.
    /// </summary>
    public static class ModelImportDiagnostics
    {
        [MenuItem("CYBERTRACE/Characters/0. Make Selected Models Humanoid (with check)", priority = 39)]
        public static void Run()
        {
            string[] paths = Selection.objects
                .Select(AssetDatabase.GetAssetPath)
                .Where(p => !string.IsNullOrEmpty(p) && p.ToLower().EndsWith(".fbx"))
                .Distinct().ToArray();
            if (paths.Length == 0)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Select one or more character .fbx files in the Project window first.", "OK");
                return;
            }

            var report = new StringBuilder("CYBERTRACE import check\n\n");
            report.AppendLine("Custom import scripts in this project (they run on every import):");
            int custom = 0;
            foreach (Type t in TypeCache.GetTypesDerivedFrom<AssetPostprocessor>())
            {
                if (t.Namespace != null && (t.Namespace.StartsWith("UnityEditor") || t.Namespace.StartsWith("Unity."))) continue;
                report.AppendLine("  - " + t.FullName + "   (" + ScriptPath(t) + ")");
                custom++;
            }
            if (custom == 0) report.AppendLine("  (none)");
            report.AppendLine();

            int ok = 0;
            foreach (string path in paths)
            {
                ClearReadOnly(path, report);
                ClearReadOnly(path + ".meta", report);

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();

                ModelImporter after = AssetImporter.GetAtPath(path) as ModelImporter;
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                bool human = after != null && after.animationType == ModelImporterAnimationType.Human;
                bool valid = avatar != null && avatar.isValid && avatar.isHuman;
                if (human && valid) ok++;

                report.AppendLine(Path.GetFileName(path) + ":  " +
                    (after != null ? after.animationType.ToString() : "?") +
                    (human ? (valid ? "  \u2714 avatar OK" : "  \u2716 avatar NOT valid (bones could not be mapped)") : "  \u2716 switched back (an import script above forces it)"));
            }

            string text = report.ToString();
            Debug.Log(text);
            EditorUtility.DisplayDialog("CYBERTRACE", $"{ok} of {paths.Length} model(s) are Humanoid now.\n\nFull report in the Console (copy it to Claude if any failed).", "OK");
        }

        private static void ClearReadOnly(string assetPath, StringBuilder report)
        {
            string full = Path.GetFullPath(assetPath);
            if (!File.Exists(full)) return;
            FileAttributes attributes = File.GetAttributes(full);
            if ((attributes & FileAttributes.ReadOnly) == 0) return;
            File.SetAttributes(full, attributes & ~FileAttributes.ReadOnly);
            report.AppendLine("Was read-only (fixed): " + assetPath);
        }

        private static string ScriptPath(Type t)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript " + t.Name))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(p);
                if (script != null && script.GetClass() == t) return p;
            }
            return "in a package or DLL";
        }
    }
}
