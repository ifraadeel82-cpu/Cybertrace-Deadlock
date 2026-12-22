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

        /// <summary>Alex's Animator (on the character model, a child of the Player).</summary>
        public Animator Animator => animator;

        private void Start()
        {
            if (animator != null && animator.runtimeAnimatorController == null)
                Debug.LogError("CYBERTRACE: Alex's model has no Animator Controller (he will stand in his model pose). " +
                               "Run CYBERTRACE > Apply HQ Dressing in this scene (Apply Server Room / AI Lab Characters in those scenes), then Ctrl+S.");
        }

        private void Update()
        {
            if (animator == null || movement == null) return;
            animator.SetFloat(SpeedHash, BlendSpeed(movement.CurrentSpeed), speedDampTime, Time.deltaTime);
            animator.SetBool(GroundedHash, movement.IsGrounded);
        }

        // The blend tree expects 2.5 = walk and 5 = run. Map the real speeds onto that, so changing
        // walk/run speed in PlayerMovement never makes the feet slide or switches walk to jog.
        private float BlendSpeed(float speed)
        {
            float walk = Mathf.Max(0.1f, movement.WalkSpeed);
            float run = Mathf.Max(walk + 0.1f, movement.RunSpeed);
            if (speed <= walk) return speed / walk * 2.5f;
            return 2.5f + Mathf.Clamp01((speed - walk) / (run - walk)) * 2.5f;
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
