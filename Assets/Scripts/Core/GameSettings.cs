using System;
using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>
    /// Player options from the main menu's Settings, saved with PlayerPrefs (works on PC and Android).
    /// MusicManager, PlayerInputHandler and the AudioListener read them.
    /// </summary>
    public static class GameSettings
    {
        public static event Action Changed;

        /// <summary>All game sound (0..1).</summary>
        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("set_master", 1f);
            set { PlayerPrefs.SetFloat("set_master", Mathf.Clamp01(value)); AudioListener.volume = MasterVolume; Changed?.Invoke(); }
        }

        /// <summary>Music only (0..1), on top of the master volume.</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("set_music", 1f);
            set { PlayerPrefs.SetFloat("set_music", Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        /// <summary>Look speed multiplier (mouse, stick and touch), 0.3..2.5.</summary>
        public static float LookSensitivity
        {
            get => PlayerPrefs.GetFloat("set_look", 1f);
            set { PlayerPrefs.SetFloat("set_look", Mathf.Clamp(value, 0.3f, 2.5f)); Changed?.Invoke(); }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt("set_invert", 0) == 1;
            set { PlayerPrefs.SetInt("set_invert", value ? 1 : 0); Changed?.Invoke(); }
        }

        public static void SaveNow() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyAtStart() => AudioListener.volume = MasterVolume;
    }
}
