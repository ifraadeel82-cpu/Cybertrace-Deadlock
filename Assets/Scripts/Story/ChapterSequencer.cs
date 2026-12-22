using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cybertrace.Core;
using Cybertrace.Gameplay;
using Cybertrace.UI;

namespace Cybertrace.Story
{
    /// <summary>
    /// Runs the chapters in this scene one after another (Chapter 1, then 2, ...).
    /// Can start at a later chapter: from the save file ("Continue"), or for testing.
    /// </summary>
    [DefaultExecutionOrder(-50)] // restore the save before evidence objects run Start()
    public class ChapterSequencer : MonoBehaviour
    {
        /// <summary>Set by the main menu's Continue button before loading the scene.</summary>
        public static bool ContinueFromSave;

        /// <summary>Set by the main menu's Chapter Select (0 = none): start at this chapter.</summary>
        public static int RequestedChapter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ContinueFromSave = false;
            RequestedChapter = 0;
        }

        [SerializeField] private ChapterDirector[] chapters = new ChapterDirector[0];
        [Tooltip("Testing: start at this chapter number (0 = normal: first chapter in this scene, or the save when continuing).")]
        [SerializeField] private int testStartChapter = 0;
        [SerializeField] private Transform player;
        [Tooltip("Scene loaded after the last chapter here (must be in Build Settings). Empty = stay.")]
        [SerializeField] private string nextSceneName = "";

        private int startIndex;
        private bool fromSave;

        private void Awake()
        {
            if (chapters.Length == 0 || chapters[0] == null) return;
            SaveData save = SaveSystem.Load();

            // Default: the first chapter in this scene (1 in Headquarters, 3 in ServerRoom...).
            // Coming from the previous scene (or Continue): always the save, so a Test Start Chapter left in this scene
            // can never break the chapter-by-chapter play-through. Test Start Chapter only applies when you press Play here.
            int startChapter = chapters[0].ChapterNumber;
            if (RequestedChapter > 0) startChapter = RequestedChapter;
            else if (ContinueFromSave && save != null) startChapter = save.chapter;
            else if (testStartChapter > 0) startChapter = testStartChapter;
            ContinueFromSave = false;
            RequestedChapter = 0;

            startIndex = 0;
            for (int i = 0; i < chapters.Length; i++)
                if (chapters[i] != null && chapters[i].ChapterNumber == startChapter) startIndex = i;
            startChapter = chapters[startIndex].ChapterNumber;
            fromSave = startChapter > 1;

            if (fromSave)
            {
                // A save for this chapter? Use it. Otherwise fake the earlier chapters (testing).
                if (save != null && save.chapter == startChapter)
                {
                    if (EvidenceManager.Instance != null) EvidenceManager.Instance.LoadCollected(save.evidenceIds);
                    StoryFlags.Load(save.flags);
                }
                else chapters[startIndex].GrantEarlierProgress();
                MovePlayerTo(chapters[startIndex].StartPoint); // before PlayerLook reads the facing in Start()
            }
        }

        private IEnumerator Start()
        {
            yield return null; // let every UI script finish Awake/Start

            for (int i = startIndex; i < chapters.Length; i++)
            {
                if (chapters[i] == null) continue;
                ShowAdriansBody(chapters[i].ChapterNumber == 1);
                DayCycle.Apply(chapters[i].ChapterNumber); // one day: morning -> night
                yield return chapters[i].Run(fromSave && i == startIndex);

                // This chapter continues in another scene (e.g. Chapter 2 -> ServerRoom)?
                if (TryLoad(chapters[i].SceneAfter)) yield break;
            }

            // Next scene after the last chapter here: it continues from the save we just made.
            if (TryLoad(nextSceneName)) yield break;

            // Nothing left yet.
            if (CinematicTextUI.Instance != null) CinematicTextUI.Instance.Hide();
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeIn(1f);
            Objectives.Set("To be continued. Feel free to look around.");
        }

        private GameObject adriansBody;

        /// <summary>
        /// Adrian's body is only in his office during Chapter 1 (the crime scene). From Chapter 2 on it has been taken
        /// away, so it is hidden (the crime tape stays: the office is still a sealed scene).
        /// </summary>
        private void ShowAdriansBody(bool show)
        {
            if (adriansBody == null) adriansBody = GameObject.Find("AdrianCross_BodySpot");
            if (adriansBody != null) adriansBody.SetActive(show);
        }

        private static bool TryLoad(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
            ContinueFromSave = true;
            LoadingScreen.Load(sceneName); // "case file" loading screen while the next scene loads
            return true;
        }

        private void MovePlayerTo(Transform point)
        {
            if (player == null || point == null) return;
            // CharacterController overrides position changes while enabled, so switch it off briefly.
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.SetPositionAndRotation(point.position, point.rotation);
            if (cc != null) cc.enabled = true;
        }
    }
}
