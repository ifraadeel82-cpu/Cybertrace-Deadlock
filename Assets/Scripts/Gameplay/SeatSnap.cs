using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Keeps a seated person ON their chair. The editor places the body using a measured pose, but each
    /// sitting/typing clip puts the hips in a slightly different spot, so a person could end up floating in
    /// front of the chair. Once the animation is running, this measures where the hips really are and moves
    /// the whole body so the hips sit on the chair's seat (set by the editor in hipsTarget).
    /// </summary>
    public class SeatSnap : MonoBehaviour
    {
        [Tooltip("World position where the hip joint should be: chair seat centre, a little above the cushion.")]
        public Vector3 hipsTarget;
        [Tooltip("The typist's desk mouse (it stays on the desk).")]
        public Transform mouse;

        private Animator animator;
        private Transform hips;
        private int frame;

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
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
            if (frame >= 30) enabled = false; // done: the mouse stays where it is on the desk (user: it must not move)
        }
    }
}
