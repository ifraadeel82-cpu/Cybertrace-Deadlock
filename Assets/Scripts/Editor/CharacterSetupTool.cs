using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cybertrace.Cameras;
using Cybertrace.Gameplay;
using Cybertrace.Player;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Turns imported character models (Rocketbox / Mixamo FBX) into game-ready characters.
    /// Select a character model in the Project window, then use a CYBERTRACE > Characters menu item.
    /// Animations are read from Assets/Animations/Mixamo by file name (Idle, Walking, Running, ...).
    /// </summary>
    public static class CharacterSetupTool
    {
        private const string MixamoFolder = "Assets/Animations/Mixamo";
        private const string ControllerFolder = "Assets/Animations/Controllers";
        private const string PrefabFolder = "Assets/Prefabs/Characters";

        // ------------------------------------------------------------------ Menu items

        [MenuItem("CYBERTRACE/Characters/1. Prepare Mixamo Animations", priority = 40)]
        public static void PrepareMixamo()
        {
            EditorUtil.EnsureFolder(MixamoFolder);
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) continue;

                string file = Path.GetFileNameWithoutExtension(path).ToLower();
                bool loop = file.Contains("idle") || file.Contains("walk") || file.Contains("run") || file.Contains("talk") || file.Contains("typing");

                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.loopTime = loop;
                    clip.lockRootRotation = true;     // "Bake Into Pose": no spinning
                    clip.keepOriginalOrientation = true;
                    clip.lockRootHeightY = true;      // no bobbing up/down
                    clip.keepOriginalPositionY = true;
                    clip.lockRootPositionXZ = loop;   // walking/running stay in place (our script moves the player)
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"CYBERTRACE: prepared {count} Mixamo animation file(s) in {MixamoFolder}.");
        }

        [MenuItem("CYBERTRACE/Characters/2. Set Up Alex (Player) From Selected Model", priority = 41)]
        public static void SetUpAlex()
        {
            GameObject model = SelectedModel();
            if (model == null) return;
            PrepareMixamo();

            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Open a scene that has the Player (e.g. Headquarters) first.", "OK");
                return;
            }

            AnimatorController controller = BuildLocomotionController("AC_Alex");

            // Remove the old body (capsule or previous model)
            foreach (Transform child in player.transform.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Body") || child.name == "Alex") Object.DestroyImmediate(child.gameObject);

            GameObject alex = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
            alex.name = "Alex";
            alex.transform.localPosition = Vector3.zero;
            alex.transform.localRotation = Quaternion.identity;
            SetLayerRecursive(alex, 2); // Ignore Raycast, like the Player

            Animator animator = alex.GetComponent<Animator>();
            if (animator == null) animator = alex.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false; // PlayerMovement moves the character, not the animation
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Renderer[] renderers = alex.GetComponentsInChildren<Renderer>();
            CameraManager cameraManager = player.GetComponent<CameraManager>();
            if (cameraManager != null) EditorUtil.SetRefArray(cameraManager, "bodyRenderers", renderers.Cast<Object>().ToArray());
            PlayerAnimator playerAnimator = player.GetComponent<PlayerAnimator>();
            if (playerAnimator != null) EditorUtil.SetRef(playerAnimator, "animator", animator);

            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log("CYBERTRACE: Alex is set up. Press Play and press V to see him in third person. Save the scene.");
        }

        [MenuItem("CYBERTRACE/Characters/3. Set Up Receptionist From Selected Model", priority = 42)]
        public static void SetUpReceptionist() => SetUpNpc("Receptionist", (p, prefab) => p.receptionist = prefab);

        [MenuItem("CYBERTRACE/Characters/4. Set Up Security Guard From Selected Model", priority = 43)]
        public static void SetUpGuard() => SetUpNpc("SecurityGuard", (p, prefab) => p.securityGuard = prefab);

        [MenuItem("CYBERTRACE/Characters/6. Set Up Ethan Cole From Selected Model", priority = 45)]
        public static void SetUpEthan() => SetUpNpc("EthanCole", (p, prefab) => p.ethan = prefab);

        [MenuItem("CYBERTRACE/Characters/5. Set Up Adrian Cross (Body) From Selected Model", priority = 44)]
        public static void SetUpAdrianBody()
        {
            GameObject model = SelectedModel();
            if (model == null) return;
            PrepareMixamo();

            AnimationClip deathClip = FindClip("dying", "death", "dead");
            if (deathClip == null)
            {
                EditorUtility.DisplayDialog("CYBERTRACE",
                    "No death animation found. Download a Mixamo animation such as \"Dying\" into Assets/Animations/Mixamo and try again.", "OK");
                return;
            }

            EditorUtil.EnsureFolder(ControllerFolder);
            string controllerPath = $"{ControllerFolder}/AC_DeadPose.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorState pose = controller.layers[0].stateMachine.AddState("Pose");
            pose.motion = deathClip;

            GameObject prefab = SaveCharacterPrefab(model, "AdrianCross_Body", controller, go =>
            {
                go.AddComponent<PoseFreezer>(); // holds the last frame of the death animation
            });
            AssignToProfile((p, pf) => p.adrianBody = pf, prefab);
        }

        // ------------------------------------------------------------------ NPCs

        private static void SetUpNpc(string role, System.Action<HQDressingProfile, GameObject> assign)
        {
            GameObject model = SelectedModel();
            if (model == null) return;
            PrepareMixamo();

            EditorUtil.EnsureFolder(ControllerFolder);
            string controllerPath = $"{ControllerFolder}/AC_NPC_Idle.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                AnimatorState idle = controller.layers[0].stateMachine.AddState("Idle");
                idle.motion = FindClip("idle");
            }

            GameObject prefab = SaveCharacterPrefab(model, role, controller, null);
            AssignToProfile(assign, prefab);
        }

        private static GameObject SaveCharacterPrefab(GameObject model, string name, RuntimeAnimatorController controller,
                                                      System.Action<GameObject> extra)
        {
            EditorUtil.EnsureFolder(PrefabFolder);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            Animator animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            extra?.Invoke(instance);

            string path = $"{PrefabFolder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            Debug.Log("CYBERTRACE: saved character prefab " + path);
            return prefab;
        }

        private static void AssignToProfile(System.Action<HQDressingProfile, GameObject> assign, GameObject prefab)
        {
            HQDressingProfile profile = HeadquartersBuilder.GetOrCreateProfile();
            assign(profile, prefab);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            if (GameObject.Find("Dressing") != null)
            {
                HeadquartersBuilder.ApplyDressing(profile);
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            Debug.Log("CYBERTRACE: added to HQ_Dressing profile" +
                      (GameObject.Find("Dressing") != null ? " and placed in the scene. Save the scene." : "."));
        }

        // ------------------------------------------------------------------ Helpers

        private static AnimatorController BuildLocomotionController(string name)
        {
            AnimationClip idle = FindClip("idle");
            AnimationClip walk = FindClip("walk");
            AnimationClip run = FindClip("run");
            AnimationClip interact = FindClip("pick", "interact", "button", "reach");
            if (idle == null || walk == null || run == null)
                Debug.LogWarning("CYBERTRACE: missing Idle/Walking/Running in " + MixamoFolder + ". The character will T-pose until they are added.");

            EditorUtil.EnsureFolder(ControllerFolder);
            string path = $"{ControllerFolder}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Interact", AnimatorControllerParameterType.Trigger);

            // Blend tree: Speed 0 = idle, 2.5 = walk, 5 = run (matches PlayerMovement speeds)
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            if (idle != null) tree.AddChild(idle, 0f);
            if (walk != null) tree.AddChild(walk, 2.5f);
            if (run != null) tree.AddChild(run, 5f);

            if (interact != null)
            {
                AnimatorStateMachine sm = controller.layers[0].stateMachine;
                AnimatorState interactState = sm.AddState("Interact");
                interactState.motion = interact;
                AnimatorStateTransition toInteract = sm.AddAnyStateTransition(interactState);
                toInteract.AddCondition(AnimatorConditionMode.If, 0f, "Interact");
                toInteract.duration = 0.15f;
                AnimatorStateTransition back = interactState.AddTransition(locomotion);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.2f;
            }
            return controller;
        }

        /// <summary>Finds the first animation clip in the Mixamo folder whose FILE name contains any keyword.</summary>
        private static AnimationClip FindClip(params string[] keywords)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLower();
                if (!keywords.Any(k => file.Contains(k))) continue;
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                if (clip != null) return clip;
            }
            return null;
        }

        private static GameObject SelectedModel()
        {
            GameObject selected = Selection.activeObject as GameObject;
            string path = selected != null ? AssetDatabase.GetAssetPath(selected) : "";
            if (string.IsNullOrEmpty(path))
            {
                EditorUtility.DisplayDialog("CYBERTRACE", "Select the character's model (FBX) in the Project window first.", "OK");
                return null;
            }

            if (AssetImporter.GetAtPath(path) is ModelImporter importer && importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
                selected = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                // Another import script (e.g. a FixRocketboxMaxImport that sets Generic) can switch it back.
                if (AssetImporter.GetAtPath(path) is ModelImporter after && after.animationType != ModelImporterAnimationType.Human)
                {
                    EditorUtility.DisplayDialog("CYBERTRACE",
                        "This model is still imported as Generic, so Mixamo animations can't play on it.\n\n" +
                        "An import script in your project is forcing Generic (check FixRocketboxMaxImport.cs: " +
                        "animationType should be ModelImporterAnimationType.Human). Fix it, then run this menu again.", "OK");
                    return null;
                }
            }
            return selected;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
