// Works with both the legacy Input Manager and the new Input System package,
// whichever "Active Input Handling" is selected in Player Settings.
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define GOFA_NEW_INPUT
#endif
using UnityEngine;
#if GOFA_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace GoFaCell
{
    public enum Hotkey { Start, Stop, Reset, Home, Cam1, Cam2, Cam3, Cam4, ToggleJog, ToggleHud }

    public static class InputUtil
    {
        public static Vector2 MousePosition
        {
            get
            {
#if GOFA_NEW_INPUT
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        /// <summary>0 = left, 1 = right, 2 = middle.</summary>
        public static bool MouseButtonDown(int b)
        {
#if GOFA_NEW_INPUT
            if (Mouse.current == null) return false;
            return b == 0 ? Mouse.current.leftButton.wasPressedThisFrame : b == 1 ? Mouse.current.rightButton.wasPressedThisFrame : Mouse.current.middleButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(b);
#endif
        }

        public static bool MouseButtonHeld(int b)
        {
#if GOFA_NEW_INPUT
            if (Mouse.current == null) return false;
            return b == 0 ? Mouse.current.leftButton.isPressed : b == 1 ? Mouse.current.rightButton.isPressed : Mouse.current.middleButton.isPressed;
#else
            return Input.GetMouseButton(b);
#endif
        }

        public static Vector2 MouseDelta
        {
            get
            {
#if GOFA_NEW_INPUT
                return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
                return new Vector2(Input.GetAxis("Mouse X") * 10f, Input.GetAxis("Mouse Y") * 10f);
#endif
            }
        }

        public static float Scroll
        {
            get
            {
#if GOFA_NEW_INPUT
                return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static bool Pressed(Hotkey k)
        {
#if GOFA_NEW_INPUT
            Keyboard kb = Keyboard.current; if (kb == null) return false;
            switch (k)
            {
                case Hotkey.Start: return kb.f5Key.wasPressedThisFrame;
                case Hotkey.Stop: return kb.f6Key.wasPressedThisFrame;
                case Hotkey.Reset: return kb.f7Key.wasPressedThisFrame;
                case Hotkey.Home: return kb.f8Key.wasPressedThisFrame;
                case Hotkey.Cam1: return kb.digit1Key.wasPressedThisFrame;
                case Hotkey.Cam2: return kb.digit2Key.wasPressedThisFrame;
                case Hotkey.Cam3: return kb.digit3Key.wasPressedThisFrame;
                case Hotkey.Cam4: return kb.digit4Key.wasPressedThisFrame;
                case Hotkey.ToggleJog: return kb.jKey.wasPressedThisFrame;
                case Hotkey.ToggleHud: return kb.hKey.wasPressedThisFrame;
            }
            return false;
#else
            switch (k)
            {
                case Hotkey.Start: return Input.GetKeyDown(KeyCode.F5);
                case Hotkey.Stop: return Input.GetKeyDown(KeyCode.F6);
                case Hotkey.Reset: return Input.GetKeyDown(KeyCode.F7);
                case Hotkey.Home: return Input.GetKeyDown(KeyCode.F8);
                case Hotkey.Cam1: return Input.GetKeyDown(KeyCode.Alpha1);
                case Hotkey.Cam2: return Input.GetKeyDown(KeyCode.Alpha2);
                case Hotkey.Cam3: return Input.GetKeyDown(KeyCode.Alpha3);
                case Hotkey.Cam4: return Input.GetKeyDown(KeyCode.Alpha4);
                case Hotkey.ToggleJog: return Input.GetKeyDown(KeyCode.J);
                case Hotkey.ToggleHud: return Input.GetKeyDown(KeyCode.H);
            }
            return false;
#endif
        }
    }
}
