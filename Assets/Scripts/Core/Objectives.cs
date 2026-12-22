using System;

namespace Cybertrace.Core
{
    /// <summary>
    /// Holds the current objective text, plus where to go for it. ObjectiveUI shows the text;
    /// ObjectiveMarkerUI puts a marker on the first target that still needs doing.
    /// </summary>
    public static class Objectives
    {
        public static string Current { get; private set; } = "";

        /// <summary>
        /// Scene object names to guide the player to, in order. The marker shows the FIRST one that is still to do.
        /// "Name|E03" = skip once evidence E03 is collected; "Name|flag_a,flag_b" = skip once all those story flags are set.
        /// Objects that are hidden or can no longer be used (collected evidence, opened door) are skipped too.
        /// </summary>
        public static string[] Targets { get; private set; } = new string[0];

        public static event Action<string> Changed;

        public static void Set(string objective, params string[] targets)
        {
            objective = objective ?? "";
            targets = targets ?? new string[0];
            if (objective == Current && SameTargets(targets)) return;
            Current = objective;
            Targets = targets;
            Changed?.Invoke(Current);
        }

        private static bool SameTargets(string[] targets)
        {
            if (targets.Length != Targets.Length) return false;
            for (int i = 0; i < targets.Length; i++)
                if (targets[i] != Targets[i]) return false;
            return true;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = "";
            Targets = new string[0];
            Changed = null;
        }
    }
}
