using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Holds a character in one frame of an animation and stops it moving.
    /// Used for Adrian Cross's body: plays the end of a "dying" animation, then freezes.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class PoseFreezer : MonoBehaviour
    {
        [Tooltip("Name of the Animator state to hold.")]
        [SerializeField] private string stateName = "Pose";
        [Range(0f, 1f)]
        [Tooltip("Which moment of the animation to hold (1 = last frame).")]
        [SerializeField] private float normalizedTime = 1f;

        private void Start()
        {
            Animator animator = GetComponent<Animator>();
            if (animator.runtimeAnimatorController == null) return;
            animator.Play(stateName, 0, normalizedTime);
            animator.Update(0f);   // apply the pose right now
            animator.speed = 0f;   // and stop there
        }
    }
}
