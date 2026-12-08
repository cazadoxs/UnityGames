using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Pacto.Game
{
    public enum K { Esc, Space, Enter, Tab, Q, E, F1, F2, Backspace, Left, Right, One, Two, Three, Four, P, Up, Down }

    /// <summary>Entrada compatible con el Input Manager clásico y con el paquete Input System.</summary>
    public static class InputX
    {
        /// <summary>Pantalla táctil (Android): no hay ratón que «pase por encima», así que se toca para ver y otra vez para elegir.</summary>
        public static bool Touch => Application.isMobilePlatform;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // Pointer cubre ratón, dedo (Android) y lápiz
        public static Vector2 MousePos => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
        public static bool LeftDown => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        public static bool RightDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool HasKeyboard => Keyboard.current != null && !Application.isMobilePlatform;
        public static bool Pressing => Pointer.current != null && Pointer.current.press.isPressed;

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
                case K.P: return kb.pKey.wasPressedThisFrame;
                case K.Up: return kb.upArrowKey.wasPressedThisFrame;
                case K.Down: return kb.downArrowKey.wasPressedThisFrame;
            }
            return false;
        }

        /// <summary>Cifras y puntos tecleados en este fotograma (para escribir una IP).</summary>
        public static string Typed()
        {
            var kb = Keyboard.current;
            if (kb == null) return "";
            var sb = new System.Text.StringBuilder();
            Key[] digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
            Key[] pad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
            for (int i = 0; i < 10; i++)
                if (kb[digits[i]].wasPressedThisFrame || kb[pad[i]].wasPressedThisFrame) sb.Append((char)('0' + i));
            if (kb.periodKey.wasPressedThisFrame || kb.numpadPeriodKey.wasPressedThisFrame) sb.Append('.');
            return sb.ToString();
        }
#else
        // en Android los toques llegan como clic izquierdo (Input.simulateMouseWithTouches)
        public static Vector2 MousePos => Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool RightDown => Input.GetMouseButtonDown(1);
        public static bool HasKeyboard => !Application.isMobilePlatform;
        public static bool Pressing => Input.GetMouseButton(0);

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
                case K.P: return Input.GetKeyDown(KeyCode.P);
                case K.Up: return Input.GetKeyDown(KeyCode.UpArrow);
                case K.Down: return Input.GetKeyDown(KeyCode.DownArrow);
            }
            return false;
        }

        /// <summary>Cifras y puntos tecleados en este fotograma (para escribir una IP).</summary>
        public static string Typed()
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in Input.inputString)
                if ((c >= '0' && c <= '9') || c == '.') sb.Append(c);
            return sb.ToString();
        }
#endif
    }
}
