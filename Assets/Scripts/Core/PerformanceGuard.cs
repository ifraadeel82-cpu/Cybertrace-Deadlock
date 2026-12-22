using UnityEngine;

namespace Cybertrace.Core
{
    /// <summary>
    /// Keeps the frame rate smooth (lives on GameSystems).
    ///
    /// Lights marked "Baked" are free at runtime ONLY after Generate Lighting has finished. Before that
    /// (or after a rebuild, or while a bake is still running) Unity draws them as realtime lights, and with
    /// soft shadows every point light costs 6 shadow maps: the HQ asked for 228, which made the game lag.
    /// This turns shadows off on any such un-baked point/spot light, so play stays smooth either way.
    /// Once the lighting is baked the lights are skipped (nothing changes).
    ///
    /// Also: 60 fps cap on phones (battery, heat), no cap on PC.
    /// </summary>
    public class PerformanceGuard : MonoBehaviour
    {
        [Tooltip("Realtime point/spot lights that may still cast shadows (e.g. the desk lamp).")]
        [SerializeField] private int maxShadowedRealtimeLights = 2;
        [SerializeField] private int mobileFrameRate = 60;

        private void Awake()
        {
            if (Application.isMobilePlatform)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = mobileFrameRate;
            }

            int shadowed = 0, fixedCount = 0;
            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type != LightType.Point && light.type != LightType.Spot) continue;
                if (light.shadows == LightShadows.None) continue;

                bool bakedOnly = light.bakingOutput.lightmapBakeType == LightmapBakeType.Baked && light.bakingOutput.isBaked;
                if (bakedOnly) continue; // in the lightmap already: costs nothing now

                if (shadowed < maxShadowedRealtimeLights) { shadowed++; continue; }
                light.shadows = LightShadows.None;
                fixedCount++;
            }
            if (fixedCount > 0)
                Debug.Log($"CYBERTRACE: {fixedCount} un-baked lights drawn without shadows to keep the game smooth. " +
                          "Run Window > Rendering > Lighting > Generate Lighting (and wait for it to finish) for the full look.");
        }
    }
}
