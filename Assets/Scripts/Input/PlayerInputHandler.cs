using UnityEngine;
using UnityEngine.InputSystem;
using Cybertrace.Core;

namespace Cybertrace.Controls
{
    /// <summary>
    /// The ONLY script that reads keyboard, mouse or gamepad.
    /// Every other script asks this one ("is Jump pressed?") instead of reading keys itself.
    /// That way, adding Android touch buttons later only touches this one place.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Look sensitivity")]
        [Tooltip("Degrees turned per pixel of mouse movement.")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [Tooltip("Degrees per second at full stick (gamepad / on-screen stick).")]
        [SerializeField] private float stickSensitivity = 160f;
        [SerializeField] private bool invertY = false;

        // One InputAction per player action. Each has a keyboard/mouse binding
        // AND a gamepad binding. Unity's On-Screen Stick/Button (for Android) pretend
        // to be a gamepad, so touch controls will work without changing this code.
        private InputAction move, lookMouse, lookStick, run, jump, interact,
                            attack, block, dodge, inventory, pause, switchView;

        // UI actions stay on while menus/dialogue are open (gameplay actions are off then).
        private InputAction uiSubmit, uiBack, uiLeft, uiRight, uiUp, uiDown, anyPress;

        private InputAction[] gameplayActions;

        public Vector2 MoveInput => move.ReadValue<Vector2>();
        /// <summary>Shift / stick click. On a phone: push the move stick all the way to run.</summary>
        public bool RunHeld => run.IsPressed() || (TouchControls.Active && MoveInput.sqrMagnitude > 0.85f);
        public bool BlockHeld => block.IsPressed();
        public bool JumpPressedThisFrame => jump.WasPressedThisFrame();
        public bool InteractPressedThisFrame => interact.WasPressedThisFrame();
        public bool AttackPressedThisFrame => attack.WasPressedThisFrame();
        public bool DodgePressedThisFrame => dodge.WasPressedThisFrame();
        public bool InventoryPressedThisFrame => inventory.WasPressedThisFrame();
        public bool PausePressedThisFrame => pause.WasPressedThisFrame();
        public bool SwitchViewPressedThisFrame => switchView.WasPressedThisFrame();
        /// <summary>E / Enter / Space: continue dialogue, collect evidence.</summary>
        public bool UISubmitPressedThisFrame => uiSubmit.WasPressedThisFrame();
        /// <summary>Tab / Esc: close journal, computer, inspect view.</summary>
        public bool UIBackPressedThisFrame => uiBack.WasPressedThisFrame();
        /// <summary>Left/right arrows or A/D: turn dials in puzzles.</summary>
        public bool UILeftPressedThisFrame => uiLeft.WasPressedThisFrame();
        public bool UIRightPressedThisFrame => uiRight.WasPressedThisFrame();
        /// <summary>Up/down arrows, W/S or d-pad: move through the main menu.</summary>
        public bool UIUpPressedThisFrame => uiUp.WasPressedThisFrame();
        public bool UIDownPressedThisFrame => uiDown.WasPressedThisFrame();
        /// <summary>Any key, click, tap or gamepad button (skips the intro).</summary>
        public bool AnyPressedThisFrame => anyPress.WasPressedThisFrame();

        /// <summary>How many degrees to turn this frame (x = left/right, y = up/down).</summary>
        public Vector2 LookDelta
        {
            get
            {
                Vector2 delta = (TouchControls.Active ? Vector2.zero : lookMouse.ReadValue<Vector2>() * mouseSensitivity)
                              + lookStick.ReadValue<Vector2>() * stickSensitivity * Time.unscaledDeltaTime
                              + TouchLookArea.ConsumeDegrees(); // finger drag on a phone (TouchControls)
                delta *= GameSettings.LookSensitivity;               // main menu > Settings
                if (invertY != GameSettings.InvertY) delta.y = -delta.y;
                return delta;
            }
        }

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            lookMouse  = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            lookStick  = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            run        = MakeButton("Run",        "<Keyboard>/leftShift",   "<Gamepad>/leftStickPress");
            jump       = MakeButton("Jump",       "<Keyboard>/space",       "<Gamepad>/buttonSouth");
            interact   = MakeButton("Interact",   "<Keyboard>/e",           "<Gamepad>/buttonWest");
            attack     = MakeButton("Attack",     "<Mouse>/leftButton",     "<Gamepad>/rightTrigger");
            block      = MakeButton("Block",      "<Mouse>/rightButton",    "<Gamepad>/leftTrigger");
            dodge      = MakeButton("Dodge",      "<Keyboard>/q",           "<Gamepad>/buttonEast");
            inventory  = MakeButton("Inventory",  "<Keyboard>/tab",         "<Gamepad>/select");
            pause      = MakeButton("Pause",      "<Keyboard>/escape",      "<Gamepad>/start");
            switchView = MakeButton("SwitchView", "<Keyboard>/v",           "<Gamepad>/dpad/up"); // test key only

            uiSubmit = MakeButton("UISubmit", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            uiSubmit.AddBinding("<Keyboard>/enter");
            uiSubmit.AddBinding("<Keyboard>/space");
            uiBack = MakeButton("UIBack", "<Keyboard>/tab", "<Gamepad>/buttonEast");
            uiBack.AddBinding("<Keyboard>/escape");
            uiLeft = MakeButton("UILeft", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            uiLeft.AddBinding("<Keyboard>/a");
            uiRight = MakeButton("UIRight", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            uiRight.AddBinding("<Keyboard>/d");
            uiUp = MakeButton("UIUp", "<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            uiUp.AddBinding("<Keyboard>/w");
            uiDown = MakeButton("UIDown", "<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            uiDown.AddBinding("<Keyboard>/s");
            anyPress = MakeButton("AnyPress", "<Keyboard>/anyKey", "<Gamepad>/buttonSouth");
            anyPress.AddBinding("<Mouse>/leftButton");
            anyPress.AddBinding("<Touchscreen>/primaryTouch/press");
            anyPress.AddBinding("<Gamepad>/start");

            gameplayActions = new[] { move, lookMouse, lookStick, run, jump, interact,
                                      attack, block, dodge, inventory, switchView };
        }

        private static InputAction MakeButton(string name, string keyboardOrMouse, string gamepad)
        {
            var action = new InputAction(name, InputActionType.Button, keyboardOrMouse);
            action.AddBinding(gamepad);
            return action;
        }

        private void OnEnable()
        {
            SetGameplayEnabled(true);
            pause.Enable();
            uiSubmit.Enable();
            uiBack.Enable();
            uiLeft.Enable();
            uiRight.Enable();
            uiUp.Enable();
            uiDown.Enable();
            anyPress.Enable();
        }

        private void OnDisable()
        {
            SetGameplayEnabled(false);
            pause.Disable();
            uiSubmit.Disable();
            uiBack.Disable();
            uiLeft.Disable();
            uiRight.Disable();
            uiUp.Disable();
            uiDown.Disable();
            anyPress.Disable();
        }

        private void OnDestroy()
        {
            foreach (var action in gameplayActions) action.Dispose();
            pause.Dispose();
            uiSubmit.Dispose();
            uiBack.Dispose();
            uiLeft.Dispose();
            uiRight.Dispose();
            uiUp.Dispose();
            uiDown.Dispose();
            anyPress.Dispose();
        }

        /// <summary>
        /// Turns all gameplay controls on/off (used by the pause menu, and later by
        /// computer screens and dialogue). Pause (Esc) always stays on.
        /// </summary>
        public void SetGameplayEnabled(bool enabled)
        {
            if (gameplayActions == null) return;
            foreach (var action in gameplayActions)
            {
                if (enabled) action.Enable();
                else action.Disable();
            }
        }
    }
}
