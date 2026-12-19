using UnityEngine;

namespace Cybertrace.Player
{
    /// <summary>
    /// Sends movement info to the character's Animator:
    /// "Speed" (float) drives the Idle/Walk/Run blend tree, "Grounded" (bool), "Interact" (trigger).
    /// Put on the Player; the Animator sits on the character model (child).
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int InteractHash = Animator.StringToHash("Interact");

        [SerializeField] private Animator animator;
        [SerializeField] private PlayerMovement movement;
        [Tooltip("Smooths the Speed value so blends don't snap.")]
        [SerializeField] private float speedDampTime = 0.1f;

        public void SetAnimator(Animator newAnimator) => animator = newAnimator;

        private void Update()
        {
            if (animator == null || movement == null) return;
            animator.SetFloat(SpeedHash, movement.CurrentSpeed, speedDampTime, Time.deltaTime);
            animator.SetBool(GroundedHash, movement.IsGrounded);
        }

        /// <summary>Combat animations (Punch, Dodge, Hit triggers; Block, KnockedOut bools). Safe if missing.</summary>
        public void Trigger(string name)
        {
            if (animator != null && HasParameter(name)) animator.SetTrigger(name);
        }

        public void SetBool(string name, bool value)
        {
            if (animator != null && HasParameter(name)) animator.SetBool(name, value);
        }

        private bool HasParameter(string name)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == name) return true;
            return false;
        }

        public void PlayInteract()
        {
            if (animator != null) animator.SetTrigger(InteractHash);
        }
    }
}
