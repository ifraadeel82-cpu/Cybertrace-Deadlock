using System;
using System.Collections;
using UnityEngine;
using Cybertrace.Core;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Hand-to-hand enemy, run by a simple state machine:
    /// Idle -> (sees the player) Approach -> Attack (wind-up, strike, recover) -> back to Approach,
    /// Stagger when hit, Retreat after a combo of hits, Down when health reaches 0.
    /// The wind-up is the player's cue to block or dodge.
    /// Animator parameters (optional): Speed (float), Punch / Hit (triggers), KnockedOut (bool).
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class EnemyAI : MonoBehaviour, IHittable
    {
        public enum State { Idle, Scripted, Approach, Attack, Stagger, Retreat, Down }

        [Tooltip("Used if the model's Animator has no controller (set by Build AI Lab).")]
        [SerializeField] private RuntimeAnimatorController fallbackController;

        [Header("Detect")]
        [SerializeField] private float detectRange = 8f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float turnSpeed = 360f;
        [SerializeField] private float gravity = -20f;
        [Tooltip("Cutscene walking speed (m/s). About the speed of the Mixamo walk, so the feet don't slide.")]
        [SerializeField] private float scriptedWalkSpeed = 1.45f;
        [Tooltip("Animator Speed value that plays the walk clip fully (the walk threshold in the blend tree).")]
        [SerializeField] private float walkAnimValue = 2.4f;

        [Header("Attack")]
        [SerializeField] private float attackRange = 1.45f;
        [SerializeField] private float damage = 12f;
        [Tooltip("Telegraph time: how long the enemy winds up before the punch lands.")]
        [SerializeField] private float windup = 0.55f;
        [SerializeField] private float recover = 0.5f;
        [SerializeField] private Vector2 pauseBetweenAttacks = new Vector2(0.6f, 1.4f);

        [Header("Challenge (Step 12: fights were too easy)")]
        [Tooltip("Share of Alex's punch damage he really takes (0.55 = about twice as many punches to win).")]
        [SerializeField, Range(0.2f, 1f)] private float damageTakenScale = 0.55f;
        [Tooltip("Chance he blocks a punch (takes only a little damage, no stagger, then hits back fast).")]
        [SerializeField, Range(0f, 0.8f)] private float guardChance = 0.3f;
        [Tooltip("Chance a punch can NOT interrupt his wind-up (he powers through).")]
        [SerializeField, Range(0f, 1f)] private float powerThroughChance = 0.45f;
        [Tooltip("Chance of a quick second punch right after the first.")]
        [SerializeField, Range(0f, 1f)] private float comboChance = 0.35f;
        [Tooltip("Multiplies his punch damage.")]
        [SerializeField] private float damageDealtScale = 1.3f;
        [Tooltip("Divides the pause between attacks (1.5 = attacks 50% more often).")]
        [SerializeField] private float aggression = 1.5f;

        [Header("Reactions")]
        [SerializeField] private float staggerSeconds = 0.45f;
        [Tooltip("This many hits in a row makes the enemy back off.")]
        [SerializeField] private int hitsBeforeRetreat = 3;

        private CharacterController controller;
        private Health health;
        private Animator animator;
        private AudioSource sfx;
        private Transform player;
        private IHittable playerHittable;
        private Health playerHealth;
        private float verticalVelocity, nextAttackTime;
        private Vector3 pendingMove;   // horizontal velocity for this frame (applied once, at the start of the next Update)
        private bool chasing;          // approach hysteresis: no start/stop flicker at the edge of attack range
        private int hitStreak;
        private float lastHitTime;
        private Coroutine action;

        public State CurrentState { get; private set; } = State.Idle;

        /// <summary>Cutscenes: while standing still (Scripted), keep turning to face the player. Walking clears it.</summary>
        public bool FacePlayer { get; set; }
        public Health Health => health;

        /// <summary>True during the wind-up (the HUD uses it to warn the player).</summary>
        public bool IsWindingUp { get; private set; }

        public event Action<State> StateChanged;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0.6f;
            health.Died += OnDied;
        }

        private void Start()
        {
            animator = GetComponentInChildren<Animator>(); // the character model added by Apply Dressing
            if (animator != null && animator.runtimeAnimatorController == null)
            {
                if (fallbackController != null) animator.runtimeAnimatorController = fallbackController;
                Debug.LogWarning($"CYBERTRACE: {name}'s model had no Animator Controller" +
                                 (fallbackController != null ? $", so {fallbackController.name} was put on it." : ": it will T-pose. Rebuild the scene."));
            }
            if (animator != null && (animator.avatar == null || !animator.avatar.isValid))
                Debug.LogWarning($"CYBERTRACE: {name}'s model has no valid avatar, so it can't animate (T-pose). Set its .fbx Rig to Humanoid.");
            if (animator != null)
            {
                animator.applyRootMotion = false;                        // this script moves the body, not the clips
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                MatchWalkSpeedToClip();
            }
        }

        /// <summary>
        /// Moves at exactly the speed the walk clip's feet move (its root motion), so the feet don't slide or skate.
        /// Humanoid clip speeds are stored per "human scale", so they are multiplied by this character's size.
        /// </summary>
        private void MatchWalkSpeedToClip()
        {
            if (animator.runtimeAnimatorController == null) return;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip == null || !clip.name.ToLowerInvariant().Contains("walk")) continue;
                Vector3 v = clip.averageSpeed;
                float speed = new Vector2(v.x, v.z).magnitude * (animator.isHuman ? animator.humanScale : 1f);
                if (speed > 0.8f && speed < 2.2f) scriptedWalkSpeed = speed; // ignore "In Place" walks (no root motion)
                return;
            }
        }

        /// <summary>Who to fight. In Idle the enemy waits until the target comes within detect range.</summary>
        public void SetTarget(Transform target)
        {
            player = target;
            playerHittable = target != null ? target.GetComponent<IHittable>() : null;
            playerHealth = target != null ? target.GetComponent<Health>() : null;
        }

        /// <summary>Start fighting right away (story ambush).</summary>
        public void Engage(Transform target)
        {
            SetTarget(target);
            nextAttackTime = Time.time + 0.8f;
            SetState(State.Approach);
        }

        /// <summary>Cutscene: walk to a point, then wait (Scripted state). Yield on it to wait for arrival.</summary>
        public IEnumerator WalkTo(Vector3 point)
        {
            SetState(State.Scripted);
            FacePlayer = false;
            walking = true;
            bool stepping = false;
            Vector3 lastCheck = transform.position;
            float checkTime = -0.5f; // first check after 1 s (he may need to turn round first)
            for (float timeout = 15f; timeout > 0f; timeout -= Time.deltaTime) // never wait forever if blocked
            {
                Vector3 to = point - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance < 0.3f) break;

                // Stuck against furniture (pushing into it made him shake): stop where he is.
                checkTime += Time.deltaTime;
                if (checkTime >= 0.5f)
                {
                    Vector3 moved = transform.position - lastCheck;
                    moved.y = 0f;
                    if (moved.magnitude < 0.12f) break;
                    lastCheck = transform.position;
                    checkTime = 0f;
                }

                // Turn on the spot first (standing idle), then walk with the FULL walk clip at the clip's own speed.
                // In between values blended the idle and the walk: short shuffling steps with the legs splayed/tilted.
                Turn(to);
                float facing = Vector3.Dot(transform.forward, to / distance);
                // Walk only when (almost) facing the point: then the body and the path line up and he walks in a
                // straight line. (Starting at 30 degrees off made him crab-walk in a curve out of the lift.)
                if (facing > 0.985f) stepping = true;
                else if (facing < 0.9f) stepping = false;
                if (!stepping)
                {
                    pendingMove = Vector3.zero;
                    SetSpeed(0f);
                    lastCheck = transform.position; // turning on the spot is not "stuck"
                    checkTime = -0.5f;
                }
                else
                {
                    pendingMove = to / distance * scriptedWalkSpeed;
                    SetSpeed(walkAnimValue);
                }
                yield return null;
            }
            pendingMove = Vector3.zero;
            SetSpeed(0f);
            walking = false;
        }

        private bool walking;

        /// <summary>Cutscene: turn smoothly on the spot to face a point (instead of snapping round).</summary>
        public IEnumerator TurnToFace(Vector3 point, float maxSeconds = 1f)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) yield break;
            Quaternion goal = Quaternion.LookRotation(to);
            for (float t = 0f; t < maxSeconds && Quaternion.Angle(transform.rotation, goal) > 1f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, 220f * Time.deltaTime);
                yield return null;
            }
            transform.rotation = goal;
        }

        /// <summary>Retry: back to a spot, full health, waiting.</summary>
        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            StopAction();
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            health.ResetHealth();
            hitStreak = 0;
            if (animator != null) SetBool("KnockedOut", false);
            SetState(State.Scripted);
        }

        /// <summary>Cutscene: stop fighting and stand still (Scripted state).</summary>
        public void HoldStill()
        {
            StopAction();
            walking = false; // a WalkTo stopped from outside never reaches its own end
            SetSpeed(0f);
            pendingMove = Vector3.zero;
            SetState(State.Scripted);
        }

        /// <summary>Cutscene: fall down (same as losing all health).</summary>
        public void KnockDown()
        {
            if (!health.IsDead) health.TakeDamage(health.Current + 1f);
        }

        /// <summary>Cutscene: play an animation trigger such as "Punch" or "Hit".</summary>
        public void PlayTrigger(string name) => Trigger(name);

        public void LookAtTarget()
        {
            if (player == null) return;
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        }

        private void Update()
        {
            // Last frame's movement (coroutines set it after Update). Moving in Update, not LateUpdate, means the
            // cameras (which follow in LateUpdate) always see where he really is: no shaking on screen.
            ApplyMovement();
            UpdateAnimatorSpeed();
            Think();
        }

        private void Think()
        {
            if (player == null) return;
            if (CurrentState == State.Scripted && FacePlayer && !walking)
            {
                Vector3 look = player.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.04f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 150f * Time.deltaTime);
            }

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (CurrentState)
            {
                case State.Idle:
                    // Detect: player close enough and not behind a wall.
                    if (distance < detectRange && !Physics.Linecast(transform.position + Vector3.up * 1.6f,
                            player.position + Vector3.up * 1.6f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore))
                        SetState(State.Approach);
                    break;

                case State.Approach:
                    if (playerHealth != null && playerHealth.IsDead)
                    {
                        SetSpeed(0f);
                        break; // player is down: stand over them
                    }
                    // Start chasing when out of reach, stop a bit inside it (hysteresis = no jitter at the edge).
                    if (distance > attackRange) chasing = true;
                    else if (distance < attackRange * 0.8f) chasing = false;
                    if (chasing)
                    {
                        // Slow down near the player so he doesn't overshoot and turn back.
                        float speed = moveSpeed * Mathf.Clamp01((distance - attackRange * 0.7f) / 1.0f + 0.35f);
                        Move(toPlayer.normalized * speed, toPlayer);
                    }
                    else
                    {
                        Turn(toPlayer);
                        SetSpeed(0f);
                        if (Time.time >= nextAttackTime) action = StartCoroutine(Attack());
                    }
                    break;
            }
        }

        private IEnumerator Attack()
        {
            SetState(State.Attack);
            IsWindingUp = true;
            Trigger("Punch");
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                if (player != null) Turn(player.position - transform.position);
                yield return null;
            }
            IsWindingUp = false;

            // Strike: does the fist reach the player?
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude <= attackRange + 0.3f && Vector3.Angle(transform.forward, toPlayer) < 70f && playerHittable != null)
                playerHittable.ReceiveHit(damage * damageDealtScale, transform);

            // Sometimes a fast follow-up punch (combo).
            if (UnityEngine.Random.value < comboChance && playerHealth != null && !playerHealth.IsDead)
            {
                yield return new WaitForSeconds(0.2f);
                IsWindingUp = true;
                Trigger("Punch");
                for (float t = 0f; t < windup * 0.6f; t += Time.deltaTime)
                {
                    if (player != null) Turn(player.position - transform.position);
                    yield return null;
                }
                IsWindingUp = false;
                toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude <= attackRange + 0.3f && Vector3.Angle(transform.forward, toPlayer) < 70f && playerHittable != null)
                    playerHittable.ReceiveHit(damage * damageDealtScale * 0.8f, transform);
            }

            yield return new WaitForSeconds(recover);
            nextAttackTime = Time.time + UnityEngine.Random.Range(pauseBetweenAttacks.x, pauseBetweenAttacks.y) / Mathf.Max(0.5f, aggression);
            action = null;
            SetState(State.Approach);
        }

        /// <summary>The player's punch landed on us.</summary>
        public bool ReceiveHit(float amount, Transform attacker)
        {
            if (CurrentState == State.Down || CurrentState == State.Scripted || health.IsDead) return false;

            // He blocks some punches (not while winding up a punch himself): little damage, then a quick counter.
            if (CurrentState != State.Attack && CurrentState != State.Stagger && UnityEngine.Random.value < guardChance)
            {
                health.TakeDamage(amount * damageTakenScale * 0.2f);
                if (health.IsDead) return true;
                nextAttackTime = Mathf.Min(nextAttackTime, Time.time + 0.15f);
                return false; // Alex hears the "blocked" sound
            }

            hitStreak = Time.time - lastHitTime < 2f ? hitStreak + 1 : 1;
            lastHitTime = Time.time;
            health.TakeDamage(amount * damageTakenScale);
            if (health.IsDead) return true; // OnDied takes over

            // Winding up a punch: sometimes he powers through Alex's hit and still throws it.
            if (IsWindingUp && UnityEngine.Random.value < powerThroughChance) return true;

            StopAction(); // a hit interrupts the wind-up: being aggressive pays off
            action = StartCoroutine(hitStreak >= hitsBeforeRetreat ? Retreat(attacker) : Stagger());
            return true;
        }

        private IEnumerator Stagger()
        {
            SetState(State.Stagger);
            Trigger("Hit");
            SetSpeed(0f);
            yield return new WaitForSeconds(staggerSeconds);
            action = null;
            SetState(State.Approach);
        }

        private IEnumerator Retreat(Transform attacker)
        {
            SetState(State.Retreat);
            hitStreak = 0;
            Trigger("Hit");
            Vector3 away = transform.position - attacker.position;
            away.y = 0f;
            away.Normalize();
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                // Knocked back while facing the player. No walk cycle: the hit reaction plays instead.
                Turn(-away);
                pendingMove = away * moveSpeed * 1.4f * (1f - t / 0.5f);
                yield return null;
            }
            SetSpeed(0f);
            nextAttackTime = Time.time + 0.4f;
            action = null;
            SetState(State.Approach);
        }

        private void OnDied()
        {
            StopAction();
            IsWindingUp = false;
            SetSpeed(0f);
            SetBool("KnockedOut", true);
            sfx.PlayOneShot(ProceduralAudio.Impact(), 1f);
            SetState(State.Down);
        }

        // ------------------------------------------------------------------ Helpers

        private void StopAction()
        {
            if (action != null) StopCoroutine(action);
            action = null;
            IsWindingUp = false;
        }

        /// <summary>Walk this frame (applied in LateUpdate together with gravity).</summary>
        private void Move(Vector3 velocity, Vector3 faceDirection)
        {
            Turn(faceDirection);
            pendingMove = velocity;
            SetSpeed(velocity.magnitude);
        }

        // One CharacterController.Move per frame. Two moves (gravity, then walking) made isGrounded flicker,
        // gravity built up while walking, and the body jittered.
        private void ApplyMovement()
        {
            if (!controller.enabled) { pendingMove = Vector3.zero; return; }
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((pendingMove + Vector3.up * verticalVelocity) * Time.deltaTime);
            pendingMove = Vector3.zero;
        }

        private void Turn(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        private void SetState(State state)
        {
            if (CurrentState == state) return;
            CurrentState = state;
            // Fists up only while fighting; a normal stance when talking, walking or scripted.
            SetBool("Guard", state == State.Approach || state == State.Attack || state == State.Stagger || state == State.Retreat);
            StateChanged?.Invoke(state);
        }

        // Damped SetFloat only moves part of the way each call, so it must run EVERY frame. Calling it once with 0
        // (when he stops) left "Speed" near walking pace: the legs kept walking while Marcus stood still.
        private float animSpeed;
        private void SetSpeed(float speed) => animSpeed = speed;

        private void UpdateAnimatorSpeed()
        {
            if (animator == null || !HasParameter("Speed")) return;
            if (animSpeed <= 0f && animator.GetFloat("Speed") < 0.05f) animator.SetFloat("Speed", 0f);
            else animator.SetFloat("Speed", animSpeed, 0.1f, Time.deltaTime);
        }

        private void Trigger(string name)
        {
            if (animator != null && HasParameter(name)) animator.SetTrigger(name);
        }

        private void SetBool(string name, bool value)
        {
            if (animator != null && HasParameter(name)) animator.SetBool(name, value);
        }

        private bool HasParameter(string name)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == name) return true;
            return false;
        }
    }
}
