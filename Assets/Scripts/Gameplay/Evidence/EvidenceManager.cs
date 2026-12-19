using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Remembers which evidence the player has collected.
    /// Singleton: one per scene, reachable from anywhere as EvidenceManager.Instance.
    /// Other scripts listen to EvidenceCollected (journal, notifications, chapter script).
    /// </summary>
    [DefaultExecutionOrder(-100)] // exists before ChapterSequencer restores a save
    public class EvidenceManager : MonoBehaviour
    {
        public static EvidenceManager Instance { get; private set; }

        [Tooltip("Every evidence asset in the game, so saved IDs can be turned back into evidence.")]
        [SerializeField] private EvidenceData[] allEvidence;

        private readonly List<EvidenceData> collected = new List<EvidenceData>();

        public IReadOnlyList<EvidenceData> Collected => collected;

        public event Action<EvidenceData> EvidenceCollected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool Has(string id) => collected.Exists(e => e.id == id);

        public void Collect(EvidenceData evidence)
        {
            if (evidence == null || Has(evidence.id)) return;
            collected.Add(evidence);
            EvidenceCollected?.Invoke(evidence);
        }

        public int CountCollected(IEnumerable<string> ids)
        {
            int count = 0;
            foreach (string id in ids) if (Has(id)) count++;
            return count;
        }

        public List<string> GetCollectedIds() => collected.ConvertAll(e => e.id);

        /// <summary>Restores evidence from a save file (no notifications).</summary>
        public void LoadCollected(IEnumerable<string> ids)
        {
            collected.Clear();
            if (ids == null || allEvidence == null) return;
            foreach (string id in ids)
            {
                EvidenceData data = Array.Find(allEvidence, e => e != null && e.id == id);
                if (data != null && !collected.Contains(data)) collected.Add(data);
            }
        }
    }
}
