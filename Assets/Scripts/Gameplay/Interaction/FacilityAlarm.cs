using System.Collections;
using UnityEngine;
using Cybertrace.Core;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Chapter 3 lockdown effects: room lights flicker, then dim; red beacons spin; the siren loops.
    /// Room lights must be Mixed or Realtime (baked lights can't change at runtime).
    /// </summary>
    public class FacilityAlarm : MonoBehaviour
    {
        [SerializeField] private Light[] roomLights = new Light[0];
        [Tooltip("Red rotating beacon lights (start disabled).")]
        [SerializeField] private Light[] alarmLights = new Light[0];
        [SerializeField] private float beaconDegreesPerSecond = 240f;
        [Tooltip("Optional siren clip. Empty = a siren generated in code.")]
        [SerializeField] private AudioClip alarmClip;
        [SerializeField] private float dimmedLevel = 0.35f;

        private float[] baseIntensity;
        private AudioSource siren;
        private bool alarmOn;

        private void Awake()
        {
            baseIntensity = new float[roomLights.Length];
            for (int i = 0; i < roomLights.Length; i++) baseIntensity[i] = roomLights[i] != null ? roomLights[i].intensity : 0f;
            foreach (Light l in alarmLights) if (l != null) l.enabled = false;

            siren = gameObject.AddComponent<AudioSource>();
            siren.playOnAwake = false;
            siren.loop = true;
            siren.volume = 0.35f;
            siren.spatialBlend = 0f;
        }

        /// <summary>Lights stutter on and off, then settle dimmed.</summary>
        public IEnumerator Flicker(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                bool on = Random.value > 0.5f;
                SetRoomLevel(on ? Random.Range(0.4f, 1f) : 0f);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.18f));
            }
            SetRoomLevel(dimmedLevel);
        }

        public void SetAlarm(bool on)
        {
            alarmOn = on;
            foreach (Light l in alarmLights) if (l != null) l.enabled = on;
            if (on)
            {
                siren.clip = alarmClip != null ? alarmClip : ProceduralAudio.Alarm();
                siren.Play();
                MusicManager.Push(this, MusicMood.Tension);
            }
            else
            {
                siren.Stop();
                MusicManager.Pop(this);
            }
        }

        /// <summary>Quieter siren (e.g. during dialogue).</summary>
        public void SetSirenVolume(float volume) => siren.volume = volume;

        public void RestoreLights() => SetRoomLevel(1f);

        private void SetRoomLevel(float level)
        {
            for (int i = 0; i < roomLights.Length; i++)
                if (roomLights[i] != null) roomLights[i].intensity = baseIntensity[i] * level;
        }

        private void Update()
        {
            if (!alarmOn) return;
            foreach (Light l in alarmLights)
                if (l != null) l.transform.Rotate(0f, beaconDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
