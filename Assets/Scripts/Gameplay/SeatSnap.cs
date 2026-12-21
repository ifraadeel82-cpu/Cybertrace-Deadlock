using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Keeps a seated person ON their chair. The editor places the body using a measured pose, but each
    /// sitting/typing clip puts the hips in a slightly different spot, so a person could end up floating in
    /// front of the chair. Once the animation is running, this measures where the hips really are and moves
    /// the whole body so the hips sit on the chair's seat (set by the editor in hipsTarget).
    /// Typists: the mouse (if set) stays under the right hand while it rests on the desk.
    /// </summary>
    public class SeatSnap : MonoBehaviour
    {
        [Tooltip("World position where the hip joint should be: chair seat centre, a little above the cushion.")]
        public Vector3 hipsTarget;
        [Tooltip("Optional: the desk mouse that follows the right hand (typists).")]
        public Transform mouse;

        private Animator animator;
        private Transform hips, hand, finger;
        private int frame;
        private float mouseY = float.NaN;

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            }
            if (hips == null) enabled = false;
        }

        private void LateUpdate()
        {
            // Frame 3: the seated clip has been applied a few times. Frame 30: check again (crossfades settle).
            frame++;
            if (frame == 3 || frame == 30)
            {
                Vector3 delta = hipsTarget - hips.position;
                if (delta.magnitude < 1f) transform.position += delta; // more than 1 m off: something else is wrong, leave it
            }
            if (frame >= 30) FollowHand();
            if (frame >= 30 && mouse == null) enabled = false;
        }

        /// <summary>The mouse slides with the palm while the hand rests on the desk (like someone using it).</summary>
        private void FollowHand()
        {
            if (mouse == null || hand == null) return;
            Vector3 palm = finger != null ? Vector3.Lerp(hand.position, finger.position, 0.45f) : hand.position + transform.forward * 0.05f;
            if (float.IsNaN(mouseY)) mouseY = mouse.position.y; // the desk top the editor put it on
            if (palm.y - mouseY > 0.12f || palm.y < mouseY - 0.05f) return; // hand lifted or off the desk: the mouse stays
            Vector3 target = new Vector3(palm.x, mouseY, palm.z);
            if ((target - mouse.position).magnitude > 0.6f) return;           // hand nowhere near it
            mouse.position = Vector3.Lerp(mouse.position, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            mouse.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
