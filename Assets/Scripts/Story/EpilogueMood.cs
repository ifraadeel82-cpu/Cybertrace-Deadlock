using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cybertrace.Core;

namespace Cybertrace.Story
{
    /// <summary>
    /// The mood of Alex's farewell (added at runtime by EpilogueDirector, nothing to set up):
    /// a soft sad piano and the picture slowly losing its colour (no rain: the user asked for none).
    /// The music is in Assets/Resources/Audio (CC0, see Assets/Audio/LICENSE.txt).
    /// </summary>
    public class EpilogueMood : MonoBehaviour
    {
        private AudioSource music;
        private Volume grade;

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
