using UnityEngine;
using Cybertrace.Controls;

namespace Cybertrace.Core
{
    /// <summary>
    /// Put on the Player. When any menu is open (UIFocus), turns off gameplay controls
    /// and shows the mouse cursor; when all menus close, gives control back and locks the cursor.
    /// </summary>
    public class PlayerControlGate : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;

        private void OnEnable()
        {
            UIFocus.Changed += Apply;
            Apply(UIFocus.IsAnyOpen);
        }

        private void OnDisable()
        {
            UIFocus.Changed -= Apply;
        }

        private void Apply(bool anyMenuOpen)
        {
            if (input != null) input.SetGameplayEnabled(!anyMenuOpen);
            bool freeCursor = anyMenuOpen || Cybertrace.Controls.TouchControls.Active; // phones: never lock
            Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = freeCursor;
        }
    }
}
