using System;
using UnityEngine;
using Cybertrace.UI;

namespace Cybertrace.Gameplay
{
    /// <summary>One file/app on a computer screen.</summary>
    [Serializable]
    public class TerminalEntry
    {
        public string title = "File";
        [TextArea(4, 16)] public string content = "";
        [Tooltip("If set, the entry is locked until this evidence ID is collected (e.g. E01 for the USB).")]
        public string requiresEvidenceId = "";
        [TextArea(1, 3)] public string lockedText = "ACCESS DENIED";
        [Tooltip("Evidence collected when this entry is opened (e.g. E04 login history).")]
        public EvidenceData grantsEvidence;
        [Tooltip("Story flag set when opened (e.g. ch1_usb_email_read).")]
        public string setsFlag = "";

        [Header("Chapter 2+ options")]
        [Tooltip("If set, the entry is locked until this story flag is set.")]
        public string requiresFlag = "";
        [Tooltip("If set, opening the entry first asks the chapter script to run this puzzle (e.g. ch2_caesar).")]
        public string puzzleId = "";
        [Tooltip("If set, a hacker message takes over the screen a moment after opening this entry (once).")]
        [TextArea(2, 4)] public string intrusionText = "";
        [Tooltip("Story flag set when the hacker message appears (e.g. ch2_intrusion_seen).")]
        public string intrusionSetsFlag = "";
    }

    /// <summary>
    /// A computer the player can use (CEO computer, security terminal).
    /// E opens a simulated desktop showing its entries.
    /// </summary>
    public class ComputerTerminal : Interactable
    {
        [SerializeField] private string terminalName = "NEXUS WORKSTATION";
        [SerializeField] private string userName = "";
        [SerializeField] private TerminalEntry[] entries = new TerminalEntry[0];

        public string TerminalName => terminalName;
        public string UserName => userName;
        public TerminalEntry[] Entries => entries;

        private void Reset()
        {
            actionLabel = "Use";
            displayName = "computer";
        }

        public override void Interact(Player.PlayerInteractor interactor)
        {
            if (ComputerUI.Instance == null)
            {
                Debug.LogWarning("CYBERTRACE: no ComputerUI in scene. Run CYBERTRACE > Add Gameplay Systems.");
                return;
            }
            ComputerUI.Instance.Open(this);
        }
    }
}
