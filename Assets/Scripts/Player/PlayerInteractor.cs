using UnityEngine;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.UI;

namespace Cybertrace.Player
{
    /// <summary>
    /// Every frame, casts a ray from the camera's centre. If it hits an Interactable
    /// within reach, shows "E Inspect ..." and calls Interact() when E is pressed.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [Tooltip("How far from the player's eyes things can be used (metres).")]
        [SerializeField] private float reach = 2.2f;
        [SerializeField] private float eyeHeight = 1.65f;
        [SerializeField] private LayerMask interactionLayers = Physics.DefaultRaycastLayers;

        public Interactable Current { get; private set; }

        private void Update()
        {
            Current = UIFocus.IsAnyOpen ? null : FindTarget();

            if (InteractionPromptUI.Instance != null)
                InteractionPromptUI.Instance.Show(Current != null ? Current.PromptText : null);

            // Skip the frame a menu just closed, so the same E press doesn't instantly re-open it.
            if (Current != null && input.InteractPressedThisFrame && UIFocus.LastChangedFrame != Time.frameCount)
                Current.Interact(this);
        }

        private Interactable FindTarget()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;

            Vector3 eyes = transform.position + Vector3.up * eyeHeight;
            // In third person the camera is behind the player, so allow for that extra distance.
            float maxDistance = reach + Vector3.Distance(cam.transform.position, eyes);
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);

            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactionLayers, QueryTriggerInteraction.Collide))
                return null;
            if (Vector3.Distance(eyes, hit.point) > reach) return null;

            Interactable target = hit.collider.GetComponentInParent<Interactable>();
            return target != null && target.CanInteract ? target : null;
        }
    }
}
