using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Pacto.Game
{
    public enum K { Esc, Space, Enter, Tab, Q, E, F1, F2, Backspace, Left, Right, One, Two, Three, Four }

    /// <summary>Entrada compatible con el Input Manager clásico y con el paquete Input System.</summary>
    public static class InputX
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool LeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool RightDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

        public static bool Down(K k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case K.Esc: return kb.escapeKey.wasPressedThisFrame;
                case K.Space: return kb.spaceKey.wasPressedThisFrame;
                case K.Enter: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                case K.Tab: return kb.tabKey.wasPressedThisFrame;
                case K.Q: return kb.qKey.wasPressedThisFrame;
                case K.E: return kb.eKey.wasPressedThisFrame;
                case K.F1: return kb.f1Key.wasPressedThisFrame;
                case K.F2: return kb.f2Key.wasPressedThisFrame;
                case K.Backspace: return kb.backspaceKey.wasPressedThisFrame;
                case K.Left: return kb.leftArrowKey.wasPressedThisFrame;
                case K.Right: return kb.rightArrowKey.wasPressedThisFrame;
                case K.One: return kb.digit1Key.wasPressedThisFrame;
                case K.Two: return kb.digit2Key.wasPressedThisFrame;
                case K.Three: return kb.digit3Key.wasPressedThisFrame;
                case K.Four: return kb.digit4Key.wasPressedThisFrame;
            }
            return false;
        }
#else
        public static Vector2 MousePos => Input.mousePosition;
        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool RightDown => Input.GetMouseButtonDown(1);

        public static bool Down(K k)
        {
            switch (k)
            {
                case K.Esc: return Input.GetKeyDown(KeyCode.Escape);
                case K.Space: return Input.GetKeyDown(KeyCode.Space);
                case K.Enter: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                case K.Tab: return Input.GetKeyDown(KeyCode.Tab);
                case K.Q: return Input.GetKeyDown(KeyCode.Q);
                case K.E: return Input.GetKeyDown(KeyCode.E);
                case K.F1: return Input.GetKeyDown(KeyCode.F1);
                case K.F2: return Input.GetKeyDown(KeyCode.F2);
                case K.Backspace: return Input.GetKeyDown(KeyCode.Backspace);
                case K.Left: return Input.GetKeyDown(KeyCode.LeftArrow);
                case K.Right: return Input.GetKeyDown(KeyCode.RightArrow);
                case K.One: return Input.GetKeyDown(KeyCode.Alpha1);
                case K.Two: return Input.GetKeyDown(KeyCode.Alpha2);
                case K.Three: return Input.GetKeyDown(KeyCode.Alpha3);
                case K.Four: return Input.GetKeyDown(KeyCode.Alpha4);
            }
            return false;
        }
#endif
    }
}
