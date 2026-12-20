using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Cutscene aiming: puts a pistol in a Humanoid character's right hand and raises the arms toward a target with
    /// Animator IK (no extra animation clip needed). Needs "IK Pass" on the controller's base layer (Build AI Lab sets it).
    /// Added at runtime by ChapterFiveDirector to Alex's model (the GameObject with the Animator).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AimPose : MonoBehaviour
    {
        public Transform Target { get; set; }
        /// <summary>0 = arms down (normal animation), 1 = fully aiming.</summary>
        public float Weight { get; set; }
        public Transform Weapon { get; private set; }
        public Transform Muzzle { get; private set; }

        private Animator animator;

        private void Awake() => animator = GetComponent<Animator>();

        public void Equip(GameObject weaponPrefab)
        {
            if (weaponPrefab == null || Weapon != null) return;
            Weapon = Instantiate(weaponPrefab).transform;
            Weapon.name = "Alex_Pistol";
            Muzzle = Weapon.Find("Muzzle");
            foreach (Collider c in Weapon.GetComponentsInChildren<Collider>()) Destroy(c);
            PlaceWeapon();
        }

        private Vector3 AimPoint => Target != null ? Target.position + Vector3.up * 1.25f : transform.position + transform.forward * 5f;

        private void OnAnimatorIK(int layerIndex)
        {
            if (Weight <= 0.001f || !animator.isHuman) return;
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (shoulder == null) return;
            Vector3 dir = (AimPoint - shoulder.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 rightHand = shoulder.position + dir * 0.55f - right * 0.12f; // arm out, hand toward the body's centre line

            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, Weight);
            animator.SetIKPosition(AvatarIKGoal.RightHand, rightHand);
            // Left hand supports the grip (two-handed stance).
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, Weight * 0.85f);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, rightHand - right * 0.05f - dir * 0.04f + Vector3.down * 0.03f);
            animator.SetLookAtWeight(Weight, 0.25f, 0.8f, 0.6f, 0.5f);
            animator.SetLookAtPosition(AimPoint);
        }

        // After the Animator (and IK) has posed the hand, so the pistol never lags a frame behind.
        private void LateUpdate() => PlaceWeapon();

        private void PlaceWeapon()
        {
            if (Weapon == null) return;
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null) return;
            Transform finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Vector3 grip = finger != null ? Vector3.Lerp(hand.position, finger.position, 0.5f) : hand.position;
            Vector3 forward = Weight > 0.2f ? AimPoint - grip : (finger != null ? finger.position - hand.position : hand.forward);
            if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
            Weapon.SetPositionAndRotation(grip, Quaternion.LookRotation(forward.normalized, Vector3.up));
        }

        private void OnDestroy()
        {
            if (Weapon != null) Destroy(Weapon.gameObject);
        }
    }
}
