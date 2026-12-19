using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>
    /// Named on/off facts about story progress, e.g. "ch1_usb_email_read".
    /// Computers, dialogue and doors set them; chapter scripts wait for them. Saved with the game.
    /// </summary>
    public static class StoryFlags
    {
        private static readonly HashSet<string> flags = new HashSet<string>();

        public static event Action<string> FlagSet;

        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

        public static void Set(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
            FlagSet?.Invoke(flag);
        }

        public static List<string> GetAll() => new List<string>(flags);

        public static void Load(IEnumerable<string> saved)
        {
            flags.Clear();
            if (saved == null) return;
            foreach (string f in saved) flags.Add(f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            flags.Clear();
            FlagSet = null;
        }
    }
}
