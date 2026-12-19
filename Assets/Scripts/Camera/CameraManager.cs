using System;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using Cybertrace.Controls;

namespace Cybertrace.Cameras
{
    public enum ViewMode { FirstPerson, ThirdPerson }

    /// <summary>
    /// Switches between the first-person and third-person cameras.
    /// It turns one Cinemachine camera on and the other off; the Cinemachine Brain
    /// on the Main Camera then blends smoothly between them.
    /// Later, story events (the ambush, the final scene) will call SetView().
    /// </summary>
    public class CameraManager : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera firstPersonCamera;
        [SerializeField] private CinemachineCamera thirdPersonCamera;
        [SerializeField] private PlayerInputHandler input;
        [Tooltip("The player's visible body. Hidden in first person (shadow stays) so it doesn't block the view.")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private ViewMode startView = ViewMode.FirstPerson;
        [Tooltip("Lets the V key switch views. For testing; the story switches automatically.")]
        [SerializeField] private bool allowTestSwitchKey = true;

        public ViewMode CurrentView { get; private set; }

        /// <summary>Other scripts can listen to this to react to view changes.</summary>
        public event Action<ViewMode> ViewChanged;

        private void Awake()
        {
            SetView(startView);
        }

        private void Update()
        {
            if (allowTestSwitchKey && input != null && input.SwitchViewPressedThisFrame)
            {
                SetView(CurrentView == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson);
            }
        }

        public void SetView(ViewMode mode)
        {
            CurrentView = mode;
            bool firstPerson = mode == ViewMode.FirstPerson;

            firstPersonCamera.enabled = firstPerson;
            thirdPersonCamera.enabled = !firstPerson;

            foreach (Renderer r in bodyRenderers)
            {
                if (r != null) r.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }

            ViewChanged?.Invoke(mode);
        }
    }
}
