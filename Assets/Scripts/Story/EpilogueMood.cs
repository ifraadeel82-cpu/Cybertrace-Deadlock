using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cybertrace.Core;

namespace Cybertrace.Story
{
    /// <summary>
    /// The mood of Alex's farewell (added at runtime by EpilogueDirector, nothing to set up):
    /// night rain around the camera with its sound, a soft sad piano, and the picture slowly losing its colour.
    /// Sounds are in Assets/Resources/Audio (CC0, see Assets/Audio/LICENSE.txt).
    /// </summary>
    public class EpilogueMood : MonoBehaviour
    {
        private AudioSource music, rain;
        private ParticleSystem drops;
        private Volume grade;
        private Transform follow;

        public void StartRain()
        {
            Camera cam = Camera.main;
            follow = cam != null ? cam.transform : null;

            rain = gameObject.AddComponent<AudioSource>();
            rain.clip = Resources.Load<AudioClip>("Audio/rain_city_loop");
            rain.loop = true;
            rain.spatialBlend = 0f;
            rain.volume = 0f;
            if (rain.clip != null) { rain.Play(); StartCoroutine(Fade(rain, 0.55f, 3f)); }

            GameObject go = new GameObject("Epilogue_Rain");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // emit downwards
            drops = go.AddComponent<ParticleSystem>();
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 13f;
            main.startSize = 0.018f;
            main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.32f);
            main.maxParticles = Application.isMobilePlatform ? 700 : 1800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = drops.emission;
            emission.rateOverTime = Application.isMobilePlatform ? 550 : 1400;
            var shape = drops.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 18f, 0.2f);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                Material m = new Material(shader);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetColor("_BaseColor", Color.white);
                r.sharedMaterial = m;
            }
            drops.Play();
        }

        /// <summary>The sad piano, fading in (the game's mood music is switched off first).</summary>
        public void StartMusic(float volume = 0.6f, float seconds = 4f)
        {
            MusicManager.SetBase(MusicMood.None);
            music = gameObject.AddComponent<AudioSource>();
            music.clip = Resources.Load<AudioClip>("Audio/music_farewell");
            music.spatialBlend = 0f;
            music.volume = 0f;
            music.ignoreListenerPause = true;
            if (music.clip == null) return;
            music.Play();
            StartCoroutine(Fade(music, volume * GameSettings.MusicVolume, seconds));
        }

        /// <summary>Colour drains slowly from the picture, darker edges (a global post-processing volume made in code).</summary>
        public void StartGrade(float seconds)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-45f);
            color.postExposure.Override(-0.15f);
            color.contrast.Override(10f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.45f);
            vignette.smoothness.Override(0.5f);
            grade = gameObject.AddComponent<Volume>();
            grade.isGlobal = true;
            grade.priority = 100f;
            grade.sharedProfile = profile;
            grade.weight = 0f;
            StartCoroutine(Weight(seconds));
        }

        public void FadeOutAll(float seconds)
        {
            if (music != null) StartCoroutine(Fade(music, 0f, seconds));
            if (rain != null) StartCoroutine(Fade(rain, 0f, seconds));
        }

        private void LateUpdate()
        {
            if (drops != null && follow != null) drops.transform.position = follow.position + Vector3.up * 7f;
        }

        private IEnumerator Weight(float seconds)
        {
            for (float t = 0f; t < seconds && grade != null; t += Time.unscaledDeltaTime)
            {
                grade.weight = Mathf.SmoothStep(0f, 1f, t / seconds);
                yield return null;
            }
            if (grade != null) grade.weight = 1f;
        }

        private static IEnumerator Fade(AudioSource source, float to, float seconds)
        {
            float from = source.volume;
            for (float t = 0f; t < seconds && source != null; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            if (source != null) source.volume = to;
        }
    }
}
