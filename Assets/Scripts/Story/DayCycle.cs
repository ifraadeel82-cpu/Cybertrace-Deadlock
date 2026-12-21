using UnityEngine;

namespace Cybertrace.Story
{
    /// <summary>
    /// The whole investigation happens in ONE day. Each chapter sets the time of day when it starts:
    /// Ch1 morning, Ch2 noon, Ch3 afternoon, Ch4 golden late afternoon, Ch5 dusk, Epilogue (6) night.
    /// It moves the sun, changes its colour/strength, darkens the sky picture (a copy of the skybox material,
    /// so the asset on disk is never changed) and dims the ambient light. Called by ChapterSequencer.
    /// Viva: lighting as storytelling, the player feels the day pass without a clock on screen.
    /// </summary>
    public static class DayCycle
    {
        private struct Preset
        {
            public float pitch, yaw, intensity, exposure, ambient;
            public Color sun, tint;
            public Preset(float pitch, float yaw, Color sun, float intensity, float exposure, Color tint, float ambient)
            {
                this.pitch = pitch; this.yaw = yaw; this.sun = sun; this.intensity = intensity;
                this.exposure = exposure; this.tint = tint; this.ambient = ambient;
            }
        }

        private static readonly Preset[] Presets =
        {
            new Preset(24f, 110f, new Color(1f, 0.86f, 0.70f), 1.30f, 0.90f, new Color(0.55f, 0.50f, 0.46f), 0.95f), // 1 morning
            new Preset(58f, 170f, new Color(1f, 0.97f, 0.92f), 1.60f, 1.00f, new Color(0.50f, 0.50f, 0.50f), 1.00f), // 2 noon
            new Preset(40f, 215f, new Color(1f, 0.93f, 0.82f), 1.45f, 0.95f, new Color(0.52f, 0.50f, 0.47f), 0.95f), // 3 afternoon
            new Preset(14f, 250f, new Color(1f, 0.68f, 0.42f), 1.20f, 0.75f, new Color(0.56f, 0.46f, 0.38f), 0.80f), // 4 golden hour
            new Preset( 4f, 262f, new Color(0.9f, 0.45f, 0.35f), 0.50f, 0.35f, new Color(0.45f, 0.36f, 0.42f), 0.55f), // 5 dusk
            new Preset(35f, 200f, new Color(0.55f, 0.65f, 1f), 0.12f, 0.06f, new Color(0.35f, 0.40f, 0.55f), 0.35f), // 6 night (moonlight)
        };

        private static Material originalSky; // the scene's own skybox (never edited)
        private static Material skyCopy;

        public static void Apply(int chapter)
        {
            int i = Mathf.Clamp(chapter, 1, Presets.Length) - 1;
            Preset p = Presets[i];

            Light sun = FindSun();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(p.pitch, p.yaw, 0f);
                sun.color = p.sun;
                sun.intensity = p.intensity;
                sun.shadowStrength = chapter >= 6 ? 0.5f : 1f;
            }

            Material sky = RenderSettings.skybox;
            if (sky != null)
            {
                if (sky != skyCopy) { originalSky = sky; skyCopy = new Material(sky) { name = sky.name + " (DayCycle)" }; }
                if (skyCopy.HasProperty("_Exposure"))
                {
                    float baseExposure = originalSky.HasProperty("_Exposure") ? originalSky.GetFloat("_Exposure") : 1f;
                    skyCopy.SetFloat("_Exposure", baseExposure * p.exposure);
                }
                if (skyCopy.HasProperty("_Tint")) skyCopy.SetColor("_Tint", p.tint);
                RenderSettings.skybox = skyCopy;
            }
            RenderSettings.ambientIntensity = p.ambient;
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.3f, 1f, p.ambient);
            DynamicGI.UpdateEnvironment();
        }

        private static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (Light l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) return l;
            return null;
        }
    }
}
