using UnityEngine;

namespace Cybertrace.Menu
{
    /// <summary>Slowly pulsing light (the red security light). Boost() makes it flash fast for a few seconds (intro breach alert).</summary>
    public class LightPulse : MonoBehaviour
    {
        public Light target;
        public Renderer glow;
        public Color emission = new Color(1f, 0.12f, 0.12f);
        public float minIntensity = 0.1f, maxIntensity = 2.5f, pulsesPerSecond = 0.5f;

        private Material material;
        private float boostUntil;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            if (glow != null)
            {
                material = glow.material;
                material.EnableKeyword("_EMISSION");
            }
        }

        public void Boost(float seconds) => boostUntil = Time.unscaledTime + seconds;

        private void Update()
        {
            bool boosted = Time.unscaledTime < boostUntil;
            float speed = boosted ? 2.5f : pulsesPerSecond;
            float k = Mathf.Sin(Time.unscaledTime * speed * Mathf.PI * 2f) * 0.5f + 0.5f;
            k = k * k;
            float max = boosted ? maxIntensity * 2.2f : maxIntensity;
            if (target != null) target.intensity = Mathf.Lerp(minIntensity, max, k);
            if (material != null) material.SetColor(EmissionColor, emission * (0.4f + k * (boosted ? 6f : 3f)));
        }
    }
}
