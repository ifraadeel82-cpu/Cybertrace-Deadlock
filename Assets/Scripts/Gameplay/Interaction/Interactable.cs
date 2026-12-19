using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Base class for anything the player can use with E: evidence, people, computers, doors.
    /// Needs a Collider on the same object (or a child) so the interaction raycast can hit it.
    /// "abstract" means it is never used directly; EvidenceItem, DialogueTrigger etc. extend it.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Verb shown in the prompt, e.g. Inspect, Talk to, Use.")]
        [SerializeField] protected string actionLabel = "Inspect";
        [Tooltip("Name shown in the prompt. Leave empty to use the default.")]
        [SerializeField] protected string displayName = "";

        public virtual string PromptText =>
            string.IsNullOrEmpty(displayName) ? actionLabel : actionLabel + " " + displayName;

        public virtual bool CanInteract => isActiveAndEnabled;

        public abstract void Interact(Player.PlayerInteractor interactor);
    }
}
