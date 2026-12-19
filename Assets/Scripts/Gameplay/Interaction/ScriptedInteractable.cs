using System;
using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// An interactable whose prompt and action are set from code by the chapter script,
    /// e.g. "Talk to Ethan" first, later "Show evidence to Ethan".
    /// With no action set, it can't be used (no prompt shown).
    /// </summary>
    public class ScriptedInteractable : Interactable
    {
        private Action action;

        public override bool CanInteract => base.CanInteract && action != null;

        /// <summary>Set what pressing E does. Pass null to make it unusable.</summary>
        public void SetAction(string verb, string name, Action onInteract)
        {
            actionLabel = verb;
            displayName = name;
            action = onInteract;
        }

        public void ClearAction() => action = null;

        public override void Interact(Player.PlayerInteractor interactor)
        {
            Action toRun = action;
            toRun?.Invoke();
        }
    }
}
