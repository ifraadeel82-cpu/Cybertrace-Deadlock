using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// A monitor that shows a running system log: the log picture (a tall strip whose last line joins the first)
    /// slides up forever. Only the texture offset changes, so it costs nothing. Set up by Apply Polish.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class ScreenScroll : MonoBehaviour
    {
        [Tooltip("Screen heights per second (0.05 = a new line about every half second).")]
        public float speed = 0.02f;
        [Tooltip("How much of the strip's height the screen shows (set from the screen's shape).")]
        public float visible = 0.28f;

        private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        private Material material;
        private float offset;

        private void Start()
        {
            material = GetComponent<Renderer>().material; // own copy: each screen scrolls on its own
            offset = Random.value;                       // and shows a different part of the log
        }

        private void Update()
        {
            if (material == null) return;
            offset = Mathf.Repeat(offset + speed * Time.deltaTime, 1f);
            // Stepped by whole lines (64 lines in the strip) like a real terminal, not a smooth slide.
            float stepped = Mathf.Floor(offset * 64f) / 64f;
            Vector4 st = new Vector4(1f, visible, 0f, 1f - visible - stepped);
            if (material.HasProperty(BaseMapST)) material.SetVector(BaseMapST, st);
            material.mainTextureScale = new Vector2(st.x, st.y);
            material.mainTextureOffset = new Vector2(st.z, st.w);
        }
    }
}
