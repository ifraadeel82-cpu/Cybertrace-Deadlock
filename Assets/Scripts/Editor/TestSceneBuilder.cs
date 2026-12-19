using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Unity.Cinemachine;
using Cybertrace.Controls;
using Cybertrace.Cameras;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Adds a "CYBERTRACE" menu to the Unity menu bar.
    ///  - Create Folder Structure: makes the project's folders.
    ///  - Build Test Scene: builds a test room with the player, both cameras and the pause menu,
    ///    and connects every Inspector reference automatically (using SerializedObject).
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Shared/TestScene.unity";
        private const string MaterialFolder = "Assets/Art/Materials/Test";

        private static readonly string[] Folders =
        {
            "Assets/Art/Characters", "Assets/Art/Environments", "Assets/Art/Materials", "Assets/Art/Textures",
            "Assets/Audio/Music", "Assets/Audio/SFX",
            "Assets/Animations",
            "Assets/Prefabs/Characters", "Assets/Prefabs/Enemies", "Assets/Prefabs/Environment", "Assets/Prefabs/UI",
            "Assets/Scenes/MainMenu", "Assets/Scenes/Levels", "Assets/Scenes/Shared",
            "Assets/Scripts/Core", "Assets/Scripts/Player", "Assets/Scripts/Camera", "Assets/Scripts/AI",
            "Assets/Scripts/Gameplay", "Assets/Scripts/UI", "Assets/Scripts/Input", "Assets/Scripts/Managers",
            "Assets/Scripts/Editor",
            "Assets/Data/Evidence", "Assets/Data/Dialogue",
            "Assets/Settings",
        };

        [MenuItem("CYBERTRACE/Create Folder Structure")]
        public static void CreateFolderStructure()
        {
            foreach (string folder in Folders) EnsureFolder(folder);
            AssetDatabase.Refresh();
            Debug.Log("CYBERTRACE: folder structure ready.");
        }

        [MenuItem("CYBERTRACE/Build Test Scene")]
        public static void BuildTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateFolderStructure();
            EnsureFolder(MaterialFolder);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateEnvironment();

            // ---------- Player ----------
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -12f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body (placeholder for Alex)";
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = GetMaterial("Player", new Color(0.85f, 0.85f, 0.9f));

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor (shows facing direction)";
            visor.transform.SetParent(body.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.55f, 0.4f);
            visor.transform.localScale = new Vector3(0.7f, 0.15f, 0.3f);
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.GetComponent<Renderer>().sharedMaterial = GetMaterial("Accent", new Color(0f, 0.85f, 1f));

            GameObject cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(player.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            PlayerInputHandler input = player.AddComponent<PlayerInputHandler>();
            PlayerLook look = player.AddComponent<PlayerLook>();
            CameraManager cameraManager = player.AddComponent<CameraManager>();
            PlayerMovement movement = player.AddComponent<PlayerMovement>();

            // ---------- Cameras ----------
            GameObject mainCamera = new GameObject("Main Camera");
            mainCamera.tag = "MainCamera";
            mainCamera.AddComponent<Camera>();
            mainCamera.AddComponent<AudioListener>();
            CinemachineBrain brain = mainCamera.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);

            CinemachineCamera fpCam = new GameObject("FP_Camera").AddComponent<CinemachineCamera>();
            fpCam.Follow = cameraTarget.transform;
            fpCam.gameObject.AddComponent<CinemachineHardLockToTarget>();      // camera sits exactly at the eyes
            fpCam.gameObject.AddComponent<CinemachineRotateWithFollowTarget>(); // and looks where CameraTarget looks
            LensSettings fpLens = fpCam.Lens;
            fpLens.FieldOfView = 65f;
            fpLens.NearClipPlane = 0.05f; // small, so nearby objects (desk, terminal) aren't cut off
            fpLens.FarClipPlane = 500f;
            fpCam.Lens = fpLens;

            CinemachineCamera tpCam = new GameObject("TP_Camera").AddComponent<CinemachineCamera>();
            tpCam.Follow = cameraTarget.transform;
            CinemachineThirdPersonFollow tpFollow = tpCam.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            tpFollow.ShoulderOffset = new Vector3(0.5f, 0.1f, 0f);
            tpFollow.VerticalArmLength = 0.3f;
            tpFollow.CameraSide = 1f;
            tpFollow.CameraDistance = 3f;
            tpFollow.Damping = new Vector3(0.1f, 0.3f, 0.3f);
            CinemachineThirdPersonFollow.ObstacleSettings obstacles = tpFollow.AvoidObstacles;
            obstacles.Enabled = true;                          // camera moves in front of walls
            obstacles.CollisionFilter = LayerMask.GetMask("Default");
            obstacles.IgnoreTag = "Player";                    // ...but not in front of the player
            obstacles.CameraRadius = 0.2f;
            tpFollow.AvoidObstacles = obstacles;
            LensSettings tpLens = tpCam.Lens;
            tpLens.FieldOfView = 55f;
            tpLens.NearClipPlane = 0.1f;
            tpLens.FarClipPlane = 500f;
            tpCam.Lens = tpLens;

            // ---------- UI ----------
            PauseMenu pauseMenu = CreateUI(out GameObject pausePanel, out Button resumeButton, out Button quitButton);

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            // ---------- Connect Inspector references ----------
            SetRef(look, "input", input);
            SetRef(look, "cameraTarget", cameraTarget.transform);

            SetRef(cameraManager, "firstPersonCamera", fpCam);
            SetRef(cameraManager, "thirdPersonCamera", tpCam);
            SetRef(cameraManager, "input", input);
            SetRefArray(cameraManager, "bodyRenderers",
                        new Object[] { body.GetComponent<Renderer>(), visor.GetComponent<Renderer>() });

            SetRef(movement, "input", input);
            SetRef(movement, "look", look);
            SetRef(movement, "cameraManager", cameraManager);

            SetRef(pauseMenu, "input", input);
            SetRef(pauseMenu, "pausePanel", pausePanel);
            UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(quitButton.onClick, pauseMenu.QuitGame);

            // ---------- Save ----------
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AddSceneToBuildSettings(ScenePath);
            Debug.Log("CYBERTRACE: Test scene built and saved to " + ScenePath + ". Press Play to test.");
        }

        // =====================================================================
        // Helpers
        // =====================================================================

        private static void CreateLight()
        {
            GameObject lightGO = new GameObject("Directional Light");
            Light light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateEnvironment()
        {
            Transform root = new GameObject("Environment (test)").transform;
            Material floor = GetMaterial("Floor", new Color(0.25f, 0.27f, 0.3f));
            Material wall = GetMaterial("Wall", new Color(0.45f, 0.5f, 0.58f));
            Material prop = GetMaterial("Prop", new Color(0.15f, 0.55f, 0.7f));

            Block(root, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 40f), floor);

            // Outer walls
            Block(root, "Wall_N", new Vector3(0f, 1.5f, 20f), new Vector3(40f, 3f, 0.5f), wall);
            Block(root, "Wall_S", new Vector3(0f, 1.5f, -20f), new Vector3(40f, 3f, 0.5f), wall);
            Block(root, "Wall_E", new Vector3(20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wall);
            Block(root, "Wall_W", new Vector3(-20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wall);

            // Jump test: low box (reachable) and high box (not reachable)
            Block(root, "JumpBox_Low (0.7m)", new Vector3(-4f, 0.35f, -6f), new Vector3(2f, 0.7f, 2f), prop);
            Block(root, "JumpBox_High (2m)", new Vector3(-8f, 1f, -6f), new Vector3(2f, 2f, 2f), prop);

            // Ramp
            GameObject ramp = Block(root, "Ramp", new Vector3(5f, 0.6f, -4f), new Vector3(2.5f, 0.2f, 6f), prop);
            ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);

            // Narrow corridor: tests the third-person camera moving in front of walls
            Block(root, "Corridor_L", new Vector3(-0.9f, 1.5f, 6f), new Vector3(0.3f, 3f, 8f), wall);
            Block(root, "Corridor_R", new Vector3(0.9f, 1.5f, 6f), new Vector3(0.3f, 3f, 8f), wall);

            // Desk-sized block, for checking first-person scale and near clipping
            Block(root, "Desk (scale check)", new Vector3(4f, 0.4f, -12f), new Vector3(1.8f, 0.8f, 0.9f), prop);
        }

        private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = position;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return cube;
        }

        private static PauseMenu CreateUI(out GameObject pausePanel, out Button resumeButton, out Button quitButton)
        {
            GameObject canvasGO = new GameObject("UI_Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; // same layout on PC and phones
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Crosshair (centre dot)
            RectTransform crosshair = NewRect("Crosshair", canvasGO.transform);
            crosshair.anchorMin = crosshair.anchorMax = new Vector2(0.5f, 0.5f);
            crosshair.sizeDelta = new Vector2(6f, 6f);
            crosshair.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.8f);

            // Controls hint
            Text hint = NewText("ControlsHint", canvasGO.transform,
                "WASD move   Shift run   Space jump   V switch view (test)   Esc pause", 22, TextAnchor.LowerLeft);
            RectTransform hintRect = hint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(0f, 0f);
            hintRect.anchoredPosition = new Vector2(24f, 16f);
            hintRect.sizeDelta = new Vector2(-48f, 40f);

            // Pause panel
            RectTransform panel = NewRect("PausePanel", canvasGO.transform);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0f, 0.02f, 0.05f, 0.8f);
            pausePanel = panel.gameObject;

            Text title = NewText("Title", panel, "PAUSED", 64, TextAnchor.MiddleCenter);
            title.color = new Color(0f, 0.85f, 1f);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.sizeDelta = new Vector2(600f, 100f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 140f);

            resumeButton = NewButton("ResumeButton", panel, "Resume", new Vector2(0f, 10f));
            quitButton = NewButton("QuitButton", panel, "Quit", new Vector2(-0f, -90f));

            return canvasGO.AddComponent<PauseMenu>();
        }

        private static Button NewButton(string name, Transform parent, string label, Vector2 position)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320f, 70f);
            rect.anchoredPosition = position;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.1f, 0.2f, 0.28f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            Text text = NewText("Label", rect, label, 32, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Text NewText(string name, Transform parent, string content, int size, TextAnchor alignment)
        {
            Text text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/M_Test_" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Sets a private [SerializeField] reference, the same as dragging it in the Inspector.</summary>
        private static void SetRef(Object target, string fieldName, Object value)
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

        private static void SetRefArray(Object target, string fieldName, Object[] values)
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folderName = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
