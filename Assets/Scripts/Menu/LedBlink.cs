using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.Menu
{
    /// <summary>Server / network status lights that flicker like network traffic (child renderers named "Led").</summary>
    public class LedBlink : MonoBehaviour
    {
        private readonly List<Renderer> leds = new List<Renderer>();
        private float next;

        private void Start()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("Led")) leds.Add(r);
        }

        private void Update()
        {
            if (leds.Count == 0 || Time.unscaledTime < next) return;
            next = Time.unscaledTime + Random.Range(0.03f, 0.12f);
            Renderer r = leds[Random.Range(0, leds.Count)];
            r.enabled = !r.enabled || Random.value < 0.3f; // mostly on, short blinks off
        }
    }
}
