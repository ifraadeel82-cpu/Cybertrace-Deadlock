using System.Collections;
using UnityEngine;

namespace Cybertrace.Menu
{
    /// <summary>
    /// Main menu camera: holds a "shot" (an empty Transform placed by the builder) and drifts around it very slowly,
    /// like a handheld cinematic camera. The intro moves it between shots (CCTV wall, desk, menu view).
    /// </summary>
    public class MenuCamera : MonoBehaviour
    {
        public Transform shotCctv, shotDesk, shotMenu;
        [Tooltip("How far the slow drift moves (metres) and turns (degrees).")]
        public float driftMetres = 0.05f, driftDegrees = 1f;

        private Vector3 basePos;
        private Quaternion baseRot;
        private Coroutine moving;

        private void Awake()
        {
            if (shotMenu != null) Cut(shotMenu);
        }

        /// <summary>Jump straight to a shot.</summary>
        public void Cut(Transform shot)
        {
            if (moving != null) StopCoroutine(moving);
            moving = null;
            basePos = shot.position;
            baseRot = shot.rotation;
        }

        /// <summary>Smooth camera move to a shot.</summary>
        public void MoveTo(Transform shot, float seconds) => Run(Move(shot.position, shot.rotation, seconds));

        /// <summary>Slow push-in along the view direction (dolly).</summary>
        public void Dolly(float metres, float seconds) => Run(Move(basePos + baseRot * Vector3.forward * metres, baseRot, seconds));

        private void Run(IEnumerator routine)
        {
            if (moving != null) StopCoroutine(moving);
            moving = StartCoroutine(routine);
        }

        private IEnumerator Move(Vector3 toPos, Quaternion toRot, float seconds)
        {
            Vector3 fromPos = basePos;
            Quaternion fromRot = baseRot;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                basePos = Vector3.Lerp(fromPos, toPos, k);
                baseRot = Quaternion.Slerp(fromRot, toRot, k);
                yield return null;
            }
            basePos = toPos;
            baseRot = toRot;
            moving = null;
        }

        private void LateUpdate()
        {
            float t = Time.unscaledTime;
            Vector3 sway = new Vector3(Mathf.Sin(t * 0.13f), Mathf.Sin(t * 0.09f + 1.3f) * 0.5f, 0f) * driftMetres;
            transform.position = basePos + baseRot * sway;
            transform.rotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.11f) * driftDegrees * 0.4f, Mathf.Sin(t * 0.07f + 0.6f) * driftDegrees, 0f);
        }
    }
}
