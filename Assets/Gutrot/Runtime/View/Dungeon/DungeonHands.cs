using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gutrot
{
    /// <summary>Mouse aims, the left hand moves on the screen, the pad does both. Same shape as Hands.</summary>
    public static class DungeonHands
    {
        public static bool Pad { get; private set; }

        public static DungeonWant Read(Camera cam, Vector2 hero, float feet)
        {
            var w = new DungeonWant();
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            Gamepad g = Gamepad.current;
            if (k != null)
            {
                w.Move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                w.Move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                w.Roll = k.spaceKey.wasPressedThisFrame;
                w.Swap = k.qKey.wasPressedThisFrame;
                w.Second = k.eKey.wasPressedThisFrame;
                w.Swallow = k.leftCtrlKey.isPressed;
                if (k.escapeKey.wasPressedThisFrame) Application.Quit();
            }
            if (m != null)
            {
                w.Light = m.leftButton.isPressed;
                w.Swallow |= m.rightButton.isPressed;
                w.Second |= m.middleButton.wasPressedThisFrame;
                float scroll = m.scroll.ReadValue().y;
                if (scroll > 0.1f) w.Wheel = 1;
                else if (scroll < -0.1f) w.Wheel = -1;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(m.position.ReadValue());
                    Vector3 dir = cam.orthographic ? cam.transform.forward : ray.direction;
                    if (Mathf.Abs(dir.y) > 1e-4f)
                    {
                        float t = (feet - ray.origin.y) / dir.y;
                        if (t > 0f)
                        {
                            Vector3 hit = ray.origin + dir * t;
                            w.Aim = new Vector2(hit.x, hit.z) - hero;
                        }
                    }
                }
            }
            if (g != null)
            {
                Vector2 left = g.leftStick.ReadValue();
                w.Move += left;
                Vector2 right = g.rightStick.ReadValue();
                if (right.sqrMagnitude > 0.16f) w.Aim = Yard.FromScreen(right);
                w.Light |= g.rightTrigger.isPressed || g.buttonWest.isPressed;
                w.Swallow |= g.leftTrigger.ReadValue() > 0.45f;
                w.Second |= g.buttonEast.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame;
                w.Roll |= g.buttonSouth.wasPressedThisFrame;
                w.Swap |= g.rightShoulder.wasPressedThisFrame;
                if (g.leftShoulder.wasPressedThisFrame) w.Wheel = 1;
                if (left.sqrMagnitude > 0.1f || right.sqrMagnitude > 0.1f || g.rightTrigger.isPressed || g.leftTrigger.ReadValue() > 0.2f) Pad = true;
            }
            if (k != null && k.anyKey.isPressed || m != null && (m.leftButton.isPressed || m.delta.ReadValue().sqrMagnitude > 4f)) Pad = false;
            w.Move = Vector2.ClampMagnitude(w.Move, 1f);
            return w;
        }

        public static string Text(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static float Arg(string name, float otherwise) =>
            float.TryParse(Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : otherwise;
    }
}
