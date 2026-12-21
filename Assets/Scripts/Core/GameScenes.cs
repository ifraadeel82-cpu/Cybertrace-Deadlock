namespace Cybertrace.Core
{
    /// <summary>Scene names and which scene each chapter is played in (used by the main menu and loading screen).</summary>
    public static class GameScenes
    {
        public const string MainMenu = "MainMenu";
        public const string Headquarters = "Headquarters";
        public const string ServerRoom = "ServerRoom";
        public const string AILab = "AILab";

        /// <summary>Chapters 1, 2, 4 and the epilogue (6) are in Headquarters, 3 in the Server Room, 5 in the AI Lab.</summary>
        public static string ForChapter(int chapter)
        {
            switch (chapter)
            {
                case 3: return ServerRoom;
                case 5: return AILab;
                default: return Headquarters;
            }
        }

        /// <summary>Chapter names from the story document.</summary>
        public static readonly string[] ChapterTitles =
        {
            "",
            "THE DEAD CEO",
            "THE ENCRYPTED TRUTH",
            "THE NETWORK GHOST",
            "THE BETRAYAL",
            "DEADLOCK: THE FINAL TRUTH",
            "EPILOGUE",
        };

        public static string ChapterName(int chapter) =>
            chapter >= 6 ? "EPILOGUE" : $"CHAPTER {chapter}  \u2014  {ChapterTitles[UnityEngine.Mathf.Clamp(chapter, 1, 5)]}";
    }
}
