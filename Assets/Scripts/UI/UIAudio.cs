using UnityEngine;

namespace Cybertrace.UI
{
    /// <summary>
    /// One place for interface sounds. Sits on the GameSystems object.
    /// Every button made by UIFactory gets a UIClickSound, which calls UIAudio.PlayClick().
    /// The AudioSource ignores pause, so menu clicks still sound while the game is paused.
    /// </summary>
    public class UIAudio : MonoBehaviour
    {
        public static UIAudio Instance { get; private set; }

        [SerializeField] private AudioClip clickSound;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.45f;

        private AudioSource source;

        private void Awake()
        {
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
            source.spatialBlend = 0f; // 2D: same volume wherever the player stands
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void PlayClick()
        {
            if (Instance == null || Instance.clickSound == null) return;
            Instance.source.PlayOneShot(Instance.clickSound, Instance.clickVolume);
        }
    }
}
