using System.Collections.Generic;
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
        internal const string ControllerFolder = "Assets/Animations/Controllers";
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
                bool loop = file.Contains("idle") || file.Contains("walk") || file.Contains("run") || file.Contains("talk") || file.Contains("typing") || file.Contains("sitting") || file.Contains("drink") || file.Contains("block") ||
                            file.Contains("thinking") || file.Contains("weight shift") || file.Contains("bored") || file.Contains("looking around");

                // Walk/run: XZ NOT baked into the pose. With root motion off, Unity then drops the forward motion and the
                // body stays centred. Baking it (as before) made a non-"In Place" Mixamo walk drift forward and snap back
                // every step cycle: the jitter seen on Marcus. Idles keep XZ baked (feet stay planted).
                bool moving = file.Contains("walk") || file.Contains("run");
                bool bakeXZ = loop && !moving;
                if (importer.animationType == ModelImporterAnimationType.Human && AlreadyPrepared(importer, loop, bakeXZ)) continue;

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
                    clip.lockRootPositionXZ = bakeXZ;
                    clip.keepOriginalPositionXZ = false;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"CYBERTRACE: prepared {count} Mixamo animation file(s) in {MixamoFolder}.");
        }

        private static bool AlreadyPrepared(ModelImporter importer, bool loop, bool bakeXZ)
        {
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) return false;
            foreach (ModelImporterClipAnimation c in clips)
                if (c.loopTime != loop || c.lockRootPositionXZ != bakeXZ || !c.lockRootRotation || !c.lockRootHeightY || c.keepOriginalPositionXZ)
                    return false;
            return true;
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

            AttachAlex(player, model);

            // Remember the model so other scenes (ServerRoom...) get Alex automatically.
            HQDressingProfile profile = HeadquartersBuilder.GetOrCreateProfile();
            profile.alexModel = model;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log("CYBERTRACE: Alex is set up. Press Play and press V to see him in third person. Save the scene.");
        }

        /// <summary>Puts the Alex model on a Player (replacing the capsule) with the locomotion + combat Animator.</summary>
        public static void AttachAlex(GameObject player, GameObject model)
        {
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
        }

        [MenuItem("CYBERTRACE/Characters/7. Set Up Attacker (Chapter 3) From Selected Model", priority = 46)]
        public static void SetUpAttacker()
        {
            GameObject model = SelectedModel();
            if (model == null) return;
            PrepareMixamo();
            AnimatorController controller = BuildFighterController();
            GameObject prefab = SaveCharacterPrefab(model, "Attacker", controller, null);

            HQDressingProfile profile = HeadquartersBuilder.GetOrCreateProfile();
            profile.attacker = prefab;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            if (GameObject.Find("Enemy_Attacker") != null) ServerRoomBuilder.ApplyCharacters(profile);
            Debug.Log("CYBERTRACE: attacker prefab saved and added to the HQ_Dressing profile.");
        }

        [MenuItem("CYBERTRACE/Characters/3. Set Up Receptionist From Selected Model", priority = 42)]
        public static void SetUpReceptionist() => SetUpNpc("Receptionist", (p, prefab) => p.receptionist = prefab);

        [MenuItem("CYBERTRACE/Characters/4. Set Up Security Guard From Selected Model", priority = 43)]
        public static void SetUpGuard() => SetUpNpc("SecurityGuard", (p, prefab) => p.securityGuard = prefab);

        [MenuItem("CYBERTRACE/Characters/6. Set Up Ethan Cole From Selected Model", priority = 45)]
        public static void SetUpEthan() => SetUpNpc("EthanCole", (p, prefab) => p.ethan = prefab);

        [MenuItem("CYBERTRACE/Characters/8. Set Up Victoria Hayes (Chapter 4) From Selected Model", priority = 47)]
        public static void SetUpVictoria() => SetUpNpc("VictoriaHayes", (p, prefab) => p.victoria = prefab);

        [MenuItem("CYBERTRACE/Characters/9. Set Up Olivia Park (Chapter 4) From Selected Model", priority = 48)]
        public static void SetUpOlivia() => SetUpNpc("OliviaPark", (p, prefab) => p.olivia = prefab);

        [MenuItem("CYBERTRACE/Characters/10. Set Up Marcus Reed (Chapter 4) From Selected Model", priority = 49)]
        public static void SetUpMarcus() => SetUpNpc("MarcusReed", (p, prefab) => p.marcus = prefab);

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
            AnimatorController controller = FreshController(controllerPath); // kept, not deleted: scenes keep their link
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

            AnimatorController controller = RefreshNpcIdleController();

            GameObject prefab = SaveCharacterPrefab(model, role, controller, null);
            AssignToProfile(assign, prefab);
        }

        /// <summary>
        /// The standing controller every story NPC shares (AC_NPC_Idle). Always has "Idle". Adds, when the Mixamo
        /// files are there: "Talking" (Talking.fbx, played while that person speaks) and "IdleVar1..n" (any other
        /// standing idle such as Weight Shift, Thinking, Bored, Breathing Idle, Looking Around, Idle 2...), which
        /// NpcLife plays now and then so people shift their weight instead of standing like statues.
        /// Updated in place, so every NPC prefab that uses it picks up the new clips without being re-made.
        /// </summary>
        internal static AnimatorController RefreshNpcIdleController()
        {
            EditorUtil.EnsureFolder(ControllerFolder);
            string path = $"{ControllerFolder}/AC_NPC_Idle.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimationClip idleClip = FindClip("idle");
            AnimatorState idle = null;
            foreach (ChildAnimatorState c in sm.states.ToArray())
            {
                if (c.state.name == "Idle") idle = c.state;
                else if (c.state.name == "Talking" || c.state.name.StartsWith("IdleVar")) sm.RemoveState(c.state);
            }
            if (idle == null) idle = sm.AddState("Idle");
            if (idleClip != null) idle.motion = idleClip;
            sm.defaultState = idle;

            AnimationClip talking = FindStandingTalk();
            if (talking != null) sm.AddState("Talking").motion = talking;

            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
            {
                string file = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)).ToLower();
                if (!IsStandingIdle(file)) continue;
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid))
                    .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                if (clip == null || clip == idleClip) continue;
                sm.AddState("IdleVar" + (++n)).motion = clip;
            }

            // Turning with small steps (NpcLife): the walk clip, slowed down, while the body comes round.
            foreach (ChildAnimatorState c in sm.states.ToArray()) if (c.state.name == "TurnStep") sm.RemoveState(c.state);
            AnimationClip walk = FindClip("walking", "walk");
            if (walk != null)
            {
                AnimatorState step = sm.AddState("TurnStep");
                step.motion = walk;
                step.speed = 0.55f;
            }
            EnableFootIK(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"CYBERTRACE: AC_NPC_Idle ready. Idle: {(idleClip != null ? idleClip.name : "MISSING (Idle.fbx)")}, " +
                      $"Talking: {(talking != null ? talking.name : "none (optional Talking.fbx)")}, extra idles: {n}");
            return controller;
        }

        internal static GameObject SaveCharacterPrefab(GameObject model, string name, RuntimeAnimatorController controller,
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

            if (HeadquartersBuilder.HeadquartersIsOpen())
            {
                HeadquartersBuilder.ApplyDressing(profile);
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            Debug.Log("CYBERTRACE: added to HQ_Dressing profile" +
                      (HeadquartersBuilder.HeadquartersIsOpen() ? " and placed in the scene. Save the scene." : "."));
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
            // Cleared and refilled, NOT deleted and re-created: every scene (Headquarters, ServerRoom, AILab) links to this
            // file. Deleting it gave it a new ID, so applying one scene broke Alex in the others (stuck in his model pose).
            AnimatorController controller = FreshController(path);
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

            AddCombatStates(controller, locomotion);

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

            // Chapter 4 interrogation: Alex sits at the table opposite Marcus (SeatedMeeting sets "Seated").
            // A still sitting clip; without one, the typing clip slowed right down (hands resting on the table).
            AnimationClip sitting = FindSittingIdle();
            float sitSpeed = 1f;
            if (sitting == null) { sitting = FindClip("typing"); sitSpeed = 0.12f; }
            if (sitting != null)
            {
                controller.AddParameter("Seated", AnimatorControllerParameterType.Bool);
                AnimatorStateMachine sm = controller.layers[0].stateMachine;
                AnimatorState seated = sm.AddState("Seated");
                seated.motion = sitting;
                seated.speed = sitSpeed;
                AnimatorStateTransition sitDown = sm.AddAnyStateTransition(seated);
                sitDown.AddCondition(AnimatorConditionMode.If, 0f, "Seated");
                sitDown.canTransitionToSelf = false;
                sitDown.duration = 0.25f;
                AnimatorStateTransition standUp = seated.AddTransition(locomotion);
                standUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "Seated");
                standUp.duration = 0.25f;
            }
            EnableIKPass(controller);
            return controller;
        }

        /// <summary>
        /// Turns on "IK Pass" on the base layer, so scripts can pose hands/head in OnAnimatorIK
        /// (Chapter 5: AimPose raises Alex's arms with the pistol). Costs nothing when no script uses IK.
        /// </summary>
        internal static void EnableIKPass(AnimatorController controller)
        {
            if (controller == null) return;
            EnableFootIK(controller);
            AnimatorControllerLayer[] layers = controller.layers;
            if (layers.Length == 0 || layers[0].iKPass) return;
            layers[0].iKPass = true;
            controller.layers = layers; // layers is a copy: assign it back to save the change
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// "Foot IK" on every state: Mixamo clips are made for a different body than the Rocketbox people, and without it
        /// the retargeted legs come out tilted / splayed. With it, Unity puts the feet where the clip's feet were.
        /// </summary>
        internal static void EnableFootIK(AnimatorController controller)
        {
            if (controller == null || controller.layers.Length == 0) return;
            foreach (ChildAnimatorState c in controller.layers[0].stateMachine.states) c.state.iKOnFeet = true;
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// Combat animations (if the Mixamo files exist): Punch / Dodge / Hit triggers, Block and KnockedOut bools.
        /// Any State transitions, so they can start from idle, walk or run.
        /// </summary>
        private static void AddCombatStates(AnimatorController controller, AnimatorState returnTo)
        {
            AnimationClip punch = FindClip("punch");
            AnimationClip dodge = FindClip("dodge");
            AnimationClip hit = FindClip("hitreaction", "head hit", "hit");
            AnimationClip block = FindClip("block");
            AnimationClip knockedOut = FindClip("knocked");
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            foreach (string trigger in new[] { "Punch", "Dodge", "Hit" })
                if (!controller.parameters.Any(p => p.name == trigger)) controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            foreach (string flag in new[] { "Block", "KnockedOut" })
                if (!controller.parameters.Any(p => p.name == flag)) controller.AddParameter(flag, AnimatorControllerParameterType.Bool);

            OneShot(sm, "Punch", punch, "Punch", returnTo, 0.1f);
            OneShot(sm, "Dodge", dodge, "Dodge", returnTo, 0.05f);
            OneShot(sm, "Hit", hit, "Hit", returnTo, 0.05f);
            Held(sm, "Block", block, "Block", returnTo);
            Held(sm, "KnockedOut", knockedOut, "KnockedOut", returnTo);
        }

        /// <summary>Any State --trigger--> state --(clip ends)--> returnTo.</summary>
        private static void OneShot(AnimatorStateMachine sm, string name, AnimationClip clip, string trigger, AnimatorState returnTo, float blend)
        {
            if (clip == null) return;
            AnimatorState state = sm.AddState(name);
            state.motion = clip;
            AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.duration = blend;
            enter.canTransitionToSelf = false;
            AnimatorStateTransition back = state.AddTransition(returnTo);
            back.hasExitTime = true;
            back.exitTime = 0.85f;
            back.duration = 0.15f;
        }

        /// <summary>Any State --bool true--> state, stays until the bool is false.</summary>
        private static void Held(AnimatorStateMachine sm, string name, AnimationClip clip, string flag, AnimatorState returnTo)
        {
            if (clip == null) return;
            AnimatorState state = sm.AddState(name);
            state.motion = clip;
            AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, flag);
            enter.duration = 0.12f;
            enter.canTransitionToSelf = false;
            AnimatorStateTransition back = state.AddTransition(returnTo);
            back.AddCondition(AnimatorConditionMode.IfNot, 0f, flag);
            back.duration = 0.2f;
        }

        /// <summary>
        /// The attacker: fight-idle/walk blend on Speed, plus the same combat states.
        /// calmIdle (Marcus, Chapter 5): he stands with the normal Idle while talking or walking, and only raises his fists
        /// ("Guard" bool, set by EnemyAI while fighting). The boxing stance is turned sideways, which looked wrong in the
        /// conversation and at the purge console.
        /// </summary>
        internal static AnimatorController BuildFighterController(string name = "AC_Attacker", bool calmIdle = false)
        {
            AnimationClip fightIdle = FindClip("fightidle", "fight idle", "boxing idle");
            AnimationClip idle = FindClip("idle");
            if (fightIdle == null) fightIdle = idle;
            if (idle == null) idle = fightIdle;
            AnimationClip walk = FindClip("walk");

            EditorUtil.EnsureFolder(ControllerFolder);
            string path = $"{ControllerFolder}/{name}.controller";
            AnimatorController controller = FreshController(path); // never deleted: scenes and prefabs keep their link
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Guard", AnimatorControllerParameterType.Bool);

            AnimatorState guard;
            if (calmIdle)
            {
                AnimatorState calm = controller.CreateBlendTreeInController("Calm", out BlendTree calmTree, 0); // default state
                SpeedTree(calmTree, idle, walk);
                guard = controller.CreateBlendTreeInController("Guard", out BlendTree guardTree, 0);
                SpeedTree(guardTree, fightIdle, walk);
                AnimatorStateTransition up = calm.AddTransition(guard);
                up.AddCondition(AnimatorConditionMode.If, 0f, "Guard");
                up.hasExitTime = false;
                up.duration = 0.25f;
                AnimatorStateTransition down = guard.AddTransition(calm);
                down.AddCondition(AnimatorConditionMode.IfNot, 0f, "Guard");
                down.hasExitTime = false;
                down.duration = 0.35f;
            }
            else
            {
                guard = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
                SpeedTree(tree, fightIdle, walk);
            }
            AddCombatStates(controller, guard);
            EnableIKPass(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            if (calmIdle)
                Debug.Log($"CYBERTRACE: {name} built. Idle: {(idle != null ? idle.name : "MISSING")}, Walk: {(walk != null ? walk.name : "MISSING")}, " +
                          $"Fight idle: {(fightIdle != null ? fightIdle.name : "MISSING")}, states: {controller.layers[0].stateMachine.states.Length}.");
            if (FindClip("punch") == null || FindClip("knocked") == null)
                Debug.LogWarning("CYBERTRACE: fight animations missing in " + MixamoFolder + " (Punch, Block, Dodge, HitReaction, KnockedOut, FightIdle).");
            return controller;
        }

        /// <summary>
        /// An empty controller at this path, reusing the existing asset (cleared) instead of deleting it. Deleting and
        /// re-creating it in the same step could leave prefabs pointing at a missing controller (T-pose).
        /// </summary>
        private static AnimatorController FreshController(string path)
        {
            AnimatorController c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null) return AnimatorController.CreateAnimatorControllerAtPath(path);
            c.parameters = new AnimatorControllerParameter[0];
            while (c.layers.Length > 1) c.RemoveLayer(c.layers.Length - 1);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (ChildAnimatorState st in sm.states) sm.RemoveState(st.state);
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub is BlendTree) AssetDatabase.RemoveObjectFromAsset(sub); // old blend trees are separate sub-assets
            EditorUtility.SetDirty(c);
            return c;
        }

        private static void SpeedTree(BlendTree tree, AnimationClip idle, AnimationClip walk)
        {
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            if (idle != null) tree.AddChild(idle, 0f);
            if (walk != null) tree.AddChild(walk, 2.4f);
        }

        /// <summary>Finds the first animation clip in the Mixamo folder whose FILE name contains any keyword.</summary>
        /// <summary>
        /// A standing idle that is safe to mix in (weight shift, thinking, bored, breathing idle...). Anything with
        /// sitting, walking, drinking, typing, fighting or turning in it is NOT: those made people walk, sit down and drink.
        /// </summary>
        internal static bool IsStandingIdle(string file)
        {
            string[] never = { "sit", "seat", "walk", "run", "drink", "typing", "type", "fight", "box", "punch", "kick", "talk", "turn",
                               "stand up", "standing up", "to stand", "dying", "death", "dead", "fall", "jump", "pick", "button", "reach",
                               "dodge", "block", "hit", "knock", "crouch", "aim", "pistol", "gun", "dance", "wave", "clap" };
            foreach (string w in never) if (file.Contains(w)) return false;
            if (file == "idle") return false; // the base idle itself
            return file.Contains("idle") || file.Contains("weight shift") || file.Contains("thinking") || file.Contains("bored") ||
                   file.Contains("looking around");
        }

        /// <summary>
        /// A seated, still "sitting idle" clip, chosen strictly. Clips like Sit To Stand, Sitting Drinking or Stand To Sit
        /// move the whole body (they made Victoria and Marcus stand up, walk and drink in a loop). Null if none.
        /// </summary>
        internal static AnimationClip FindSittingIdle()
        {
            string[] best = { "sitting idle", "sitting", "sit idle", "seated idle", "sitting talking", "sitting thinking" };
            string[] never = { "stand", "to sit", "sit to", "drink", "walk", "typing", "laugh", "clap", "point", "dying", "fall",
                               "rubbing", "cross", "yell", "victory", "disbelief", "angry", "dance", "car", "transition" };
            var candidates = new List<KeyValuePair<string, string>>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLower();
                if (!file.Contains("sit") && !file.Contains("seated")) continue;
                bool bad = false;
                foreach (string w in never) if (file.Contains(w)) bad = true;
                if (!bad) candidates.Add(new KeyValuePair<string, string>(file, path));
            }
            foreach (string want in best)
                foreach (KeyValuePair<string, string> c in candidates)
                    if (c.Key == want || c.Key.StartsWith(want)) return FirstClip(c.Value);
            return candidates.Count > 0 ? FirstClip(candidates[0].Value) : null;
        }

        /// <summary>Standing talking clip (never "Sitting Talking", which would sit a standing person in mid-air).</summary>
        private static AnimationClip FindStandingTalk()
        {
            AnimationClip exact = null, any = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLower();
                if (!file.Contains("talk") || file.Contains("sit") || file.Contains("phone") || file.Contains("walk")) continue;
                if (file == "talking") exact = FirstClip(path);
                else if (any == null) any = FirstClip(path);
            }
            return exact != null ? exact : any;
        }

        private static AnimationClip FirstClip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        /// <summary>The Mixamo files in the project, for the report (helps find a wrong or missing clip quickly).</summary>
        internal static string MixamoFileList()
        {
            var names = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
                names.Add(Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)));
            names.Sort();
            return string.Join(", ", names);
        }

        internal static AnimationClip FindClip(params string[] keywords)
        {
            // Pass 1: exact file name ("idle" finds Idle.fbx, not FightIdle.fbx). Pass 2: name contains the keyword.
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string file = Path.GetFileNameWithoutExtension(path).ToLower();
                    bool match = pass == 0 ? keywords.Any(k => file == k) : keywords.Any(k => file.Contains(k));
                    if (!match) continue;
                    AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                        .OfType<AnimationClip>()
                        .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    if (clip != null) return clip;
                }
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
