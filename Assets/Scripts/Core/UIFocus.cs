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
        // Ordered: the last item is the menu on top (e.g. a puzzle opened over a computer).
        private static readonly List<object> openOwners = new List<object>();

        public static bool IsAnyOpen => openOwners.Count > 0;

        /// <summary>Frame number of the last open/close. Stops one key press from closing AND re-opening something.</summary>
        public static int LastChangedFrame { get; private set; } = -1;

        /// <summary>Fires with true when the first menu opens, false when the last one closes.</summary>
        public static event Action<bool> Changed;

        /// <summary>Fires on every open/close (any menu), e.g. so the music can follow the top menu.</summary>
        public static event Action OwnersChanged;

        /// <summary>The open menus, oldest first (the last one is on top).</summary>
        public static IReadOnlyList<object> OpenOwners => openOwners;

        public static void Open(object owner)
        {
            if (owner == null || openOwners.Contains(owner)) return;
            openOwners.Add(owner);
            LastChangedFrame = Time.frameCount;
            Changed?.Invoke(true);
            OwnersChanged?.Invoke();
        }

        public static void Close(object owner)
        {
            if (owner == null || !openOwners.Remove(owner)) return;
            LastChangedFrame = Time.frameCount;
            Changed?.Invoke(IsAnyOpen);
            OwnersChanged?.Invoke();
        }

        public static bool IsOpen(object owner) => owner != null && openOwners.Contains(owner);

        /// <summary>True if this menu is the top one, so it alone should react to keys like Tab/E.</summary>
        public static bool IsTop(object owner) => openOwners.Count > 0 && ReferenceEquals(openOwners[openOwners.Count - 1], owner);

        /// <summary>Removes menus whose object was destroyed (their scene was unloaded). Called after every scene load.</summary>
        public static void PruneDestroyed()
        {
            int removed = openOwners.RemoveAll(o => o is UnityEngine.Object u && u == null);
            if (removed == 0) return;
            LastChangedFrame = Time.frameCount;
            Changed?.Invoke(IsAnyOpen);
            OwnersChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookSceneLoads()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => PruneDestroyed();

        // Clears leftovers between Play sessions (needed if "Enter Play Mode Options" skip domain reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            openOwners.Clear();
            Changed = null;
            OwnersChanged = null;
            LastChangedFrame = -1;
        }
    }
}
