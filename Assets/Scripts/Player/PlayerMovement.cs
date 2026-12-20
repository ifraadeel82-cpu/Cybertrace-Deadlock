using UnityEngine;
using Cybertrace.Controls;
using Cybertrace.Cameras;

namespace Cybertrace.Player
{
    /// <summary>
    /// Walk, run, jump and gravity using a CharacterController.
    /// Movement is relative to where the camera looks.
    /// First person: the body always faces the look direction.
    /// Third person: the body turns smoothly toward the direction you walk.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerLook look;
        [SerializeField] private CameraManager cameraManager;

        [Header("Speeds")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 6f;
        [Tooltip("How fast we speed up / slow down (metres per second, per second).")]
        [SerializeField] private float acceleration = 20f;
        [Tooltip("Third person only: degrees per second the body turns.")]
        [SerializeField] private float turnSpeed = 720f;
        [Tooltip("Combat: Alex only locks on to the enemy within this distance. Further away you can run and turn freely (360).")]
        [SerializeField] private float faceTargetRange = 3.5f;

        [Header("Jump and gravity")]
        [SerializeField] private float jumpHeight = 1.0f;
        [SerializeField] private float gravity = -20f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private bool canMove = true;
        private bool hasScriptedMove;
        private Vector2 scriptedMove;
        private Transform faceTarget;

        /// <summary>Combat: 1 = normal, lower while blocking or stunned.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Current walking speed. Will drive the walk/run animation later.</summary>
        public float CurrentSpeed => horizontalVelocity.magnitude;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;

        public bool IsGrounded => controller != null && controller.isGrounded;

        /// <summary>Freeze the player (computer screens, dialogue, cutscenes).</summary>
        public void SetCanMove(bool value) => canMove = value;

        /// <summary>Cutscenes: walk as if this stick/WASD input was held (y = forward).</summary>
        public void SetScriptedMove(Vector2 move)
        {
            hasScriptedMove = true;
            scriptedMove = move;
        }

        public void ClearScriptedMove() => hasScriptedMove = false;

        /// <summary>Combat: keep the body turned toward this target (null = normal turning).</summary>
        public void SetFaceTarget(Transform target) => faceTarget = target;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            // 1. Read input and make it camera-relative.
            Vector2 moveInput = hasScriptedMove ? scriptedMove : (canMove ? input.MoveInput : Vector2.zero);
            Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize(); // diagonals aren't faster

            Quaternion lookYaw = Quaternion.Euler(0f, look.Yaw, 0f);
            Vector3 moveDir = lookYaw * inputDir;

            // 2. Accelerate smoothly toward the target speed.
            float targetSpeed = (!hasScriptedMove && canMove && input.RunHeld ? runSpeed : walkSpeed) * SpeedMultiplier;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, moveDir * targetSpeed,
                                                     acceleration * Time.deltaTime);

            // 3. Turn the body.
            bool firstPerson = (cameraManager == null || cameraManager.CurrentView == ViewMode.FirstPerson) && !hasScriptedMove;
            Vector3 toTarget = Vector3.zero;
            if (faceTarget != null)
            {
                toTarget = faceTarget.position - transform.position;
                toTarget.y = 0f;
            }
            bool lockedOn = faceTarget != null && faceTarget.gameObject.activeInHierarchy &&
                            toTarget.sqrMagnitude > 0.01f && toTarget.magnitude <= faceTargetRange;
            if (lockedOn)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toTarget),
                                                              turnSpeed * Time.deltaTime);
            }
            else if (firstPerson)
            {
                transform.rotation = lookYaw;
            }
            else if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion faceMoveDir = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, faceMoveDir,
                                                              turnSpeed * Time.deltaTime);
            }

            // 4. Gravity and jumping.
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f; // keeps us pressed onto the ground

            if (canMove && controller.isGrounded && input.JumpPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); // speed needed to reach jumpHeight

            verticalVelocity += gravity * Time.deltaTime;

            // 5. Move. Time.deltaTime makes it the same speed at any frame rate.
            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
