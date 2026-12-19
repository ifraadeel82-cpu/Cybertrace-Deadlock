using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Starts the looping animation at a random point (and a slightly different speed), so a room of
    /// office workers typing doesn't move in perfect sync. Put on a character that has an Animator.
    /// </summary>
    public class AnimatorRandomStart : MonoBehaviour
    {
        [SerializeField] private Vector2 speedRange = new Vector2(0.9f, 1.1f);

        private void Start()
        {
            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.Play(0, 0, Random.value);
            animator.speed = Random.Range(speedRange.x, speedRange.y);
        }
    }
}
