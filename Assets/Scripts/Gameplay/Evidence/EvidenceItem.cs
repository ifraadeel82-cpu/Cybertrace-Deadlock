using UnityEngine;
using UnityEngine.Events;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// A physical clue in the world (USB, note, broken glass).
    /// E opens the inspect view; choosing Collect adds it to the journal.
    /// </summary>
    public class EvidenceItem : Interactable
    {
        [SerializeField] private EvidenceData evidence;
        [Tooltip("Hide the object after collecting (USB, note). Leave off for things that stay (broken glass).")]
        [SerializeField] private bool hideWhenCollected = true;
        [SerializeField] private UnityEvent onCollected;

        public EvidenceData Evidence => evidence;

        private bool IsCollected =>
            evidence != null && EvidenceManager.Instance != null && EvidenceManager.Instance.Has(evidence.id);

        public override string PromptText =>
            string.IsNullOrEmpty(displayName) && evidence != null ? actionLabel + " " + evidence.title : base.PromptText;

        public override bool CanInteract => base.CanInteract && evidence != null && !IsCollected;

        private void Start()
        {
            // Already collected in a loaded save? Then remove it from the world.
            if (IsCollected && hideWhenCollected) gameObject.SetActive(false);
        }

        public override void Interact(Player.PlayerInteractor interactor)
        {
            if (EvidenceInspectUI.Instance == null)
            {
                Debug.LogWarning("CYBERTRACE: no EvidenceInspectUI in scene. Run CYBERTRACE > Add Gameplay Systems.");
                return;
            }
            EvidenceInspectUI.Instance.Show(evidence, Collect);
        }

        private void Collect()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.Collect(evidence);
            onCollected?.Invoke();
            if (hideWhenCollected) gameObject.SetActive(false);
        }
    }
}
