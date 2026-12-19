using System;
using UnityEngine;

namespace Cybertrace.Gameplay
{
    [Serializable]
    public class DialogueLine
    {
        public string speaker = "";
        [TextArea(2, 5)] public string text = "";
        [Tooltip("Spoken line (filled by CYBERTRACE > Link Voice Lines). Empty = text only.")]
        public AudioClip voice;
    }

    /// <summary>
    /// A conversation stored as an asset (speaker + line, in order).
    /// Create: right-click in Project > Create > CYBERTRACE > Dialogue.
    /// </summary>
    [CreateAssetMenu(fileName = "DLG_New", menuName = "CYBERTRACE/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        public DialogueLine[] lines = new DialogueLine[0];
    }
}
