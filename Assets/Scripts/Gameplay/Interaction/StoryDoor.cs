using System.Collections;
using UnityEngine;
using Cybertrace.Core;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// A sliding door that stays locked until a story flag is set (e.g. "ch1_complete").
    /// Locked: E shows "Access restricted". Unlocked: the panel slides open and stops blocking.
    /// </summary>
    public class StoryDoor : Interactable
    {
        [Tooltip("Door opens when this story flag is set.")]
        [SerializeField] private string unlockFlag = "ch1_complete";
        [Tooltip("The moving glass panel (its collider blocks the doorway while locked).")]
        [SerializeField] private Transform panel;
        [Tooltip("How far the panel slides, in the door's local space.")]
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 1.4f);
        [SerializeField] private float openSeconds = 1.2f;
        [SerializeField] private AudioClip openSound;
        [Tooltip("Open from the start (a story event can still close and lock it, e.g. the Chapter 3 lockdown).")]
        [SerializeField] private bool startOpen = false;

        private bool open;
        private Vector3? closedPosition;

        public override string PromptText => displayName + "  <color=#DB3845>(locked)</color>";
        public override bool CanInteract => base.CanInteract && !open;

        private void OnEnable()
        {
            StoryFlags.FlagSet += OnFlag;
        }

        private void OnDisable()
        {
            StoryFlags.FlagSet -= OnFlag;
        }

        private void Awake()
        {
            if (panel != null) closedPosition = panel.localPosition;
        }

        private void Start()
        {
            if (startOpen || StoryFlags.Has(unlockFlag)) Open(instant: true);
        }

        private void OnFlag(string flag)
        {
            if (flag == unlockFlag) Open(instant: false);
        }

        public override void Interact(Player.PlayerInteractor interactor)
        {
            if (NotificationUI.Instance != null)
                NotificationUI.Instance.Show("ACCESS RESTRICTED", displayName + " is locked for now.");
        }

        public void Open(bool instant) => SetOpen(true, instant);

        /// <summary>Story lockdown: slides the door shut and locks it (until Open is called again).</summary>
        public void CloseAndLock(bool instant) => SetOpen(false, instant);

        private void SetOpen(bool value, bool instant)
        {
            if (open == value) return;
            open = value;
            if (panel == null) return;
            StopAllCoroutines();
            if (closedPosition == null) closedPosition = panel.localPosition;
            Vector3 end = closedPosition.Value + (value ? openOffset : Vector3.zero);
            if (instant) panel.localPosition = end;
            else StartCoroutine(Slide(end));
        }

        private IEnumerator Slide(Vector3 end)
        {
            if (openSound != null) AudioSource.PlayClipAtPoint(openSound, transform.position, 0.7f);
            Vector3 start = panel.localPosition;
            for (float t = 0f; t < openSeconds; t += Time.deltaTime)
            {
                panel.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / openSeconds));
                yield return null;
            }
            panel.localPosition = end;
        }
    }
}
