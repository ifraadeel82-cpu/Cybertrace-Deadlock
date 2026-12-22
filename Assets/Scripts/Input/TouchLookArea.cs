using UnityEngine;
using UnityEngine.EventSystems;

namespace Cybertrace.Controls
{
    /// <summary>
    /// Drag a finger on the right half of the screen to look around.
    /// PlayerInputHandler adds this to the mouse / stick look.
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Degrees turned when the finger crosses the full screen height.</summary>
        public static float DegreesPerScreen = 150f;

        private static Vector2 pending;
        private int pointerId = int.MinValue;

        /// <summary>Degrees to turn since the last call (then resets to zero).</summary>
        public static Vector2 ConsumeDegrees()
        {
            Vector2 d = pending;
            pending = Vector2.zero;
            return d;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId == int.MinValue) pointerId = e.pointerId;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pending += e.delta / Mathf.Max(1, Screen.height) * DegreesPerScreen;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointerId) pointerId = int.MinValue;
        }

        private void OnDisable()
        {
            pointerId = int.MinValue;
            pending = Vector2.zero;
        }
    }
}
