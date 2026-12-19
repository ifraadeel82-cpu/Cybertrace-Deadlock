using System;
using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Hit points for the player and enemies. Other scripts listen to the events
    /// (health bars, hit reactions, death) instead of checking every frame.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead => Current <= 0f;

        /// <summary>Raised with the new 0..1 value whenever health changes.</summary>
        public event Action<float> Changed;
        /// <summary>Raised with the damage amount after a hit lands.</summary>
        public event Action<float> Damaged;
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        /// <summary>Removes health. Returns true if this hit was the killing blow.</summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return false;
            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(Normalized);
            Damaged?.Invoke(amount);
            if (!IsDead) return false;
            Died?.Invoke();
            return true;
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            Changed?.Invoke(Normalized);
        }
    }
}
