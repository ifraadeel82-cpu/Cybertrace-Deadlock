using System.Collections;
using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Effects for the scripted gunshot: a muzzle flash (short bright light), a blood spray (particles built in code)
    /// and a blood pool that slowly spreads on the floor. Materials come from the scene builder so they are in builds.
    /// </summary>
    public class ShotEffects : MonoBehaviour
    {
        public static void MuzzleFlash(Vector3 position)
        {
            GameObject go = new GameObject("MuzzleFlash");
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.45f);
            light.range = 6f;
            light.intensity = 12f;
            light.shadows = LightShadows.None;
            go.AddComponent<ShotEffects>().StartCoroutine(FadeLight(light, 0.08f));
        }

        public static void BloodSpray(Vector3 position, Vector3 direction, Material material)
        {
            GameObject go = new GameObject("BloodSpray");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction.sqrMagnitude > 0.001f ? direction : Vector3.forward));
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.02f, 0.02f), new Color(0.78f, 0.04f, 0.04f)); // blood red (the material is white, so this is the final colour)
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.03f;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            Object.Destroy(go, 3f);
        }

        /// <summary>A dark wet pool under the body, growing to full size over a few seconds.</summary>
        public static void BloodPool(Vector3 floorPoint, Material material, float size = 1.1f, float seconds = 5f)
        {
            if (material == null) return;
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BloodPool";
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetPositionAndRotation(floorPoint + Vector3.up * 0.012f, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
            quad.transform.localScale = Vector3.one * 0.05f;
            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quad.AddComponent<ShotEffects>().StartCoroutine(Grow(quad.transform, size, seconds));
        }

        private static IEnumerator FadeLight(Light light, float seconds)
        {
            float start = light.intensity;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                light.intensity = Mathf.Lerp(start, 0f, t / seconds);
                yield return null;
            }
            Object.Destroy(light.gameObject);
        }

        private static IEnumerator Grow(Transform t, float size, float seconds)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - time / seconds, 2f); // fast at first, then slows (ease-out)
                t.localScale = Vector3.one * Mathf.Lerp(0.05f, size, k);
                yield return null;
            }
            t.localScale = Vector3.one * size;
        }
    }
}
