using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE > Android menus: set up the project for phones and build an .apk.
    /// Touch controls need no setup: TouchControls creates itself on a phone.
    /// </summary>
    public static class AndroidBuildTool
    {
        private const string ApkPath = "Builds/Android/CybertraceDeadlock.apk";

        [MenuItem("CYBERTRACE/Android/1. Apply Android Settings", priority = 300)]
        public static void ApplySettings()
        {
            if (!AndroidSupportInstalled()) return;
            if (EditorBuildSettings.scenes.Length == 0)
                Debug.LogWarning("CYBERTRACE: no scenes in the build list. Run CYBERTRACE > Set Up Full Game first.");

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP); // needed for 64-bit
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;      // Google Play needs ARM64

            if (PlayerSettings.GetApplicationIdentifier(android).Contains("DefaultCompany"))
                PlayerSettings.SetApplicationIdentifier(android, "com.cybertrace.deadlock");

            SetLandscape();
            AssetDatabase.SaveAssets();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool ok = EditorUtility.DisplayDialog("Switch to Android",
                    "Settings applied. Switch the project to Android now?\n\nUnity re-imports textures for phones. This can take 10 to 30 minutes the first time.",
                    "Switch now", "Later");
                if (ok) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            Debug.Log("CYBERTRACE: Android settings applied (IL2CPP, ARM64, landscape, id "
                      + PlayerSettings.GetApplicationIdentifier(android) + ").");
        }

        [MenuItem("CYBERTRACE/Android/2. Build APK", priority = 301)]
        public static void BuildApk() => Build(BuildOptions.None);

        [MenuItem("CYBERTRACE/Android/3. Build And Run On Phone (USB)", priority = 302)]
        public static void BuildAndRun() => Build(BuildOptions.AutoRunPlayer);

        private static void Build(BuildOptions options)
        {
            if (!AndroidSupportInstalled()) return;
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("No scenes", "Run CYBERTRACE > Set Up Full Game first.", "OK");
                return;
            }
            ApplySettingsQuiet();
            EditorUserBuildSettings.buildAppBundle = false; // .apk you can copy to a phone (not .aab)
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            });

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"CYBERTRACE: APK built: {Path.GetFullPath(ApkPath)} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(ApkPath);
            }
            else Debug.LogError("CYBERTRACE: Android build failed (" + report.summary.result + "). See the red Console errors above.");
        }

        /// <summary>Landscape only (both ways round). Also run automatically before every Android build.</summary>
        public static void SetLandscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        private static void ApplySettingsQuiet()
        {
            SetLandscape();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        private static bool AndroidSupportInstalled()
        {
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)) return true;
            EditorUtility.DisplayDialog("Android Build Support missing",
                "Open Unity Hub > Installs > Unity 6000.7.0f1 > Manage (gear) > Add modules > tick Android Build Support (with OpenJDK and Android SDK & NDK Tools). Then restart Unity.",
                "OK");
            return false;
        }
    }

    /// <summary>
    /// Runs before ANY Android build (our menu, Build Profiles > Build, or Build And Run),
    /// so the game is always landscape even if menu 1 was skipped.
    /// </summary>
    public class AndroidLandscapeBeforeBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            AndroidBuildTool.SetLandscape();
            Debug.Log("CYBERTRACE: Android build set to landscape only.");
        }
    }
}
