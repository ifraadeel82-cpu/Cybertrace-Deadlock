using UnityEngine;
using UnityEngine.Events;
using Cybertrace.Core;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>Put on a character (receptionist, guard). E starts their conversation.</summary>
    public class DialogueTrigger : Interactable
    {
        [SerializeField] private DialogueData dialogue;
        [Tooltip("Optional: a different conversation after the first one.")]
        [SerializeField] private DialogueData repeatDialogue;
        [Tooltip("Story flag set when the first conversation ends (optional).")]
        [SerializeField] private string setFlagWhenDone = "";
        [SerializeField] private UnityEvent onFinished;

        private bool talkedOnce;

        private void Reset()
        {
            actionLabel = "Talk to";
        }

        public override bool CanInteract =>
            base.CanInteract && DialogueUI.Instance != null && !DialogueUI.Instance.IsPlaying &&
            (!talkedOnce || repeatDialogue != null);

        public override void Interact(Player.PlayerInteractor interactor)
        {
            DialogueData toPlay = talkedOnce && repeatDialogue != null ? repeatDialogue : dialogue;
            DialogueUI.Instance.Play(toPlay, () =>
            {
                if (!talkedOnce) StoryFlags.Set(setFlagWhenDone);
                talkedOnce = true;
                onFinished?.Invoke();
            });
        }

        /// <summary>Used by chapter scripts when they play this conversation automatically.</summary>
        public void MarkTalked() => talkedOnce = true;
    }
}
