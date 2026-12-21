using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// The security checkpoint's video wall: live pictures from small cameras in every room of the building.
    /// Each camera draws into its own RenderTexture, shown on one screen of the wall. To stay cheap (also on Android)
    /// only two cameras draw per frame, in turn, and only while Alex is near the wall; otherwise the screens keep their
    /// last picture. Set up by Apply Polish (HQ); the cameras are children of CCTV_Cameras.
    /// Viva: RenderTexture + round-robin camera rendering, a classic CCTV technique in games.
    /// </summary>
    public class CctvWall : MonoBehaviour
    {
        public Camera[] cameras;
        public Renderer[] screens;
        [SerializeField] private Vector2Int resolution = new Vector2Int(384, 216);
        [SerializeField] private float activeDistance = 11f;
        [SerializeField] private int camerasPerFrame = 2;

        private Transform player;
        private int next;
        private bool firstFrame = true;

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            if (Application.isMobilePlatform) // phones: smaller pictures, one camera per frame
            {
                resolution = new Vector2Int(256, 144);
                camerasPerFrame = 1;
            }
            int n = Mathf.Min(cameras.Length, screens.Length);
            for (int i = 0; i < n; i++)
            {
                if (cameras[i] == null || screens[i] == null) continue;
                RenderTexture rt = new RenderTexture(resolution.x, resolution.y, 16) { name = "CCTV_" + i };
                cameras[i].targetTexture = rt;
                cameras[i].enabled = false;
                UniversalAdditionalCameraData data = cameras[i].GetComponent<UniversalAdditionalCameraData>();
                if (data == null) data = cameras[i].gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderShadows = false;          // cheap pictures: no shadows, no post-processing
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
                Material m = new Material(screens[i].sharedMaterial) { name = "CCTV_Screen_" + i };
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", rt);
                m.mainTexture = rt;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.78f, 0.86f, 0.82f)); // slight CCTV tint
                screens[i].material = m;
            }
        }

        private void Update()
        {
            int n = Mathf.Min(cameras.Length, screens.Length);
            if (n == 0) return;
            for (int i = 0; i < n; i++) if (cameras[i] != null) cameras[i].enabled = false;

            if (firstFrame) // every screen gets a picture once at the start
            {
                firstFrame = false;
                for (int i = 0; i < n; i++) if (cameras[i] != null) cameras[i].enabled = true;
                return;
            }
            if (player != null && (player.position - transform.position).sqrMagnitude > activeDistance * activeDistance) return;
            for (int k = 0; k < camerasPerFrame; k++)
            {
                next = (next + 1) % n;
                if (cameras[next] != null) cameras[next].enabled = true; // drawn this frame, switched off next frame
            }
        }

        private void OnDestroy()
        {
            foreach (Camera c in cameras)
                if (c != null && c.targetTexture != null) { RenderTexture rt = c.targetTexture; c.targetTexture = null; rt.Release(); Destroy(rt); }
        }
    }
}
