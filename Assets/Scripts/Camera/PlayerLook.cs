using UnityEngine;
using Cybertrace.Controls;

namespace Cybertrace.Cameras
{
    /// <summary>
    /// Turns mouse/stick movement into a look direction (yaw = left/right, pitch = up/down)
    /// and applies it to the CameraTarget. BOTH the first-person and third-person
    /// Cinemachine cameras follow this one CameraTarget, so they always look the same way.
    /// </summary>
    [DefaultExecutionOrder(-100)] // runs before PlayerMovement and before the Cinemachine Brain
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [Tooltip("Empty child object at eye height. Both cameras follow it.")]
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float minPitch = -70f;
        [SerializeField] private float maxPitch = 70f;

        private float yaw;
        private float pitch;

        /// <summary>Left/right look angle in degrees. PlayerMovement uses it to move relative to the camera.</summary>
        public float Yaw => yaw;

        /// <summary>The eye-height point both cameras follow (lowered while Alex sits down).</summary>
        public Transform CameraTarget => cameraTarget;

        /// <summary>Cutscenes/combat: turn the view to look at a point (e.g. the attacker).</summary>
        public void LookAtPoint(Vector3 point)
        {
            Vector3 dir = point - cameraTarget.position;
            if (dir.sqrMagnitude < 0.0001f) return;
            yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            pitch = Mathf.Clamp(-Mathf.Asin(dir.normalized.y) * Mathf.Rad2Deg, minPitch, maxPitch);
        }

        private void Start()
        {
            yaw = transform.eulerAngles.y;
            // Cursor locking is handled by PlayerControlGate.
        }

        private void Update()
        {
            Vector2 delta = input.LookDelta;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            // World rotation, so the body turning (third person) doesn't drag the camera with it.
            cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
