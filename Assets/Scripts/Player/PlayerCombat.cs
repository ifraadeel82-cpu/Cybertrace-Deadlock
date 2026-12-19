using System;
using System.Collections;
using UnityEngine;
using Cybertrace.Controls;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.Player
{
    /// <summary>
    /// Alex's hand-to-hand fighting. Only active when a story script calls BeginCombat().
    /// Punch (left mouse / right trigger), Block (hold right mouse / left trigger), Dodge (Q / B button).
    /// Hits are checked with a short sphere test in front of Alex, at the moment the fist lands.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PlayerCombat : MonoBehaviour, IHittable
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerAnimator playerAnimator;

        [Header("Punch")]
        [SerializeField] private float punchDamage = 14f;
        [SerializeField] private float punchReach = 1.35f;
        [Tooltip("Seconds from button press to the fist landing.")]
        [SerializeField] private float punchWindup = 0.18f;
        [SerializeField] private float punchRecover = 0.32f;

        [Header("Block")]
        [Tooltip("Damage taken while blocking (0.2 = 80% blocked).")]
        [SerializeField] private float blockDamageScale = 0.2f;

        [Header("Dodge")]
        [SerializeField] private float dodgeDistance = 2.6f;
        [SerializeField] private float dodgeSeconds = 0.3f;
        [SerializeField] private float dodgeCooldown = 0.7f;

        [Header("Getting hit")]
        [SerializeField] private float stunSeconds = 0.35f;

        private Health health;
        private CharacterController controller;
        private AudioSource sfx;
        private Transform target;
        private bool inCombat, busy, dodging, blocking;
        private float nextDodgeTime;

        public Health Health => health;
        public bool InCombat => inCombat;

        /// <summary>Raised when a punch lands (for screen shake / sounds).</summary>
        public event Action PunchLanded;

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<CharacterController>();
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
        }

        /// <summary>Start a fight: Alex turns to face the enemy and the combat buttons work.</summary>
        public void BeginCombat(Transform enemy)
        {
            target = enemy;
            inCombat = true;
            busy = dodging = blocking = false;
            movement.SetFaceTarget(enemy);
            movement.SpeedMultiplier = 1f;
            MusicManager.Push(this, MusicMood.Combat);
        }

        public void EndCombat()
        {
            inCombat = false;
            busy = dodging = false;
            SetBlocking(false);
            movement.SetFaceTarget(null);
            movement.SpeedMultiplier = 1f;
            StopAllCoroutines();
            MusicManager.Pop(this);
        }

        private void Update()
        {
            if (!inCombat || health.IsDead || input == null) return;

            SetBlocking(input.BlockHeld && !busy && !dodging);
            if (busy || dodging) return;

            if (input.DodgePressedThisFrame && Time.time >= nextDodgeTime) StartCoroutine(Dodge());
            else if (input.AttackPressedThisFrame && !blocking) StartCoroutine(Punch());
        }

        private void SetBlocking(bool value)
        {
            if (blocking == value) return;
            blocking = value;
            playerAnimator.SetBool("Block", value);
            movement.SpeedMultiplier = value ? 0.35f : 1f; // shuffle slowly behind your guard
        }

        private IEnumerator Punch()
        {
            busy = true;
            playerAnimator.Trigger("Punch");
            yield return new WaitForSeconds(punchWindup);

            // Who is in front of us, within reach?
            Vector3 centre = transform.position + Vector3.up * 1.3f + transform.forward * (punchReach * 0.6f);
            foreach (Collider hit in Physics.OverlapSphere(centre, punchReach * 0.55f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                IHittable victim = hit.GetComponentInParent<IHittable>();
                if (victim == null) continue;
                bool landed = victim.ReceiveHit(punchDamage, transform);
                sfx.PlayOneShot(landed ? ProceduralAudio.Impact() : ProceduralAudio.Block(), 0.9f);
                if (landed) PunchLanded?.Invoke();
                break; // one target per punch
            }
            yield return new WaitForSeconds(punchRecover);
            busy = false;
        }

        private IEnumerator Dodge()
        {
            dodging = true;
            nextDodgeTime = Time.time + dodgeCooldown;
            playerAnimator.Trigger("Dodge");
            sfx.PlayOneShot(ProceduralAudio.Whoosh(), 0.6f);

            // Dodge the way you're pushing the stick; backwards if you aren't.
            Vector2 move = input.MoveInput;
            Vector3 dir = move.sqrMagnitude > 0.1f
                ? (transform.right * move.x + transform.forward * move.y).normalized
                : -transform.forward;

            float speed = dodgeDistance / dodgeSeconds;
            for (float t = 0f; t < dodgeSeconds; t += Time.deltaTime)
            {
                controller.Move(dir * speed * Time.deltaTime);
                yield return null;
            }
            dodging = false;
        }

        /// <summary>The enemy calls this when its punch lands on us.</summary>
        public bool ReceiveHit(float damage, Transform attacker)
        {
            if (!inCombat || health.IsDead || dodging) return false; // dodged: complete miss

            Vector3 toAttacker = attacker.position - transform.position;
            toAttacker.y = 0f;
            bool facing = Vector3.Angle(transform.forward, toAttacker) < 75f;
            if (blocking && facing)
            {
                health.TakeDamage(damage * blockDamageScale);
                sfx.PlayOneShot(ProceduralAudio.Block(), 0.8f);
                return true;
            }

            health.TakeDamage(damage);
            sfx.PlayOneShot(ProceduralAudio.Impact(), 1f);
            if (health.IsDead)
            {
                playerAnimator.SetBool("KnockedOut", true);
                EndCombat();
            }
            else
            {
                playerAnimator.Trigger("Hit");
                StartCoroutine(Stun());
            }
            return true;
        }

        private IEnumerator Stun()
        {
            busy = true;
            yield return new WaitForSeconds(stunSeconds);
            busy = false;
        }

        /// <summary>Retry after losing: full health, standing up.</summary>
        public void Revive()
        {
            health.ResetHealth();
            playerAnimator.SetBool("KnockedOut", false);
        }
    }
}
