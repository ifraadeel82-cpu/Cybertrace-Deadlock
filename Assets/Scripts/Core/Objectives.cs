using System;
using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>Holds the current objective text. ObjectiveUI listens and displays it.</summary>
    public static class Objectives
    {
        public static string Current { get; private set; } = "";

        public static event Action<string> Changed;

        public static void Set(string objective)
        {
            if (objective == Current) return;
            Current = objective ?? "";
            Changed?.Invoke(Current);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = "";
            Changed = null;
        }
    }
}
