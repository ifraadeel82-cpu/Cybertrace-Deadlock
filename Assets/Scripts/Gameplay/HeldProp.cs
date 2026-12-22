using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Keeps a prop (a coffee cup) in a character's right hand while its animation plays.
    /// The cup stays upright and tips toward the mouth when the hand comes up to the face (sipping).
    /// Works on any Humanoid character: the hand and head are found through the Animator's avatar.
    /// </summary>
    public class HeldProp : MonoBehaviour
    {
        [SerializeField] private GameObject propPrefab;
        [Tooltip("Max tilt (degrees) when the cup is at the mouth.")]
        [SerializeField] private float sipTilt = 40f;

        private Transform hand, finger, head, prop;

        private void Start()
        {
            Animator animator = GetComponentInChildren<Animator>();
            if (propPrefab == null || animator == null || !animator.isHuman) { enabled = false; return; }
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (hand == null) { enabled = false; return; }

            prop = Instantiate(propPrefab, transform).transform;
            foreach (Collider c in prop.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        // LateUpdate: after the Animator has posed the hand this frame.
        private void LateUpdate()
        {
            Vector3 tip = finger != null ? finger.position : hand.position + hand.up * 0.08f;
            Vector3 grip = Vector3.Lerp(hand.position, tip, 0.6f);

            float tilt = 0f;
            Vector3 toFace = transform.forward;
            if (head != null)
            {
                toFace = head.position - grip;
                tilt = Mathf.InverseLerp(0.35f, 0.15f, toFace.magnitude) * sipTilt; // closer to the mouth = more tilt
                toFace.y = 0f;
                if (toFace.sqrMagnitude < 0.0001f) toFace = transform.forward;
            }
            Vector3 axis = Vector3.Cross(Vector3.up, toFace.normalized);
            prop.rotation = Quaternion.AngleAxis(tilt, axis) * Quaternion.LookRotation(transform.forward, Vector3.up);
            prop.position = grip - prop.up * 0.035f; // pivot is the cup's base: hold it around the middle
        }
    }
}
