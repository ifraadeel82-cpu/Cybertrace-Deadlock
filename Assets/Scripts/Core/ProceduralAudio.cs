using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>
    /// Small sound effects generated in code (no audio files needed): alarm siren, punch impact, dodge whoosh.
    /// AudioClip.Create + SetData writes raw samples (-1..1) at 44.1 kHz.
    /// A real clip in the profile replaces these if you have one.
    /// </summary>
    public static class ProceduralAudio
    {
        private const int Rate = 44100;
        private static AudioClip alarm, impact, whoosh, block;

        /// <summary>Two-tone facility alarm, 1.2 s, loops seamlessly.</summary>
        public static AudioClip Alarm()
        {
            if (alarm != null) return alarm;
            int n = (int)(Rate * 1.2f);
            float[] data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float freq = t < 0.6f ? 880f : 660f;           // high, then low
                phase += 2 * Mathf.PI * freq / Rate;
                float square = Mathf.Sign(Mathf.Sin((float)phase)) * 0.25f + Mathf.Sin((float)phase) * 0.25f;
                float edge = Mathf.Clamp01(Mathf.Min(t % 0.6f, 0.6f - t % 0.6f) * 60f); // no clicks between tones
                data[i] = square * edge * 0.6f;
            }
            alarm = Make("Proc_Alarm", data);
            return alarm;
        }

        /// <summary>Short low thump for a landed punch.</summary>
        public static AudioClip Impact()
        {
            if (impact != null) return impact;
            int n = (int)(Rate * 0.18f);
            float[] data = new float[n];
            var rng = new System.Random(3);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Exp(-t * 9f);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                low += (noise - low) * 0.08f;                         // simple low-pass filter
                float body = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(120f, 55f, t) * i / Rate);
                data[i] = (body * 0.7f + low * 2.2f) * env * 0.8f;
            }
            impact = Make("Proc_Impact", data);
            return impact;
        }

        /// <summary>Duller knock for a blocked punch.</summary>
        public static AudioClip Block()
        {
            if (block != null) return block;
            int n = (int)(Rate * 0.12f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                data[i] = Mathf.Sin(2 * Mathf.PI * 210f * i / Rate) * Mathf.Exp(-t * 14f) * 0.5f;
            }
            block = Make("Proc_Block", data);
            return block;
        }

        /// <summary>Airy whoosh for a dodge.</summary>
        public static AudioClip Whoosh()
        {
            if (whoosh != null) return whoosh;
            int n = (int)(Rate * 0.3f);
            float[] data = new float[n];
            var rng = new System.Random(5);
            float band = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                band += (noise - band) * Mathf.Lerp(0.05f, 0.3f, t);
                data[i] = band * Mathf.Sin(Mathf.PI * t) * 0.6f;
            }
            whoosh = Make("Proc_Whoosh", data);
            return whoosh;
        }

        private static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
