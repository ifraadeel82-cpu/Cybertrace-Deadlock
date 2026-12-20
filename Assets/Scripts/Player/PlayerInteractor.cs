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

            // Nearest hit first. Invisible trigger volumes (dark-zone post-processing, music areas) are looked through;
            // a solid wall or object without an Interactable stops the search, so nothing is used through walls.
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, interactionLayers, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue; // the player's own body
                Interactable target = hit.collider.GetComponentInParent<Interactable>();
                if (target == null)
                {
                    if (hit.collider.isTrigger) continue;
                    return null;
                }
                if (Vector3.Distance(eyes, hit.point) > reach) return null;
                return target.CanInteract ? target : null;
            }
            return null;
        }
    }
}
