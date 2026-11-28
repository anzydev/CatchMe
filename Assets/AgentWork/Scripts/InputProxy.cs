using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CatchMe
{
    /// <summary>
    /// Thin, self-ticking input abstraction over the new Input System
    /// (with a legacy fallback). Call Ensure() once per frame from any Update.
    /// </summary>
    public static class InputProxy
    {
        public static Vector2 Pointer { get; private set; }
        public static bool ClickPressed { get; private set; }
        public static bool DashPressed { get; private set; }
        public static bool PausePressed { get; private set; }
        public static bool PointerMoved { get; private set; }
        public static float LastPointerMove { get; private set; } = -99f;

        public static float MoveAxis { get; private set; }

        static int _frame = -1;
        static Vector2 _lastPointer;

        public static void Ensure()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;

            ClickPressed = false;
            DashPressed = false;
            PausePressed = false;
            PointerMoved = false;
            MoveAxis = 0f;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f;
                float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;
                MoveAxis = right - left;

                if (kb.spaceKey.wasPressedThisFrame ||
                    kb.leftShiftKey.wasPressedThisFrame ||
                    kb.rightShiftKey.wasPressedThisFrame)
                    DashPressed = true;

                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                    PausePressed = true;
            }

            if (pad != null)
            {
                float stick = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(stick) > 0.2f) MoveAxis = stick;
                if (pad.buttonSouth.wasPressedThisFrame) DashPressed = true;
                if (pad.startButton.wasPressedThisFrame) PausePressed = true;
            }

            if (mouse != null)
            {
                Pointer = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) ClickPressed = true;
            }
            else
            {
                Pointer = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            MoveAxis = Input.GetAxisRaw("Horizontal");
            if (Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.LeftShift) ||
                Input.GetKeyDown(KeyCode.RightShift))
                DashPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                PausePressed = true;
            Pointer = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) ClickPressed = true;
#else
            Pointer = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#endif

            if ((Pointer - _lastPointer).sqrMagnitude > 1f)
            {
                PointerMoved = true;
                LastPointerMove = Time.unscaledTime;
            }
            _lastPointer = Pointer;
        }
    }
}
