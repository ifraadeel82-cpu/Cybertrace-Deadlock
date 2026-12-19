using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>
    /// Keeps track of which menus are open (journal, dialogue, computer, pause...).
    /// While ANY is open, PlayerControlGate freezes the player and shows the cursor.
    /// A static class because there is only ever one "is a menu open?" answer.
    /// </summary>
    public static class UIFocus
    {
        private static readonly HashSet<object> openOwners = new HashSet<object>();

        public static bool IsAnyOpen => openOwners.Count > 0;

        /// <summary>Frame number of the last open/close. Stops one key press from closing AND re-opening something.</summary>
        public static int LastChangedFrame { get; private set; } = -1;

        /// <summary>Fires with true when the first menu opens, false when the last one closes.</summary>
        public static event Action<bool> Changed;

        public static void Open(object owner)
        {
            if (owner == null || !openOwners.Add(owner)) return;
            LastChangedFrame = Time.frameCount;
            Changed?.Invoke(true);
        }

        public static void Close(object owner)
        {
            if (owner == null || !openOwners.Remove(owner)) return;
            LastChangedFrame = Time.frameCount;
            Changed?.Invoke(IsAnyOpen);
        }

        public static bool IsOpen(object owner) => owner != null && openOwners.Contains(owner);

        // Clears leftovers between Play sessions (needed if "Enter Play Mode Options" skip domain reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            openOwners.Clear();
            Changed = null;
            LastChangedFrame = -1;
        }
    }
}
