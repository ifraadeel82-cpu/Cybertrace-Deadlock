using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cybertrace.Core
{
    /// <summary>
    /// Lighter graphics on a real phone so the game stays smooth (called by TouchControls).
    /// Skipped in the Unity editor, so the project's URP asset is never changed on disk.
    /// </summary>
    public static class MobileSettings
    {
        /// <summary>Runs before the first scene on a phone: lock the game to landscape (either way round).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LockLandscape()
        {
            if (!Application.isMobilePlatform || Application.isEditor) return;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft; // turn now, even if the phone is held upright
            Screen.orientation = ScreenOrientation.AutoRotation;  // then allow both landscape sides
        }

        public static void Apply()
        {
            if (Application.isEditor) return;

            Application.targetFrameRate = 60;               // Android defaults to 30
            Screen.sleepTimeout = SleepTimeout.NeverSleep;  // screen stays on during cutscenes and dialogue

            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.renderScale = 0.8f;                         // draw 80% of the pixels, then scale up
            urp.shadowDistance = Mathf.Min(urp.shadowDistance, 30f);
            urp.msaaSampleCount = 1;
        }
    }
}
