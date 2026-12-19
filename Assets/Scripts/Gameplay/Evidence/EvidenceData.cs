using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// One piece of evidence (E01, E02...) stored as an asset file.
    /// Create: right-click in Project > Create > CYBERTRACE > Evidence.
    /// Using a ScriptableObject keeps story text out of the code and editable in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "E00_Evidence", menuName = "CYBERTRACE/Evidence")]
    public class EvidenceData : ScriptableObject
    {
        [Tooltip("Must match the evidence register, e.g. E01.")]
        public string id = "E00";
        public string title = "Evidence";
        public int chapter = 1;
        public string foundIn = "";
        [TextArea(2, 4)] public string summary = "";
        [Tooltip("What the player reads when inspecting (note text, records, etc.).")]
        [TextArea(4, 14)] public string readableText = "";
        [Tooltip("Optional picture shown in the inspect view and journal.")]
        public Sprite photo;

        public string DisplayName => id + " \u2014 " + title;
    }
}
