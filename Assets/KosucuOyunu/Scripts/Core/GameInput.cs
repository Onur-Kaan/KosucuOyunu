using UnityEngine;
using UnityEngine.InputSystem;

namespace KosucuOyunu.Core
{
    /// <summary>
    /// All player input, defined in code with the Input System package.
    /// Keyboard + mouse, with gamepad bindings as an extra.
    /// </summary>
    public static class GameInput
    {
        public static readonly InputAction Left = new InputAction("Left", InputActionType.Button);
        public static readonly InputAction Right = new InputAction("Right", InputActionType.Button);
        public static readonly InputAction Jump = new InputAction("Jump", InputActionType.Button);
        public static readonly InputAction Fire = new InputAction("Fire", InputActionType.Button);
        public static readonly InputAction Pause = new InputAction("Pause", InputActionType.Button);
        public static readonly InputAction ToggleCamera = new InputAction("ToggleCamera", InputActionType.Button);
        public static readonly InputAction ToggleDebug = new InputAction("ToggleDebug", InputActionType.Button);
        public static readonly InputAction DebugShadows = new InputAction("DebugShadows", InputActionType.Button);
        public static readonly InputAction DebugPost = new InputAction("DebugPost", InputActionType.Button);
        public static readonly InputAction DebugShading = new InputAction("DebugShading", InputActionType.Button);

        static bool initialised;

        /// <summary>Adds the bindings once and enables every action.</summary>
        public static void Enable()
        {
            if (!initialised)
            {
                Left.AddBinding("<Keyboard>/a");
                Left.AddBinding("<Keyboard>/leftArrow");
                Left.AddBinding("<Gamepad>/dpad/left");
                Right.AddBinding("<Keyboard>/d");
                Right.AddBinding("<Keyboard>/rightArrow");
                Right.AddBinding("<Gamepad>/dpad/right");
                Jump.AddBinding("<Keyboard>/space");
                Jump.AddBinding("<Keyboard>/w");
                Jump.AddBinding("<Keyboard>/upArrow");
                Jump.AddBinding("<Gamepad>/buttonSouth");
                Fire.AddBinding("<Mouse>/leftButton");
                Fire.AddBinding("<Gamepad>/rightTrigger");
                Pause.AddBinding("<Keyboard>/escape");
                Pause.AddBinding("<Keyboard>/p");
                Pause.AddBinding("<Gamepad>/start");
                ToggleCamera.AddBinding("<Keyboard>/c");
                ToggleCamera.AddBinding("<Gamepad>/buttonNorth");
                ToggleDebug.AddBinding("<Keyboard>/f3");
                DebugShadows.AddBinding("<Keyboard>/f5");
                DebugPost.AddBinding("<Keyboard>/f6");
                DebugShading.AddBinding("<Keyboard>/f7");
                initialised = true;
            }

            foreach (InputAction action in All) action.Enable();
        }

        static InputAction[] All => new[]
        {
            Left, Right, Jump, Fire, Pause, ToggleCamera, ToggleDebug, DebugShadows, DebugPost, DebugShading
        };

        /// <summary>Mouse (or touch) position in screen pixels.</summary>
        public static Vector2 PointerPosition =>
            Pointer.current != null ? Pointer.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }
}
