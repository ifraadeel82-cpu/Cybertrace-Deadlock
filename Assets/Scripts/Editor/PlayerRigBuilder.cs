using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;
using Cybertrace.Cameras;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.Player;
using Cybertrace.UI;

namespace Cybertrace.EditorTools
{
    /// <summary>Everything the builders need to know about the player they just created.</summary>
    public class PlayerRig
    {
        public GameObject Root;
        public Transform CameraTarget;
        public Transform Body;
        public PlayerInputHandler Input;
        public PlayerLook Look;
        public PlayerMovement Movement;
        public CameraManager CameraManager;
        public CinemachineCamera FirstPersonCamera;
        public CinemachineCamera ThirdPersonCamera;
        public Camera MainCamera;
    }

    /// <summary>
    /// Creates the player (same setup as Step 0), the Main Camera with Cinemachine Brain,
    /// both Cinemachine cameras, and the pause menu. Shared by every scene builder.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public static PlayerRig Create(Vector3 position, float yaw)
        {
            var rig = new PlayerRig();

            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.layer = 2; // "Ignore Raycast": the interaction ray and camera checks pass through the player
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            rig.Root = player;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            // Temporary body until "CYBERTRACE > Set Up Alex Character" swaps in the real model.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body (temporary - replaced by Alex)";
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = EditorUtil.Lit("Temp_Body", new Color(0.7f, 0.72f, 0.78f));
            rig.Body = body.transform;

            GameObject cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(player.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            rig.CameraTarget = cameraTarget.transform;

            rig.Input = player.AddComponent<PlayerInputHandler>();
            rig.Look = player.AddComponent<PlayerLook>();
            rig.CameraManager = player.AddComponent<CameraManager>();
            rig.Movement = player.AddComponent<PlayerMovement>();
            PlayerControlGate gate = player.AddComponent<PlayerControlGate>();
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            PlayerAnimator animator = player.AddComponent<PlayerAnimator>();
            player.AddComponent<Health>();                        // used in fights (Chapter 3)
            PlayerCombat combat = player.AddComponent<PlayerCombat>(); // inactive until a story script starts a fight

            // Main Camera + Brain
            GameObject mainCamera = new GameObject("Main Camera");
            mainCamera.tag = "MainCamera";
            rig.MainCamera = mainCamera.AddComponent<Camera>();
            mainCamera.AddComponent<AudioListener>();
            CinemachineBrain brain = mainCamera.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);

            // First-person camera: sits at the eyes, looks where CameraTarget looks.
            CinemachineCamera fpCam = new GameObject("FP_Camera").AddComponent<CinemachineCamera>();
            fpCam.Follow = cameraTarget.transform;
            fpCam.gameObject.AddComponent<CinemachineHardLockToTarget>();
            fpCam.gameObject.AddComponent<CinemachineRotateWithFollowTarget>();
            LensSettings fpLens = fpCam.Lens;
            fpLens.FieldOfView = 62f;
            fpLens.NearClipPlane = 0.05f;
            fpLens.FarClipPlane = 400f;
            fpCam.Lens = fpLens;
            rig.FirstPersonCamera = fpCam;

            // Third-person camera: over the shoulder, moves in front of walls.
            CinemachineCamera tpCam = new GameObject("TP_Camera").AddComponent<CinemachineCamera>();
            tpCam.Follow = cameraTarget.transform;
            CinemachineThirdPersonFollow follow = tpCam.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.45f, 0.05f, 0f);
            follow.VerticalArmLength = 0.25f;
            follow.CameraSide = 1f;
            follow.CameraDistance = 2.6f;
            follow.Damping = new Vector3(0.05f, 0.15f, 0.15f); // light lag only: feels responsive
            CinemachineThirdPersonFollow.ObstacleSettings obstacles = follow.AvoidObstacles;
            obstacles.Enabled = true;
            obstacles.CollisionFilter = LayerMask.GetMask("Default");
            obstacles.IgnoreTag = "Player";
            obstacles.CameraRadius = 0.2f;
            follow.AvoidObstacles = obstacles;
            LensSettings tpLens = tpCam.Lens;
            tpLens.FieldOfView = 50f;
            tpLens.NearClipPlane = 0.1f;
            tpLens.FarClipPlane = 400f;
            tpCam.Lens = tpLens;
            rig.ThirdPersonCamera = tpCam;

            // Wire references
            EditorUtil.SetRef(rig.Look, "input", rig.Input);
            EditorUtil.SetRef(rig.Look, "cameraTarget", cameraTarget.transform);
            EditorUtil.SetRef(rig.CameraManager, "firstPersonCamera", fpCam);
            EditorUtil.SetRef(rig.CameraManager, "thirdPersonCamera", tpCam);
            EditorUtil.SetRef(rig.CameraManager, "input", rig.Input);
            EditorUtil.SetRefArray(rig.CameraManager, "bodyRenderers", new Object[] { body.GetComponent<Renderer>() });
            EditorUtil.SetRef(rig.Movement, "input", rig.Input);
            EditorUtil.SetRef(rig.Movement, "look", rig.Look);
            EditorUtil.SetRef(rig.Movement, "cameraManager", rig.CameraManager);
            EditorUtil.SetRef(gate, "input", rig.Input);
            EditorUtil.SetRef(interactor, "input", rig.Input);
            EditorUtil.SetRef(animator, "movement", rig.Movement);
            EditorUtil.SetRef(combat, "input", rig.Input);
            EditorUtil.SetRef(combat, "movement", rig.Movement);
            EditorUtil.SetRef(combat, "playerAnimator", animator);

            CreatePauseMenu(rig.Input);
            return rig;
        }

        private static void CreatePauseMenu(PlayerInputHandler input)
        {
            GameObject canvasGO = new GameObject("Pause_Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            Image panel = UIFactory.CreatePanel("PausePanel", canvasGO.transform, new Color(0.02f, 0.04f, 0.08f, 0.85f));
            UIFactory.Stretch(panel.rectTransform);

            Text title = UIFactory.CreateText("Title", panel.transform, "PAUSED", 64, TextAnchor.MiddleCenter, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(600f, 100f), new Vector2(0f, 150f));

            Button resume = UIFactory.CreateButton("ResumeButton", panel.transform, "Resume", 32, UITheme.TealDim, UITheme.Text);
            UIFactory.Place((RectTransform)resume.transform, new Vector2(0.5f, 0.5f), new Vector2(340f, 70f), new Vector2(0f, 20f));
            Button quit = UIFactory.CreateButton("QuitButton", panel.transform, "Quit", 32, UITheme.NavyLight, UITheme.Text);
            UIFactory.Place((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(340f, 70f), new Vector2(0f, -80f));

            PauseMenu pauseMenu = canvasGO.AddComponent<PauseMenu>();
            EditorUtil.SetRef(pauseMenu, "input", input);
            EditorUtil.SetRef(pauseMenu, "pausePanel", panel.gameObject);
            UnityEventTools.AddPersistentListener(resume.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(quit.onClick, pauseMenu.QuitGame);
        }
    }
}
