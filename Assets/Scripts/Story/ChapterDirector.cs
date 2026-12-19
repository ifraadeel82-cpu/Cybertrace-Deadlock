using System.Collections;
using UnityEngine;
using Cybertrace.Core;
using Cybertrace.Gameplay;

namespace Cybertrace.Story
{
    /// <summary>
    /// Base class for one chapter's story script. ChapterSequencer calls Run() for each chapter in order.
    /// </summary>
    public abstract class ChapterDirector : MonoBehaviour
    {
        [Tooltip("Chapter number (1, 2, ...).")]
        [SerializeField] protected int chapterNumber = 1;
        [Tooltip("Where the player stands when this chapter is started from a save (or for testing).")]
        [SerializeField] protected Transform startPoint;
        [Tooltip("Testing only: evidence given when starting directly at this chapter without a save.")]
        [SerializeField] protected string[] earlierEvidence = new string[0];
        [Tooltip("Testing only: story flags set when starting directly at this chapter without a save.")]
        [SerializeField] protected string[] earlierFlags = new string[0];
        [Tooltip("Scene loaded when this chapter ends (e.g. Chapter 2 -> ServerRoom). Empty = the next chapter in this scene.")]
        [SerializeField] protected string sceneAfter = "";

        public int ChapterNumber => chapterNumber;
        public string SceneAfter => sceneAfter;

        /// <summary>The whole chapter, step by step.</summary>
        public abstract IEnumerator Run(bool startedFromSave);

        /// <summary>Gives the evidence/flags earlier chapters would have given (testing without a save).</summary>
        public void GrantEarlierProgress()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.LoadCollected(earlierEvidence);
            StoryFlags.Load(earlierFlags);
        }

        public Transform StartPoint => startPoint;

        protected virtual void OnDestroy()
        {
            UIFocus.Close(this);
        }
    }
}
