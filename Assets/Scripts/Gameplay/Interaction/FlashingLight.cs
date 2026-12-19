using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Police / emergency light: switches between two colours (red, blue) with a quick double flash.
    /// Realtime light, no shadows. Enable the GameObject to start it.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlashingLight : MonoBehaviour
    {
        [SerializeField] private Color colourA = new Color(1f, 0.1f, 0.1f);
        [SerializeField] private Color colourB = new Color(0.15f, 0.3f, 1f);
        [SerializeField] private float intensity = 4f;
        [SerializeField] private float cycleSeconds = 0.8f;
        [SerializeField] private float phase = 0f;

        private Light lamp;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            lamp.shadows = LightShadows.None;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.time / cycleSeconds + phase, 1f);
            bool firstHalf = t < 0.5f;
            float local = (firstHalf ? t : t - 0.5f) * 2f;          // 0..1 inside each half
            bool on = local < 0.18f || (local > 0.3f && local < 0.48f); // double flash
            lamp.color = firstHalf ? colourA : colourB;
            lamp.intensity = on ? intensity : 0f;
        }
    }
}
