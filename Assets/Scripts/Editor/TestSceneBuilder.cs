using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// CYBERTRACE menu: folders and the movement test room (development only, not the real game).
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Shared/TestScene.unity";

        private static readonly string[] Folders =
        {
            "Assets/Art/Characters", "Assets/Art/Environments", "Assets/Art/Materials", "Assets/Art/Textures",
            "Assets/Audio/Music", "Assets/Audio/SFX", "Assets/Audio/Ambience",
            "Assets/Animations/Mixamo",
            "Assets/Prefabs/Characters", "Assets/Prefabs/Environment", "Assets/Prefabs/UI",
            "Assets/Scenes/MainMenu", "Assets/Scenes/Levels", "Assets/Scenes/Shared",
            "Assets/Data/Evidence", "Assets/Data/Dialogue", "Assets/Settings",
        };

        [MenuItem("CYBERTRACE/Create Folder Structure", priority = 0)]
        public static void CreateFolderStructure()
        {
            foreach (string folder in Folders) EditorUtil.EnsureFolder(folder);
            AssetDatabase.Refresh();
            Debug.Log("CYBERTRACE: folder structure ready.");
        }

        [MenuItem("CYBERTRACE/Dev/Build Movement Test Scene")]
        public static void BuildTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateFolderStructure();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Light sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Transform root = new GameObject("Environment (test only)").transform;
            Material floor = EditorUtil.Lit("Test_Floor", new Color(0.25f, 0.27f, 0.3f));
            Material wall = EditorUtil.Lit("Test_Wall", new Color(0.45f, 0.5f, 0.58f));
            Block(root, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 40f), floor);
            Block(root, "Wall_N", new Vector3(0f, 1.5f, 20f), new Vector3(40f, 3f, 0.5f), wall);
            Block(root, "Wall_S", new Vector3(0f, 1.5f, -20f), new Vector3(40f, 3f, 0.5f), wall);
            Block(root, "Wall_E", new Vector3(20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wall);
            Block(root, "Wall_W", new Vector3(-20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wall);
            Block(root, "JumpBox_Low", new Vector3(-4f, 0.35f, -6f), new Vector3(2f, 0.7f, 2f), wall);
            Block(root, "JumpBox_High", new Vector3(-8f, 1f, -6f), new Vector3(2f, 2f, 2f), wall);
            Block(root, "Corridor_L", new Vector3(-0.9f, 1.5f, 6f), new Vector3(0.3f, 3f, 8f), wall);
            Block(root, "Corridor_R", new Vector3(0.9f, 1.5f, 6f), new Vector3(0.3f, 3f, 8f), wall);

            PlayerRigBuilder.Create(new Vector3(0f, 0.05f, -12f), 0f);
            GameplaySystemsInstaller.Install();

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            Debug.Log("CYBERTRACE: movement test scene saved to " + ScenePath);
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = position;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
